using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages a radio
/// </summary>
public class Radio : MonoBehaviour
{

    [Header("Audio")]
    [SerializeField] private SoundSource _soundSource;

    private bool _isPlaying;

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