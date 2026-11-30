using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class SelectedBattleSoundTests
{
    [TestCase(16, "ward-absorb")]
    [TestCase(17, "ammo-reload")]
    [TestCase(18, "gatekeeper-open")]
    [TestCase(19, "bell-charge")]
    [TestCase(20, "bell-strike")]
    [TestCase(21, "hourglass-charge")]
    [TestCase(22, "hourglass-burst")]
    [TestCase(78, "broken-bell-resonance")]
    public void SelectedCueResolvesToItsImportedClip(int id, string clipName)
    {
        var library = Resources.Load<SfxLibrary>(nameof(SfxLibrary));
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Battle/{clipName}.wav");
        Assert.That(clip, Is.Not.Null);
        Assert.That(library.GetClip((SfxId)id), Is.SameAs(clip));
    }

    [TestCase("BrokenBell/BrokenBell_Special", 19, 2)]
    [TestCase("BrokenBell/BrokenBell_Attack_1", 20, 3)]
    [TestCase("InvertedHourglass/InvertedHourglass_Special_2", 21, 2)]
    [TestCase("InvertedHourglass/InvertedHourglass_Attack", 22, 3)]
    [TestCase("BrokenBell/BrokenBell_Attack_2", 78, 2)]
    public void EnemyCueIsAtItsPreparationOrImpactStep(string path, int id, int index)
    {
        var action = AssetDatabase.LoadAssetAtPath<EnemyAction>($"Assets/Enemy/{path}.asset");
        var matches = action.presentation.beforeImpact.OfType<PlaySoundPresentationStep>().ToArray();
        Assert.That(matches.Select(step => (int)step.sfxId), Is.EqualTo(new[] {id}));
        Assert.That(action.presentation.beforeImpact[index], Is.SameAs(matches[0]));
        Assert.That(matches[0].waitForCompletion, Is.False);
        Assert.That(matches[0].finishPlayingAfterPresentation, Is.EqualTo(id is 19 or 20 or 22));
    }

    [UnityTest]
    public IEnumerator LoadingAmmoPlaysOnlyWhenCurrentAmmoIncreases()
    {
        yield return new EnterPlayMode();
        yield return VerifyReload();
    }

    private static IEnumerator VerifyReload()
    {
        var holder = new GameObject("Ammo sound test");
        try
        {
            var ammo = holder.AddComponent<AmmoSystem>();
            var source = GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>();
            if (source != null) source.Stop();

            Assert.That(ammo.Load(ammo.MaxAmmo), Is.EqualTo(ammo.MaxAmmo));
            source = GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>();
            Assert.That(source, Is.Not.Null);
            Assert.That(source.isPlaying, Is.True);
            source.Stop();

            Assert.That(ammo.Load(1), Is.Zero);
            Assert.That(source.isPlaying, Is.False);
        }
        finally { Object.Destroy(holder); }
        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator RestoreEditMode()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }
}
