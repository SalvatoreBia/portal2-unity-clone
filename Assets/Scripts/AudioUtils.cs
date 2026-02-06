using UnityEngine;

public static class AudioUtils
{
    /// <summary>
    /// Plays a sound clip that persists across scene loads.
    /// </summary>
    /// <param name="clip">The audio clip to play.</param>
    /// <param name="volume">The volume (0-1).</param>
    public static void PlaySoundPersistent(AudioClip clip, float volume)
    {
        if (clip == null) return;

        GameObject audioObj = new GameObject("PersistentAudio_" + clip.name);
        Object.DontDestroyOnLoad(audioObj);

        AudioSource source = audioObj.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.Play();

        // Destroy the object after the clip has finished playing
        Object.Destroy(audioObj, clip.length);
    }
}
