using UnityEngine;
using System.Collections;

public class SoundSource : MonoBehaviour {
    [SerializeField] private SoundType _type = SoundType.Effect;
    [SerializeField] [Range(0, 1)] private float _maxVolume = 1.0f;
    [SerializeField] private bool _isActive = true;

    [SerializeField] private AudioSource _audioSource;

    public SoundType Type {
        get { return _type; }
    }

    public float MaxVolume {
        get { return _maxVolume; }
        set {
            _maxVolume = Mathf.Clamp01(value);
            UpdateVolume();
        }
    }

    public bool IsActive {
        get { return _isActive; }
        set {
            _isActive = value;
            if (!_isActive) {
                Stop();
            }
        }
    }

    void Awake() {
        if (_audioSource == null) {
            _audioSource = GetComponent<AudioSource>();
        }
    }

    void Start() {
        if (Managers.Sound != null) {
            Managers.Sound.Register(this);
        }
    }

    void OnDestroy() {
        if (Managers.Sound != null) {
            Managers.Sound.Unregister(this);
        }
    }

    public void UpdateVolume(float globalVolume) {
        if (_audioSource != null) {
            _audioSource.volume = _maxVolume * globalVolume;
        }
    }
    
    private void UpdateVolume() {
        if (Managers.Sound != null) {
             Managers.Sound.ChangeSourceVolume(this);
        }
    }

    public void SetClip(AudioClip clip, bool loop)
    {
        if (_audioSource != null)
        {
            _audioSource.clip = clip;
            _audioSource.loop = loop;
        }
    }

    public void Play() {
        if (_isActive && _audioSource != null) {
            _audioSource.Play();
        }
    }

    public void PlayOneShot(AudioClip clip) {
        if (_isActive && _audioSource != null) {
            _audioSource.PlayOneShot(clip);
        }
    }

    public void PlayOneShot() {
        if (_isActive && _audioSource != null && _audioSource.clip != null) {
            _audioSource.PlayOneShot(_audioSource.clip);
        }
    }

    public void Stop() {
        if (_audioSource != null) {
            _audioSource.Stop();
        }
    }

    public void Pause() {
        if (_audioSource != null) {
            _audioSource.Pause();
        }
    }

    public void UnPause() {
        if (_isActive && _audioSource != null) {
            _audioSource.UnPause();
        }
    }
}
