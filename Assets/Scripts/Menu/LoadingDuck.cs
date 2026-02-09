using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the loading bar animation featuring a walking duck sprite.
/// Handles progress calculation with easing and frame-independent animation.
/// </summary>
[RequireComponent(typeof(Slider))]
public class LoadingDuck : MonoBehaviour
{
    /// <summary>
    /// Reference to the Slider component used for the loading bar.
    /// </summary>
    private Slider loadingSlider;

    /// <summary>
    /// The Image component that displays the walking duck sprite on the slider handle.
    /// </summary>
    public Image duckHandleImage;

    /// <summary>
    /// Array of sprites used for the duck's walking animation.
    /// </summary>
    public Sprite[] duckSprites;

    /// <summary>
    /// Multiplier to control the speed of the duck's walk animation relative to progress.
    /// </summary>
    public float animationSpeedMultiplier = 10.0f;

    /// <summary>
    /// Total duration of the loading animation in seconds.
    /// </summary>
    private float duration = 4.0f;

    /// <summary>
    /// Accumulates the time passed since the animation started.
    /// </summary>
    private float _elapsedTime;

    /// <summary>
    /// Tracks the virtual distance walked by the duck to determine which sprite to show.
    /// </summary>
    private float _distanceWalked;

    /// <summary>
    /// Flag indicating if the loading animation has completed.
    /// </summary>
    private bool _hasFinished = false;

    /// <summary>
    /// Whether the loading duck animation is currently active.
    /// </summary>
    private bool _isPlaying = false;

    /// <summary>
    /// Caches the Slider component on initialization.
    /// </summary>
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

    /// <summary>
    /// Updates the loading progress and duck animation every frame.
    /// Uses unscaled delta time to ensure smooth operation during transitions or pauses.
    /// </summary>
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
