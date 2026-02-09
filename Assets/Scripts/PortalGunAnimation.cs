using UnityEngine;
using System.Collections;

/// <summary>
/// Manages the visual feedback for the portal gun, including material color transitions and particle effects during firing.
/// </summary>
public class PortalGunAnimation : MonoBehaviour
{
    [Header("References")]
    /// <summary> The renderer whose material will be animated (the "LastActionDetail" part of the gun). </summary>
    [Tooltip("The Renderer for the detail strip on the gun.")]
    [SerializeField] private Renderer detailRenderer; 
    /// <summary> The point in space where particles will be spawned. </summary>
    [Tooltip("Ejection point for firing particles.")]
    [SerializeField] private Transform particlePoint;
    /// <summary> The particle system prefab to spawn when firing. </summary>
    [Tooltip("Prefab for muzzle flash particles.")]
    [SerializeField] private ParticleSystem particlePrefab;
    
    [Header("Portal Colors")]
    /// <summary> Color for the blue (Atlas) portal effects. </summary>
    public Color32 colorA = new Color32(0, 180, 255, 255);  
    /// <summary> Color for the orange (P-Body) portal effects. </summary>
    public Color32 colorB = new Color32(255, 120, 0, 255); 
    /// <summary> The default neutral color when not firing. </summary>
    public Color32 idleColor = new Color32(97, 166, 183, 255);

    [Header("Animation Settings")]
    /// <summary> Duration of the transition from idle to the shot color. </summary>
    public float shotTransitionDuration = 0.2f;
    /// <summary> Duration of the transition back to the idle color. </summary>
    public float returnToIdleDuration = 0.4f;

    /// <summary> The instanced material belonging to the detail renderer. </summary>
    private Material _mat;
    
    /// <summary> The starting color of the current animation segment. </summary>
    private Color _currentBaseColor;
    /// <summary> The target color of the current animation segment. </summary>
    private Color _currentTargetColor;
    /// <summary> Normalized progress (0 to 1) of the visual transition. </summary>
    private float _currentT;
    
    /// <summary> Reference to the currently running animation coroutine. </summary>
    private Coroutine _animationCoroutine;

    /// <summary>
    /// Initializes the material and prepares the initial idle state.
    /// </summary>
    void Start()
    {
        if (detailRenderer != null)
        {
            _mat = detailRenderer.material;
            
            _currentBaseColor = idleColor;
            _currentTargetColor = idleColor;
            _currentT = 1.0f;

            _mat.SetColor("_Color_Base", idleColor);
            _mat.SetColor("_Color_Target", idleColor);
            _mat.SetFloat("_Progress", 1.0f);
        }
        else
        {
            Debug.LogError($"Renderer not found on {gameObject.name}. Please assign detailRenderer in the Inspector.");
        }
    }

    /// <summary>
    /// Triggers the visual effects for a blue portal shot.
    /// </summary>
    public void Launch_Blue()
    {
        SpawnParticle(colorA);
        HandleShot(colorA);
    }

    /// <summary>
    /// Triggers the visual effects for an orange portal shot.
    /// </summary>
    public void Launch_Red()
    {
        SpawnParticle(colorB);
        HandleShot(colorB);
    }

    /// <summary>
    /// Initiates the color transition sequence for a shot.
    /// Interrupts any existing animation and starts from the current visual color.
    /// </summary>
    /// <param name="shotColor">The color representing the portal type fired.</param>
    private void HandleShot(Color shotColor)
    {
        Color startColor = GetCurrentApparentColor();

        if (_animationCoroutine != null) StopCoroutine(_animationCoroutine);
        _animationCoroutine = StartCoroutine(ShotSequence(startColor, shotColor));
    }

    /// <summary>
    /// Spawns a firing particle effect with the specified color at the particle point.
    /// </summary>
    /// <param name="color">The color to apply to the particle system.</param>
    private void SpawnParticle(Color color)
    {
        if (particlePoint != null && particlePrefab != null)
        {
            ParticleSystem ps = Instantiate(particlePrefab, particlePoint.position, particlePoint.rotation);
            var main = ps.main;
            main.startColor = color;
        }
    }

    /// <summary>
    /// Calculates the current apparent color based on the animation progress.
    /// </summary>
    /// <returns>The interpolated color currently visible on the gun.</returns>
    private Color GetCurrentApparentColor()
    {
        return Color.Lerp(_currentBaseColor, _currentTargetColor, _currentT);
    }

    /// <summary>
    /// Orchestrates the full shot sequence: transition to shot color, then return to idle.
    /// </summary>
    /// <param name="startColor">The color the gun starts from.</param>
    /// <param name="shotColor">The specific color of the portal shot.</param>
    private IEnumerator ShotSequence(Color startColor, Color shotColor)
    {
        yield return StartCoroutine(AnimateToColor(startColor, shotColor, shotTransitionDuration));
        yield return StartCoroutine(AnimateToColor(shotColor, idleColor, returnToIdleDuration));
    }

    /// <summary>
    /// Performs a smooth color transition over a specified duration by updating shader properties.
    /// </summary>
    /// <param name="fromColor">Starting color.</param>
    /// <param name="toColor">Target color.</param>
    /// <param name="duration">How long the transition should take.</param>
    private IEnumerator AnimateToColor(Color fromColor, Color toColor, float duration)
    {
        _currentBaseColor = fromColor;
        _currentTargetColor = toColor;
        _currentT = 0f;

        _mat.SetColor("_Color_Base", fromColor);
        _mat.SetColor("_Color_Target", toColor);

        float softness = _mat.HasProperty("_Softness") ? _mat.GetFloat("_Softness") : 0.2f;
        _mat.SetFloat("_Progress", -softness);

        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / duration);
            
            _currentT = Mathf.SmoothStep(0, 1, rawT);
            
            float shaderProgress = Mathf.Lerp(-softness, 1f, _currentT);
            
            _mat.SetFloat("_Progress", shaderProgress);
            
            yield return null;
        }

        _currentT = 1.0f;
        _mat.SetFloat("_Progress", 1.0f);
    }
}