using NUnit.Framework;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// Coordinatore del portale: campi, costanti e ciclo di vita del MonoBehaviour.
///
/// La logica è suddivisa in file partial per responsabilità:
///   PortalLogic.Linking.cs      → Collegamento blue ↔ orange
///   PortalLogic.Visual.cs       → Materiali, cornice, colore
///   PortalLogic.Rendering.cs    → Camera ricorsiva e oblique clip plane
///   PortalLogic.ShaderGlobals.cs → Proprietà globali degli shader (clipping)
///   PortalLogic.Collision.cs    → Trigger, ellipse check, reference counting
///   PortalLogic.Math.cs         → Matrici stabilizzate e trasformazioni
/// </summary>
public partial class PortalLogic : MonoBehaviour
{
    // ══════════════════════════════════════════════
    //  Costanti
    // ══════════════════════════════════════════════

    private const float PORTAL_CAMERA_NEAR_CLIP = 0.002f;
    private const float SURFACE_EPSILON_OFFSET = 0.001f;
    private const float NEAR_PORTAL_DISTANCE_THRESHOLD = 1.0f;
    private const float NEAR_PORTAL_CLIP_PLANE = 0.005f;
    private const float VERTICAL_PORTAL_DOT_THRESHOLD = 0.9f;
    private const float CLIP_PLANE_OFFSET = 0.001f;
    private const float PORTAL_SIZE_CLIP_SCALE = 0.99f;
    private const float DEFAULT_PORTAL_RAD_X = 0.5f;
    private const float DEFAULT_PORTAL_RAD_Y = 1.0f;
    private const float FALLBACK_PORTAL_RAD_X = 0.75f;
    private const float FALLBACK_PORTAL_RAD_Y = 1.35f;
    private const float WALL_DISTANCE_RESTORE_THRESHOLD = 0.15f;
    private const float INTERSECTION_VOLUME_THRESHOLD = 0.5f;
    private const float INITIAL_MIN_DISTANCE = 100.0f;
    private const float CACHED_NEAR_UNSET = -1.0f;

    // ══════════════════════════════════════════════
    //  Campi serializzati (visibili nell'Inspector)
    // ══════════════════════════════════════════════

    private Camera _camera;
    [SerializeField] private GameObject _frame;
    [SerializeField] private GameObject _surface;

    private bool _isActive;
    private GameObject _otherPortal;
    private Material _portalMaterial;

    /// <summary>
    /// Espone il Transform della superficie per i calcoli di coordinate (senza shear).
    /// </summary>
    public Transform Surface => _surface != null ? _surface.transform : transform;

    private Matrix4x4 _originalProjection;
    private Material _otherPortalMaterial;
    private RenderTexture renderTexture;

    public int recursionLimit = 5;
    public float nearClipLimit = 0.2f;
    private Renderer screenRenderer;

    private BoxCollider _disableWallCollisionTrigger;
    private readonly HashSet<Collider> _ignoredColliders = new();
    private readonly HashSet<TeleportableObject> _objectsInTrigger = new();
    /// <summary>
    /// Traccia i collider la cui collisione col muro è stata disabilitata da QUESTO portale.
    /// </summary>
    private readonly HashSet<Collider> _wallCollisionDisabledByThis = new();

    // Posizione/scala originali della superficie (per la sync dopo il detach)
    private Vector3 _originalLocalPos;
    private Vector3 _originalScale = Vector3.one;
    private bool _initializedState = false;

    // Offset originali del frame (per la sync dopo il detach)
    private Vector3 _originalFrameLocalPos;
    private Quaternion _originalFrameLocalRot;

    // ══════════════════════════════════════════════
    //  Ciclo di vita del MonoBehaviour
    // ══════════════════════════════════════════════

    void Awake()
    {
        _camera = GetComponentInChildren<Camera>();

        if (_camera == null)
        {
            Debug.LogError("PortalController: The 'portalViewCamera' is not assigned!", this);
            this.enabled = false;
            return;
        }

        renderTexture = new RenderTexture(Screen.width, Screen.height, 24);
        _camera.targetTexture = renderTexture;

        if (_otherPortalMaterial != null)
        {
            _otherPortalMaterial.SetTexture("_MainTex", renderTexture);
            _otherPortalMaterial.SetInt("displayMask", 1);
        }

        TryGetComponent(out _disableWallCollisionTrigger);
    }

    void OnEnable()
    {
        PortalCameraRenderer.RegisterPortal(this);
        if (!_activePortals.Contains(this)) _activePortals.Add(this);
    }

