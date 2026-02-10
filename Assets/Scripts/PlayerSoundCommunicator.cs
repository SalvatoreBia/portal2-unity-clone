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

    [Header("Movement Sounds")]
    [SerializeField] private SoundSource _movementSource;
    [SerializeField] [Range(0f, 1f)] private float _walkVolume = 0.5f;
    [SerializeField] private AudioClip _jumpClip;
    [SerializeField] [Range(0f, 1f)] private float _jumpVolume = 1.0f;
    [SerializeField] private AudioClip _landClip;
    [SerializeField] [Range(0f, 1f)] private float _landVolume = 1.0f;
    [SerializeField] private AudioClip _walkClip;

    public void PlayJumpSound()
    {
        if (_effectsSource != null && _jumpClip != null)
        {
            // Force volume update ensures the source is ready, though PlayOneShot handles volume scale too
            _effectsSource.PlayOneShot(_jumpClip, _jumpVolume);
        }
        else
        {
             Debug.LogWarning($"[PlayerSoundCommunicator] Jump sound failed. Source: {_effectsSource}, Clip: {_jumpClip}");
        }
    }

    public void PlayLandSound()
    {
        if (_effectsSource != null && _landClip != null)
        {
            _effectsSource.PlayOneShot(_landClip, _landVolume);
        }
    }

    /// <summary>
    /// Updates the walking sound.
    /// </summary>
    /// <param name="isWalking">True if the player is moving on ground.</param>
    /// <param name="currentSpeed">Current absolute speed of the player.</param>
    public void UpdateWalkSound(bool isWalking, float currentSpeed)
    {
        if (_movementSource == null || _walkClip == null) return;

        if (isWalking)
        {
            // Ensure correct clip is set for looping
            if (_movementSource.IsPlaying == false)
            {
                 _movementSource.SetClip(_walkClip, true);
                 _movementSource.MaxVolume = _walkVolume; // Set volume
                 _movementSource.Play();
            }

            // Modulate pitch based on absolute speed
            // Request: Normal (1.0) at speed 5, Fast (e.g. 2.0 or just higher) at speed 10.
            // Formula: Pitch = currentSpeed / 5.0f
            // 5/5 = 1.0 (Normal)
            // 10/5 = 2.0 (Fast)
            float targetPitch = Mathf.Clamp(currentSpeed / 5.0f, 0.5f, 3.0f);
            _movementSource.Pitch = targetPitch;
        }
        else
        {
            if (_movementSource.IsPlaying)
            {
                _movementSource.Stop();
            }
        }
    }

    /// <summary>
    /// Stops all movement-related sounds (walking, jumping, landing).
    /// </summary>
    public void StopMovementSounds()
    {
        if (_movementSource != null && _movementSource.IsPlaying)
        {
            _movementSource.Stop();
        }
    }
}

