using UnityEngine;

/// <summary>
/// Handles the playback of player-related sound effects and music.
/// Provides an interface for other components to trigger specific sounds like portal shooting or warping.
/// </summary>
public class PlayerSoundCommunicator : MonoBehaviour
{
    [Header("Audio Sources")]
    /// <summary> The sound source used for playing one-shot effects like shots and warps. </summary>
    [SerializeField] private SoundSource _effectsSource;
    /// <summary> The sound source used for playing music or ambient tracks. </summary>
    [SerializeField] private SoundSource _musicSource;

    [Header("Audio Clips")]
    /// <summary> Clip played when a portal is fired. </summary>
    [SerializeField] private AudioClip _portalShootClip;
    /// <summary> Clip played when the player teleports through a portal. </summary>
    [SerializeField] private AudioClip _warpClip;
    /// <summary> Clip played (looped) when the player is holding a physics object. </summary>
    [SerializeField] private AudioClip _holdClip;

    /// <summary>
    /// Plays the portal shooting sound effect.
    /// </summary>
    public void PlayPortalShootSound()
    {
        _effectsSource?.PlayOneShot(_portalShootClip);
    }

    /// <summary>
    /// Plays the portal teleportation (warp) sound effect.
    /// </summary>
    public void PlayWarpSound()
    {
        _effectsSource?.PlayOneShot(_warpClip);
    }

    /// <summary>
    /// Starts playing the looped hold sound effect.
    /// </summary>
    public void PlayHoldSound()
    {
        if (_effectsSource != null && _holdClip != null)
        {
            _effectsSource.SetClip(_holdClip, true);
            _effectsSource.Play();
        }
    }

    /// <summary>
    /// Stops the looped hold sound effect.
    /// </summary>
    public void StopHoldSound()
    {
        _effectsSource?.Stop();
    }
}

