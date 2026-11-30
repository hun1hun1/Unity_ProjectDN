using System.Collections.Generic;
using UnityEngine;

public static class GameSfx
{
    private static AudioSource source;
    private static SfxLibrary library;
    private static readonly Dictionary<SfxId, float> lastPlayTime = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        source = null;
        library = null;
        lastPlayTime.Clear();
    }

    public static void Play(SfxId id, float volume = 1f, AudioClip directClip = null)
    {
        if (Application.isPlaying) Play(Resolve(id, directClip), volume);
    }

    internal static void PlayThrottled(SfxId id, float minimumInterval)
    {
        if (!Application.isPlaying) return;
        float now = Time.unscaledTime;
        if (lastPlayTime.TryGetValue(id, out float previous) && now - previous < minimumInterval) return;
        lastPlayTime[id] = now;
        Play(id);
    }

    internal static AudioClip Resolve(SfxId id, AudioClip directClip = null)
    {
        if (id == SfxId.None) return directClip;

        if (library == null) library = Resources.Load<SfxLibrary>(nameof(SfxLibrary));
        return library != null ? library.GetClip(id) : null;
    }

    internal static void Play(AudioClip clip, float volume = 1f)
    {
        if (!Application.isPlaying || clip == null) return;

        if (source == null)
        {
            var player = new GameObject(nameof(GameSfx));
            source = player.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            player.AddComponent<SettingsAudioSource>();
            Object.DontDestroyOnLoad(player);
        }

        source.PlayOneShot(clip, volume);
    }
}
