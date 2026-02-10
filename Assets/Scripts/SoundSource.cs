using UnityEngine;

/// <summary>
/// A wrapper for the Unity AudioSource component that integrates with the global SoundManager.
/// Automatically registers itself on start and handles volume scaling and playback state.
/// </summary>
public class SoundSource : MonoBehaviour
{
    /// <summary> The category of this sound source (Music or Effect). </summary>
    [SerializeField] private SoundType _type = SoundType.Effect;
    /// <summary> The local maximum volume for this specific source (0-1). scaled by global volume. </summary>
    [SerializeField][Range(0, 1)] private float _maxVolume = 1.0f;
    /// <summary> If false, the source will not play any sounds. </summary>
    [SerializeField] private bool _isActive = true;

    /// <summary> The underlying Unity AudioSource component. </summary>
    [SerializeField] private AudioSource _audioSource;

    /// <summary> Gets the SoundType category of this source. </summary>
    public SoundType Type
    {
        get { return _type; }
    }

    /// <summary>
    /// Gets or sets the local maximum volume (0-1). Triggers a volume update via SoundManager.
    /// </summary>
    public float MaxVolume
    {
        get { return _maxVolume; }
        set
        {
            _maxVolume = Mathf.Clamp01(value);
            UpdateVolume();
        }
    }

    /// <summary>
    /// Gets or sets whether this sound source is active. If set to false, any current playback is stopped.
    /// </summary>
    public bool IsActive
    {
        get { return _isActive; }
        set
        {
            _isActive = value;
            if (!_isActive)
            {
                Stop();
            }
        }
    }

    /// <summary>
    /// Gets or sets the pitch of the audio source.
    /// </summary>
    public float Pitch
    {
        get { return _audioSource != null ? _audioSource.pitch : 1f; }
        set { if (_audioSource != null) _audioSource.pitch = value; }
    }


    /// <summary>
    /// Ensures the AudioSource reference is assigned.
    /// </summary>
    void Awake()
    {
        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
        }
    }

    /// <summary>
    /// Registers this source with the SoundManager.
    /// </summary>
    void Start()
    {
        if (Managers.Sound != null)
        {
            Managers.Sound.Register(this);
        }
    }

    /// <summary>
    /// Unregisters this source from the SoundManager upon destruction.
    /// </summary>
    void OnDestroy()
    {
        if (Managers.Sound != null)
        {
            Managers.Sound.Unregister(this);
        }
    }

    /// <summary>
    /// Updates the actual AudioSource volume based on the provided global multiplier.
    /// </summary>
    /// <param name="globalVolume">The global volume multiplier for this source's type.</param>
    public void UpdateVolume(float globalVolume)
    {
        if (_audioSource != null)
        {
            _audioSource.volume = _maxVolume * globalVolume;
        }
    }

    /// <summary>
    /// Notifies the SoundManager to recalculate the volume for this specific source.
    /// </summary>
    private void UpdateVolume()
    {
        if (Managers.Sound != null)
        {
            Managers.Sound.ChangeSourceVolume(this);
        }
    }

    /// <summary>
    /// Configuration the clip and looping state of the AudioSource.
    /// </summary>
    /// <param name="clip">The AudioClip to assign.</param>
    /// <param name="loop">True to enable looping.</param>
    public void SetClip(AudioClip clip, bool loop)
    {
        if (_audioSource != null)
        {
            _audioSource.clip = clip;
            _audioSource.loop = loop;
        }
    }

    /// <summary>
    /// Returns true if the AudioSource is currently playing.
    /// </summary>
    public bool IsPlaying
    {
        get { return _audioSource != null && _audioSource.isPlaying; }
    }

    /// <summary>
    /// Plays the currently assigned clip if the source is active.
    /// </summary>
    public void Play()
    {
        if (_isActive && _audioSource != null)
        {
            _audioSource.Play();
        }
    }

    /// <summary>
    /// Plays the specified clip as a one-shot effect if the source is active.
    /// </summary>
    /// <param name="clip">The clip to play.</param>
    public void PlayOneShot(AudioClip clip)
    {
        if (_isActive && _audioSource != null)
        {
            _audioSource.PlayOneShot(clip);
        }
    }

    /// <summary>
    /// Plays the currently assigned clip as a one-shot effect if the source is active.
    /// </summary>
    public void PlayOneShot()
    {
        if (_isActive && _audioSource != null && _audioSource.clip != null)
        {
            _audioSource.PlayOneShot(_audioSource.clip);
        }
    }

    /// <summary>
    /// Plays the currently assigned clip as a one-shot effect with a specific volume scale.
    /// The final volume is `(SoundSource.volume * volumeScale)`.
    /// </summary>
    /// <param name="volumeScale">The scale of the volume (0-1).</param>
    public void PlayOneShot(float volumeScale)
    {
        if (_isActive && _audioSource != null && _audioSource.clip != null)
        {
            _audioSource.PlayOneShot(_audioSource.clip, volumeScale);
        }
    }

    /// <summary>
    /// Plays the specified clip as a one-shot effect with a specific volume scale.
    /// </summary>
    /// <param name="clip">The clip to play.</param>
    /// <param name="volumeScale">The scale of the volume (0-1).</param>
    public void PlayOneShot(AudioClip clip, float volumeScale)
    {
        if (_isActive && _audioSource != null)
        {
            _audioSource.PlayOneShot(clip, volumeScale);
        }
    }

    /// <summary>
    /// Stops any sound currently playing from the AudioSource.
    /// </summary>
    public void Stop()
    {
        if (_audioSource != null)
        {
            _audioSource.Stop();
        }
    }

    /// <summary>
    /// Pauses the current playback.
    /// </summary>
    public void Pause()
    {
        if (_audioSource != null)
        {
            _audioSource.Pause();
        }
    }

    /// <summary>
    /// Resumes playback if the source is active.
    /// </summary>
    public void UnPause()
    {
        if (_isActive && _audioSource != null)
        {
            _audioSource.UnPause();
        }
    }
}
