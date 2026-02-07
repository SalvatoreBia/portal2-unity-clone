using UnityEngine;

public class PlayerSoundCommunicator : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private SoundSource _effectsSource;
    [SerializeField] private SoundSource _musicSource;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip _portalShootClip;
    [SerializeField] private AudioClip _warpClip;
    [SerializeField] private AudioClip _holdClip;

    public void PlayPortalShootSound()
    {
        _effectsSource?.PlayOneShot(_portalShootClip);
    }

    public void PlayWarpSound()
    {
        _effectsSource?.PlayOneShot(_warpClip);
    }

    public void PlayHoldSound()
    {
        if (_effectsSource != null && _holdClip != null)
        {
            _effectsSource.SetClip(_holdClip, true);
            _effectsSource.Play();
        }
    }

    public void StopHoldSound()
    {
        _effectsSource?.Stop();
    }
}
