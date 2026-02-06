using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SoundManager : MonoBehaviour, IGameManager {
    public ManagerStatus status { get; private set; }

    [Range(0, 1)] [SerializeField] private float _musicVolume = 1.0f;
    [Range(0, 1)] [SerializeField] private float _effectsVolume = 1.0f;


    private List<SoundSource> _musicSources;
    private List<SoundSource> _effectSources;

    public float MusicVolume {
        get { return _musicVolume; }
        set {
            _musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("MusicVolume", _musicVolume);
            UpdateMusicVolume();
        }
    }

    public float EffectsVolume {
        get { return _effectsVolume; }
        set {
            _effectsVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("EffectsVolume", _effectsVolume);
            UpdateEffectsVolume();
        }
    }


    public void Startup() {
        Debug.Log("SoundManager starting...");
        
        // Load settings
        if (PlayerPrefs.HasKey("MusicVolume")) {
            _musicVolume = PlayerPrefs.GetFloat("MusicVolume");
        }
        if (PlayerPrefs.HasKey("EffectsVolume")) {
            _effectsVolume = PlayerPrefs.GetFloat("EffectsVolume");
        }
        _musicSources = new List<SoundSource>();
        _effectSources = new List<SoundSource>();
        status = ManagerStatus.Started;
    }

    public void Register(SoundSource source) {
        if (source.Type == SoundType.Music) {
            if (!_musicSources.Contains(source)) {
                _musicSources.Add(source);
            }
        } else {
            if (!_effectSources.Contains(source)) {
                _effectSources.Add(source);
            }
        }
        ChangeSourceVolume(source);
    }

    public void Unregister(SoundSource source) {
         if (source.Type == SoundType.Music) {
            if (_musicSources.Contains(source)) {
                _musicSources.Remove(source);
            }
        } else {
            if (_effectSources.Contains(source)) {
                _effectSources.Remove(source);
            }
        }
    }

    public void ChangeSourceVolume(SoundSource source) {


        float globalVolume = (source.Type == SoundType.Music) ? _musicVolume : _effectsVolume;
        source.UpdateVolume(globalVolume);
    }

    private void UpdateMusicVolume() {

        foreach (SoundSource source in _musicSources) {
            source.UpdateVolume(_musicVolume);
        }
    }

    private void UpdateEffectsVolume() {

        foreach (SoundSource source in _effectSources) {
            source.UpdateVolume(_effectsVolume);
        }
    }


}