    void OnDisable()
    {
        ResetIgnoredCollisions();
        PortalCameraRenderer.UnregisterPortal(this);
        if (_activePortals.Contains(this)) _activePortals.Remove(this);
    }

    void OnDestroy()
    {
        ResetIgnoredCollisions();
        
        NotifyPlayersUsingThisAsDestination();
        
        // Notifica l'altro portale che questo è stato distrutto
        if (_otherPortal != null && _otherPortal)
        {
            PortalLogic otherLogic = _otherPortal.GetComponent<PortalLogic>();
            if (otherLogic != null)
            {
                Debug.Log($"[PORTAL_LOGIC] {name} being destroyed, notifying linked portal to clear reference.");
                otherLogic.ClearOtherPortal();
            }
        }
        
        // Rimuovi dalla lista dei portali attivi e aggiorna gli shader
        if (_activePortals.Contains(this))
        {
            _activePortals.Remove(this);
        }
        
        UpdateGlobalShaderProperties();
        
        if (_activePortals.Count == 0)
        {
            Shader.SetGlobalInt(_ID_PortalCount, 0);
        }
        
        if (_surface != null) Destroy(_surface);
        if (_frame != null) Destroy(_frame);
    }

    void Start()
    {
        nearClipLimit = PORTAL_CAMERA_NEAR_CLIP;
        _camera = GetComponentInChildren<Camera>();
        screenRenderer = _surface.GetComponent<Renderer>();
        EnablePortal(false);
        
        if (_surface != null)
        {
            _originalLocalPos = _surface.transform.localPosition;
            _originalScale = _surface.transform.localScale;
            
            // Inietta il riferimento a PortalLogic in tutti i PortalTeleport figli
            // PRIMA di staccarli dalla gerarchia
            var teleports = GetComponentsInChildren<PortalTeleport>(true);
            foreach (var pt in teleports)
            {
                pt.Initialize(this);
            }
            
            // Stacca la superficie dalla gerarchia per evitare che erediti lo shear
            // dai genitori con scala non uniforme (es. un pavimento 10x1x10)
            _surface.transform.SetParent(null, false); 
            _surface.transform.localScale = _originalScale;
            
            _initializedState = true;
        }

        // Proteggi il frame dal clipping geometrico
        if (_frame != null)
        {
            var frameRenderer = _frame.GetComponent<Renderer>();
            if (frameRenderer != null)
            {
                frameRenderer.material.SetFloat("_IgnorePortalClipping", 1f);
            }
            
            _originalFrameLocalPos = _frame.transform.localPosition;
            _originalFrameLocalRot = _frame.transform.localRotation;

            // Stacca anche il frame per evitare lo shear
            _frame.transform.SetParent(null, false);
        }

        // Sync iniziale: posiziona subito Surface e Frame dopo il detach,
        // così il primo FixedUpdate ha trasformazioni corrette
        if (_initializedState && _surface != null)
        {
            UpdateSurfaceState();
        }
    }

    void LateUpdate()
    {
        if (_initializedState && _surface != null && Camera.main != null)
        {
            UpdateSurfaceState();
        }

        // Solo il primo portale nella lista guida l'aggiornamento degli shader globali
        if (_activePortals.Count > 0 && _activePortals[0] == this)
        {
            UpdateGlobalShaderProperties();
        }
    }

    // ══════════════════════════════════════════════
    //  Sincronizzazione Surface / Frame
    // ══════════════════════════════════════════════

    /// <summary>
    /// Sincronizza posizione e rotazione della Surface e del Frame con la radice del portale.
    /// Dato che entrambi sono stati staccati dalla gerarchia (per evitare lo shear),
    /// devono essere aggiornati manualmente ogni frame.
    /// </summary>
    private void UpdateSurfaceState()
    {
        // Usa la rotazione della radice (quaternione puro, senza shear)
        _surface.transform.rotation = transform.rotation;
        
        // Posizione: offset locale originale trasformato nello spazio mondo
        Vector3 offset = _originalLocalPos;
        offset.z -= SURFACE_EPSILON_OFFSET;
        _surface.transform.position = transform.TransformPoint(offset);
        
        _surface.transform.localScale = _originalScale * 1.000f;
        
        if (_frame != null)
        {
            _frame.transform.rotation = transform.rotation * _originalFrameLocalRot;
            _frame.transform.position = transform.TransformPoint(_originalFrameLocalPos);
        }
    }
}
