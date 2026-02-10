using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages a radio
/// </summary>
public class Radio : MonoBehaviour
{

    /// <summary>
    /// The SoundSource component used for the button sound effects.
    /// </summary>
    [Header("Audio")]
    [SerializeField] private SoundSource _soundSource;

    /// <summary>
    /// The state of the radio
    /// </summary>
    private bool _isPlaying;

    /// <summary>
    /// Start function, to set the initial state of the radio
    /// </summary>
    private void Start()
    {
        _isPlaying = true;
    }

    /// <summary>
    /// Toggles the play state of the radio
    /// </summary>
    public void TogglePlay()
    {
        if (_isPlaying)
            _soundSource.Stop();
        else
            _soundSource.Play();
        _isPlaying = !_isPlaying;
    }

    public bool IsPlaying(){
        return _isPlaying;
    }

}