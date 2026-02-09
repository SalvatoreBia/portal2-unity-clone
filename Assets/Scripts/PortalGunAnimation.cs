using UnityEngine;
using System.Collections;

public class PortalGunAnimation : MonoBehaviour
{
    private const float ANIMATION_COMPLETE = 1.0f;
    private const float ANIMATION_START = 0f;
    private const float DEFAULT_SOFTNESS = 0.2f;

    [Header("Riferimenti")]
    [Tooltip("Trascina qui l'oggetto LastActionDetail")]
    [SerializeField] private Renderer detailRenderer; 
    [Tooltip("Punto di generazione delle particelle")]
    [SerializeField] private Transform particlePoint;
    [Tooltip("Prefab del sistema particellare da generare")]
    [SerializeField] private ParticleSystem particlePrefab;
    
    [Header("Colori Portal")]
    // Blu Portal (Atlas)
    public Color32 colorA = new Color32(0, 180, 255, 255);  
    // Arancione Portal (P-Body)
    public Color32 colorB = new Color32(255, 120, 0, 255); 
    // Colore Neutrale (61A6B7)
    public Color32 idleColor = new Color32(97, 166, 183, 255);

    [Header("Impostazioni Animazione")]
    public float shotTransitionDuration = 0.2f; // Tempo per andare al colore di sparo
    public float returnToIdleDuration = 0.4f;   // Tempo per tornare idle

    private Material _mat;
    
    // Variabili per tracciare lo stato corrente dell'animazione
    private Color _currentBaseColor;
    private Color _currentTargetColor;
    private float _currentT; // Valore tra 0 e 1 che rappresenta il progresso VISIVO (Mathf.SmoothStep)
    
    private Coroutine _animationCoroutine;

    void Start()
    {
        if (detailRenderer != null)
        {
            // Crea un'istanza unica del materiale
            _mat = detailRenderer.material;
            
            // Stato iniziale: tutto idle
            _currentBaseColor = idleColor;
            _currentTargetColor = idleColor;
            _currentT = ANIMATION_COMPLETE;

            // Inizializzazione Shader
            _mat.SetColor("_Color_Base", idleColor);
            _mat.SetColor("_Color_Target", idleColor);
            _mat.SetFloat("_Progress", ANIMATION_COMPLETE);
        }
        else
        {
            Debug.LogError($"Renderer non trovato su {gameObject.name}. Trascina il LastActionDetail nell'Inspector.");
        }
    }

    // Chiamato da fuori per il portale Blu
    public void Launch_Blue()
    {
        SpawnParticle(colorA);
        HandleShot(colorA);
    }

    // Chiamato da fuori per il portale Arancione
    public void Launch_Red()
    {
        SpawnParticle(colorB);
        HandleShot(colorB);
    }

    private void HandleShot(Color shotColor)
    {
        // Se c'è un'animazione in corso, calcoliamo il colore "attuale" visibile
        // per usarlo come base della nuova transizione.
        // Se non c'è animazione, il colore attuale è semplicemente l'idle (o l'ultimo target raggiunto).
        Color startColor = GetCurrentApparentColor();

        if (_animationCoroutine != null) StopCoroutine(_animationCoroutine);
        _animationCoroutine = StartCoroutine(ShotSequence(startColor, shotColor));
    }

    private void SpawnParticle(Color color)
    {
        if (particlePoint != null && particlePrefab != null)
        {
            ParticleSystem ps = Instantiate(particlePrefab, particlePoint.position, particlePoint.rotation);
            var main = ps.main;
            main.startColor = color;
        }
    }

    private Color GetCurrentApparentColor()
    {
        // Stimiamo il colore attuale basandoci sul progresso dell'animazione interrotta.
        // Nota: _currentT è già "curvato" (smoothstep), quindi possiamo usarlo per un Lerp lineare tra i colori.
        return Color.Lerp(_currentBaseColor, _currentTargetColor, _currentT);
    }

    private IEnumerator ShotSequence(Color startColor, Color shotColor)
    {
        // FASE 1: Transizione verso il colore dello sparo
        yield return StartCoroutine(AnimateToColor(startColor, shotColor, shotTransitionDuration));

        // FASE 2: Ritorno al colore Idle
        // Nota: Il "startColor" per il ritorno è esattamente il "shotColor" appena raggiunto.
        yield return StartCoroutine(AnimateToColor(shotColor, idleColor, returnToIdleDuration));
    }

    private IEnumerator AnimateToColor(Color fromColor, Color toColor, float duration)
    {
        // Impostiamo lo stato interno per questo segmento
        _currentBaseColor = fromColor;
        _currentTargetColor = toColor;
        _currentT = 0f;

        // Impostiamo shader
        _mat.SetColor("_Color_Base", fromColor);
        _mat.SetColor("_Color_Target", toColor);
        // Resettiamo shader progress (assume che lo shader usi una logica tipo Lerp/Mix o Wipe)
        // Se lo shader usa softness, partire da -softness assicura che il colore Base sia pieno all'inizio.
        float softness = _mat.HasProperty("_Softness") ? _mat.GetFloat("_Softness") : DEFAULT_SOFTNESS;
        _mat.SetFloat("_Progress", -softness);

        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / duration);
            
            // Usiamo SmoothStep per il "flusso" visivo
            _currentT = Mathf.SmoothStep(0, 1, rawT);
            
            // Mappiamo il nostro t (0..1) al range dello shader (-softness..1)
            float shaderProgress = Mathf.Lerp(-softness, 1f, _currentT);
            
            _mat.SetFloat("_Progress", shaderProgress);
            
            yield return null;
        }

        // Assicuriamoci di finire puliti
        _currentT = ANIMATION_COMPLETE;
        _mat.SetFloat("_Progress", ANIMATION_COMPLETE);
    }
}