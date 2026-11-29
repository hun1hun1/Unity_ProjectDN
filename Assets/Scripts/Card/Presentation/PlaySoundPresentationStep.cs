using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Card/Presentation/Steps/Play Sound")]
public sealed class PlaySoundPresentationStep : CardPresentationStep
{
    public SfxId sfxId;
    public AudioClip clip;
    [Range(0, 1)] public float volume = 1;
    public bool waitForCompletion;
    [Tooltip("Let the sound finish on the shared player after the presentation ends.")]
    public bool finishPlayingAfterPresentation;
    public override void Validate() { CheckFinite(volume); if (volume < 0 || volume > 1) throw new System.ArgumentOutOfRangeException(nameof(volume)); }
    public override IEnumerator Play(CardPresentationContext context)
    {
        AudioClip sound = GameSfx.Resolve(sfxId, clip);
        if (sound == null) yield break;
        if (finishPlayingAfterPresentation) GameSfx.Play(sound, volume);
        else context.Sound(sound, volume);
        if (waitForCompletion) yield return context.Wait(sound.length);
    }
}
