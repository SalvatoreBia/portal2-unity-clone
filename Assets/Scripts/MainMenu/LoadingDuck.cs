using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

[RequireComponent(typeof(Slider))]
public class LoadingDuck : MonoBehaviour

{
    private Slider loadingSlider;
    public Image duckHandleImage;
    public Sprite[] duckSprites;
    public float animationSpeedMultiplier = 10.0f;
    public float duration = 4.0f;

    private float _elapsedTime;
    private float _lastProgress;
    private float _distanceWalked;
    private bool _hasFinished = false;

    public UnityEvent OnLoadingComplete;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        loadingSlider = GetComponent<Slider>();
        
        // Try to find the handle image if not assigned
        if (duckHandleImage == null && loadingSlider != null && loadingSlider.handleRect != null)
        {
            duckHandleImage = loadingSlider.handleRect.GetComponent<Image>();
        }

        _elapsedTime = 0f;
        _lastProgress = 0f;
        _distanceWalked = 0f;
        _hasFinished = false;
        
        if (loadingSlider != null)
        {
            loadingSlider.minValue = 0;
            loadingSlider.maxValue = 100;
            loadingSlider.value = 0;
        }
    }



    // Update is called once per frame
    void Update()
    {
        if (_elapsedTime < duration)
        {
            // Use unscaledDeltaTime so the loading bar works even if Time.timeScale is 0 (paused)
            _elapsedTime += Time.unscaledDeltaTime;
            
            // Calculate linear progress (0 to 1)
            float t = Mathf.Clamp01(_elapsedTime / duration);
            
            // Apply Ease Out Quad: 1 - (1-t)^2
            float progress = 1.0f - (1.0f - t) * (1.0f - t);
            
            // Update slider value
            if (loadingSlider != null)
            {
                loadingSlider.value = Mathf.Lerp(0, 100, progress);
            }

            // Calculate instantaneous speed based on progress change
            // progress goes from 0 to 1, multiply by 100 to visualize it better if needed, 
            // but for animation we just need a rate of change.
            float currentProgress = progress;
            float speed = (currentProgress - _lastProgress) / Time.unscaledDeltaTime;
            _lastProgress = currentProgress;

            // Animate duck
            if (duckHandleImage != null && duckSprites != null && duckSprites.Length > 0)
            {
                // Advance distance based on speed
                // _distanceWalked += speed * animationSpeedMultiplier * Time.deltaTime;
                
                // FIXED: Use constant walking speed or proportional to elapsed time to ensure consistent animation
                // Using speed calculated from lerp might be very small at ends (ease out).
                // Let's just animate based on time if moving.
                 _distanceWalked += animationSpeedMultiplier * Time.unscaledDeltaTime;
                
                // Determine sprite index
                int spriteIndex = (int)_distanceWalked % duckSprites.Length;
                duckHandleImage.sprite = duckSprites[spriteIndex];
            }
        }
        else if (!_hasFinished)
        {
            // Loading finished
            _hasFinished = true;
            OnLoadingComplete?.Invoke();
        }
    }
}
