using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Implements IGameManager to manage global audio settings and source registration.
/// Handles volume scaling for music and sound effects across all registered SoundSource components.
/// </summary>
public class SoundManager : MonoBehaviour, IGameManager
{
    /// <summary> Gets the current initialization status of the manager. </summary>
    public ManagerStatus status { get; private set; }

    /// <summary> Backing field for music volume, serialized for Inspector access. </summary>
    [Range(0, 1)][SerializeField] private float _musicVolume = 1.0f;
    /// <summary> Backing field for effects volume, serialized for Inspector access. </summary>
    [Range(0, 1)][SerializeField] private float _effectsVolume = 1.0f;

    /// <summary> Internal list of all registered music sources. </summary>
    private List<SoundSource> _musicSources;
    /// <summary> Internal list of all registered sound effect sources. </summary>
    private List<SoundSource> _effectSources;

    /// <summary>
    /// Gets or sets the global music volume (0-1). Updates all registered music sources and saves to PlayerPrefs.
    /// </summary>
    public float MusicVolume
    {
        get { return _musicVolume; }
        set
        {
            _musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("MusicVolume", _musicVolume);
            UpdateMusicVolume();
        }
    }

    /// <summary>
    /// Gets or sets the global effects volume (0-1). Updates all registered effect sources and saves to PlayerPrefs.
    /// </summary>
    public float EffectsVolume
    {
        get { return _effectsVolume; }
        set
        {
            _effectsVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("EffectsVolume", _effectsVolume);
            UpdateEffectsVolume();
        }
    }

    /// <summary>
    /// Initializes the manager, loading volume settings from PlayerPrefs and creating source lists.
    /// </summary>
    public void Startup()
    {
        Debug.Log("SoundManager starting...");

        if (PlayerPrefs.HasKey("MusicVolume"))
        {
            _musicVolume = PlayerPrefs.GetFloat("MusicVolume");
        }
        if (PlayerPrefs.HasKey("EffectsVolume"))
        {
            _effectsVolume = PlayerPrefs.GetFloat("EffectsVolume");
        }
        _musicSources = new List<SoundSource>();
        _effectSources = new List<SoundSource>();
        status = ManagerStatus.Started;
    }

    /// <summary>
    /// Registers a SoundSource with the manager so its volume can be globally controlled.
    /// </summary>
    /// <param name="source">The SoundSource component to register.</param>
    public void Register(SoundSource source)
    {
        if (source.Type == SoundType.Music)
        {
            if (!_musicSources.Contains(source))
            {
                _musicSources.Add(source);
            }
        }
        else
        {
            if (!_effectSources.Contains(source))
            {
                _effectSources.Add(source);
            }
        }
        ChangeSourceVolume(source);
    }

    /// <summary>
    /// Unregisters a SoundSource, removing it from global volume updates.
    /// </summary>
    /// <param name="source">The SoundSource component to unregister.</param>
    public void Unregister(SoundSource source)
    {
        if (source == null || _musicSources == null || _effectSources == null) return;

        if (source.Type == SoundType.Music)
        {
            if (_musicSources.Contains(source))
            {
                _musicSources.Remove(source);
            }
        }
        else
        {
            if (_effectSources.Contains(source))
            {
                _effectSources.Remove(source);
            }
        }
    }

    /// <summary>
    /// Forces an immediate volume update on a specific SoundSource based on global settings.
    /// </summary>
    /// <param name="source">The SoundSource to update.</param>
    public void ChangeSourceVolume(SoundSource source)
    {
        float globalVolume = (source.Type == SoundType.Music) ? _musicVolume : _effectsVolume;
        source.UpdateVolume(globalVolume);
    }

    /// <summary>
    /// Iterates through all registered music sources and updates their volume.
    /// </summary>
    private void UpdateMusicVolume()
    {
        foreach (SoundSource source in _musicSources)
        {
            if (source != null) source.UpdateVolume(_musicVolume);
        }
    }

    /// <summary>
    /// Iterates through all registered effect sources and updates their volume.
    /// </summary>
    private void UpdateEffectsVolume()
    {
        foreach (SoundSource source in _effectSources)
        {
            if (source != null) source.UpdateVolume(_effectsVolume);
        }
    }

    /// <summary>
    /// Pauses all registered sound sources (music and effects).
    /// </summary>
    public void PauseAllSounds()
    {
        foreach (SoundSource source in _musicSources)
        {
            if (source != null) source.Pause();
        }
        foreach (SoundSource source in _effectSources)
        {
            if (source != null) source.Pause();
        }
    }

    /// <summary>
    /// Unpauses all registered sound sources (music and effects).
    /// </summary>
    public void UnpauseAllSounds()
    {
        foreach (SoundSource source in _musicSources)
        {
            if (source != null) source.UnPause();
        }
        foreach (SoundSource source in _effectSources)
        {
            if (source != null) source.UnPause();
        }
    }
}
