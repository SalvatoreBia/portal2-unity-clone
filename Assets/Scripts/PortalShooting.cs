using System;
using UnityEngine;

/// <summary>
/// Coordinatore del sistema di sparo portali: campi, input e loop principale.
///
/// La logica è suddivisa in file partial per responsabilità:
///   PortalShooting.Utility.cs    → Raycast, test vettoriali, tag check
///   PortalShooting.Placement.cs  → Piazzamento sulla superficie (fitting iterativo)
///   PortalShooting.Overlap.cs    → Risoluzione sovrapposizione tra portali
///   PortalShooting.Factory.cs    → Istanziazione, proiettile, dimensioni dal prefab
/// </summary>
public partial class PortalShooting : MonoBehaviour
{
    // ══════════════════════════════════════════════
    //  Struct risultato del placement check
    // ══════════════════════════════════════════════

    private readonly struct PlacementResult
    {
        public readonly bool Success;
        public readonly float CorrectionOffset;

        public PlacementResult(bool success, float correctionOffset = 0f)
        {
            Success = success;
            CorrectionOffset = correctionOffset;
        }

        public void Deconstruct(out bool success, out float correctionOffset)
        {
            success = Success;
            correctionOffset = CorrectionOffset;
        }
    }

    // ══════════════════════════════════════════════
    //  Campi serializzati (visibili nell'Inspector)
    // ══════════════════════════════════════════════

    [SerializeField] private GameObject _portalPrefab;

    [Header("Placement")]
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField, Range(5, 20)] private int raysPerSide = 10;

    [SerializeField] 
    private Material _blueMaterial;
    [SerializeField] 
    private Material _orangeMaterial;

    [SerializeField, Range(1f, 90f)]
    private float rotationSnapAngle = 15f;

    [Header("Debug")]
    [Tooltip("Mostra il raycast di piazzamento nella Scene View")]
    public bool visualizzaRaycast = true;
    [Tooltip("Durata in secondi per la linea in Scene View")]
    private const float durataDebugScene = 0.5f;

    [Header("Portal Gun Connection")]
    [SerializeField] private PortalGunAnimation _portalGunAnimation;
    [SerializeField] private PortalGunSway _portalGunSway;

    [Header("Portal Dimensions")]
    private float portalHeight;
    private float portalWidth;
    private float portalDepth;
    private float surfaceOffset;

    [HideInInspector] public float portalFrameThicknessX = 0f;
    [HideInInspector] public float portalFrameThicknessY = 0f;
    [HideInInspector] public float portalFrameThicknessZ = 0f;

    public float PortalHeight => portalHeight;
    public float PortalWidth => portalWidth;
    public float PortalDepth => portalDepth;

    private TeleportableObject _tpObject;
    private FPSInput _fpsInput;

    private Camera _camera;

    // Stato del crosshair
    private bool _canPlacePortal = false;

    // ══════════════════════════════════════════════
    //  Costanti
    // ══════════════════════════════════════════════

    private const float TOLERANCE = 0.001f;
    private const float SURFACE_OFFSET_BUFFER = 0.02f;
    private const float PLANE_THRESHOLD = 0.5f;
    private const float PARALLEL_DOT_THRESHOLD = 0.99f;
    private const float PERPENDICULAR_DOT_THRESHOLD = 0.1f;
    private const float EDGE_CHECK_DISTANCE = 0.3f;
    private const float MIN_PORTAL_SPACING = 0.3f;
    private const float TIGHT_FIT_THRESHOLD = 0.05f;

    // ══════════════════════════════════════════════
    //  Ciclo di vita del MonoBehaviour
    // ══════════════════════════════════════════════

    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        GetPortalDimensionsFromPrefab();
        TryGetComponent(out _tpObject);
        TryGetComponent(out _fpsInput);
    }

    void Update()
    {
        bool isHolding = Managers.Player != null && Managers.Player.IsHoldingObject();

        if (isHolding)
        {
            _canPlacePortal = false;
        }
        else
        {
            CheckPortalPlacementAtCrosshair();

            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                if (!CanShootPortals())
                {
                    return; 
                }

                if (Input.GetMouseButtonDown(0))
                {
                    FireProjectile(_blueMaterial, "blue");
                    _portalGunAnimation?.Launch_Blue();
                    _portalGunSway?.Shot();
                    Managers.Player.SoundCommunicator?.PlayPortalShootSound();
                }
                else if (Input.GetMouseButtonDown(1))
                {
                    FireProjectile(_orangeMaterial, "orange");
                    _portalGunAnimation?.Launch_Red();
                    _portalGunSway?.Shot();
                    Managers.Player.SoundCommunicator?.PlayPortalShootSound();
                }
            }
        }

        UpdatePortalLinks();
    }

    // ══════════════════════════════════════════════
    //  Link e crosshair
    // ══════════════════════════════════════════════

    /// <summary>
    /// Collega blue ↔ orange ogni frame (se entrambi esistono).
    /// </summary>
    private void UpdatePortalLinks()
    {
        if (Managers.Portal == null) return;

        GameObject bluePortal = Managers.Portal.GetPortal("blue");
        GameObject orangePortal = Managers.Portal.GetPortal("orange");
        if (bluePortal == null || orangePortal == null) return;

        PortalLogic blueLogic = bluePortal.GetComponent<PortalLogic>();
        PortalLogic orangeLogic = orangePortal.GetComponent<PortalLogic>();

        blueLogic.SetOtherPortal(orangePortal, orangeLogic.GetSurfaceMaterial());
        orangeLogic.SetOtherPortal(bluePortal, blueLogic.GetSurfaceMaterial());

        blueLogic.EnablePortal(true);
        orangeLogic.EnablePortal(true);
    }

    /// <summary>
    /// Aggiorna lo stato del crosshair in base a dove il giocatore sta puntando.
    /// </summary>
    private void CheckPortalPlacementAtCrosshair()
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        bool wasCanPlacePortal = _canPlacePortal;
        _canPlacePortal = false;

        if (Physics.Raycast(ray.origin, ray.direction, out RaycastHit hit, Mathf.Infinity, hitMask, QueryTriggerInteraction.Collide))
        {
            _canPlacePortal = IsPortableSurface(hit.transform);
        }

        if (_canPlacePortal && !CanShootPortals())
        {
            _canPlacePortal = false;
        }

        if (Managers.GameMenu != null)
        {
            Managers.GameMenu.SetCrosshairState(_canPlacePortal);
        }
    }
}
