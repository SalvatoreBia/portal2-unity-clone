using UnityEngine;
using System.Collections;

public class PortalGunAnimation : MonoBehaviour
{
    [Header("Riferimenti")]
    [Tooltip("Trascina qui l'oggetto LastActionDetail")]
    [SerializeField] private Renderer detailRenderer; 

    [Header("Colori Portal")]
    // Blu Portal (Atlas)
    public Color32 colorA = new Color32(0, 180, 255, 255);  
    // Arancione Portal (P-Body)
    public Color32 colorB = new Color32(255, 120, 0, 255); 
    // Colore Neutrale (61A6B7)
    public Color32 idleColor = new Color32(97, 166, 183, 255);

    [Header("Impostazioni Animazione")]
    public float duration = 0.4f;

    private Material _mat;
    private Color _lastColor;
    private bool _isAnimating = false;

    private enum State { Idle, A, B }
    private State _currentState = State.Idle;

    void Start()
    {
        if (detailRenderer != null)
        {
            // Crea un'istanza unica del materiale
            _mat = detailRenderer.material;
            _lastColor = idleColor;

            // Inizializzazione Shader
            _mat.SetColor("_Color_Base", idleColor);
            _mat.SetColor("_Color_Target", idleColor);
            
            // Impostiamo il progresso al massimo (1.0) all'inizio 
            // così lo shader mostra direttamente il Color_Target (che è idleColor)
            _mat.SetFloat("_Progress", 1.0f);
        }
        else
        {
            Debug.LogError($"Renderer non trovato su {gameObject.name}. Trascina il LastActionDetail nell'Inspector.");
        }
    }

    // Chiamato da fuori per il portale Blu
    public void Launch_Blue()
    {
        if (_currentState == State.A || _isAnimating) return;
        StartCoroutine(AnimateTransition(colorA, State.A));
    }

    // Chiamato da fuori per il portale Arancione
    public void Launch_Red()
    {
        if (_currentState == State.B || _isAnimating) return;
        StartCoroutine(AnimateTransition(colorB, State.B));
    }

    private IEnumerator AnimateTransition(Color targetColor, State newState)
    {
        _isAnimating = true;

        // Prepariamo la transizione: il colore attuale diventa il "Base"
        _mat.SetColor("_Color_Base", _lastColor);
        _mat.SetColor("_Color_Target", targetColor);

        float elapsed = 0f;
        float softness = _mat.HasProperty("_Softness") ? _mat.GetFloat("_Softness") : 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Curve fluida per lo scorrimento
            float curve = Mathf.SmoothStep(0, 1, t);
            
            // Da -softness a 1 per coprire la lunghezza con la sfumatura
            float p = Mathf.Lerp(-softness, 1f, curve);
            
            _mat.SetFloat("_Progress", p);
            yield return null;
        }

        // Memorizziamo il colore per la prossima volta
        _lastColor = targetColor;
        _currentState = newState;
        _isAnimating = false;
    }
}