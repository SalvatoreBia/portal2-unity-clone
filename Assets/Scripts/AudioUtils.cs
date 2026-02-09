using UnityEngine;

/// <summary>
/// Utility class for handling audio-related operations in the game.
/// </summary>
public static class AudioUtils
{
    /// <summary>
    /// Plays a sound clip that persists across scene loads. 
    /// It creates a temporary GameObject with an AudioSource, plays the clip, and then destroys the object.
    /// </summary>
    /// <param name="clip">The AudioClip to be played.</param>
    /// <param name="volume">The volume level for playback, ranging from 0.0 to 1.0.</param>
    public static void PlaySoundPersistent(AudioClip clip, float volume)
    {
        if (clip == null) return;

        GameObject audioObj = new GameObject("PersistentAudio_" + clip.name);
        Object.DontDestroyOnLoad(audioObj);

        AudioSource source = audioObj.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.Play();

        Object.Destroy(audioObj, clip.length);
    }
}
