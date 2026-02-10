using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the loading bar animation featuring a walking duck sprite.
/// Handles progress calculation with easing and frame-independent animation.
/// </summary>
[RequireComponent(typeof(Slider))]
public class LoadingDuck : MonoBehaviour
{
    private Slider loadingSlider;
    public Image duckHandleImage;
    public Sprite[] duckSprites;
    public float animationSpeedMultiplier = 10.0f;
    private float duration = 4.0f;
    private float _elapsedTime;
    private float _distanceWalked;
    private bool _hasFinished = false;
    private bool _isPlaying = false;

    void Awake()
    {
        loadingSlider = GetComponent<Slider>();
    }

    /// <summary>
    /// Starts the loading animation with a specified duration.
    /// </summary>
    /// <param name="duration">The time it should take to complete the loading bar.</param>
    public void Play(float duration)
    {
        this.duration = duration;
        _isPlaying = true;
        _elapsedTime = 0f;
        _distanceWalked = 0f;
        _hasFinished = false;
    }

    void Update()
    {
        if (!_isPlaying) return;

        if (_elapsedTime < duration)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _elapsedTime += dt;
            
            float t = Mathf.Clamp01(_elapsedTime / duration);
            
            // Apply Ease Out Quad for a smoother feel
            float progress = 1.0f - (1.0f - t) * (1.0f - t);
            
            if (loadingSlider != null)
            {
                loadingSlider.value = Mathf.Lerp(0, 100, progress);
            }

            if (duckHandleImage != null && duckSprites != null && duckSprites.Length > 0)
            {
                _distanceWalked = progress * (animationSpeedMultiplier * duration);
                
                int spriteIndex = (int)_distanceWalked % duckSprites.Length;
                duckHandleImage.sprite = duckSprites[spriteIndex];
            }
        }
        else if (!_hasFinished)
        {
            _hasFinished = true;
            _isPlaying = false;
        }
    }
}
