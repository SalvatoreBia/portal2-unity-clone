using UnityEngine;

public class PlayerSoundManager : MonoBehaviour
{
    private static PlayerSoundManager _instance;
    public static PlayerSoundManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<PlayerSoundManager>();
            }
            return _instance;
        }
    }

    [Header("Audio Sources")]
    [SerializeField] private SoundSource _soundSource;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip _portalShootClip;
    [SerializeField] private AudioClip _warpClip;
    [SerializeField] private AudioClip _holdClip;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    public void PlayPortalShootSound()
    {
        _soundSource?.PlayOneShot(_portalShootClip);
    }

    public void PlayWarpSound()
    {
        _soundSource?.PlayOneShot(_warpClip);
    }

    public void PlayHoldSound()
    {
        if (_soundSource != null && _holdClip != null)
        {
            _soundSource.SetClip(_holdClip, true);
            _soundSource.Play();
        }
    }

    public void StopHoldSound()
    {
        _soundSource?.Stop();
    }
}
