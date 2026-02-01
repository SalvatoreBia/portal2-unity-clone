using UnityEngine;
using UnityEngine.UI;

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

    public void Play(float duration)
    {
        this.duration = duration;
        _isPlaying = true;
        _elapsedTime = 0f;
        _distanceWalked = 0f;
        _hasFinished = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (!_isPlaying) return;

        if (_elapsedTime < duration)
        {
            // Use unscaledDeltaTime so the loading bar works even if Time.timeScale is 0 (paused)
            // Clamp delta time to prevent huge jumps (e.g. on game startup)
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            
            _elapsedTime += dt;
            
            // Calculate linear progress (0 to 1)
            float t = Mathf.Clamp01(_elapsedTime / duration);
            
            // Apply Ease Out Quad: 1 - (1-t)^2
            float progress = 1.0f - (1.0f - t) * (1.0f - t);
            
            // Update slider value
            if (loadingSlider != null)
            {
                loadingSlider.value = Mathf.Lerp(0, 100, progress);
            }

            // Animate duck
            if (duckHandleImage != null && duckSprites != null && duckSprites.Length > 0)
            {
                _distanceWalked = progress * (animationSpeedMultiplier * duration);
                
                // Determine sprite index
                int spriteIndex = (int)_distanceWalked % duckSprites.Length;
                duckHandleImage.sprite = duckSprites[spriteIndex];
            }
        }
        else if (!_hasFinished)
        {
            // Loading finished
            _hasFinished = true;
            _isPlaying = false;
        }
    }
}
