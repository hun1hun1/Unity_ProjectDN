using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class BlockSoundTests
{
    [TestCase(SfxId.BlockImpact, "block-impact")]
    [TestCase(SfxId.BlockBreak, "sfxmint-sword-break-08-trimmed")]
    public void SharedLibraryResolvesRequestedBlockClip(SfxId id, string clipName)
    {
        var library = Resources.Load<SfxLibrary>(nameof(SfxLibrary));
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Battle/{clipName}.wav");
        Assert.That(library, Is.Not.Null);
        Assert.That(clip, Is.Not.Null);
        Assert.That(library.GetClip(id), Is.SameAs(clip));
    }

    [UnityTearDown]
    public IEnumerator ExitPlayModeIfNeeded()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator PlayerAndEnemyPlayTheSoundForTheirActualBlockLoss()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("BattleScene");
        yield return null;

        var battle = Object.FindFirstObjectByType<BattleManager>();
        Assert.That(battle, Is.Not.Null);
        float deadline = Time.realtimeSinceStartup + 15f;
        while ((!battle.CanInspectCards || battle.HandsAreMoving) && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(battle.CanInspectCards && !battle.HandsAreMoving, Is.True);
        yield return null;
        var player = battle.GetPlayer();
        var enemy = battle.GetTarget();
        var ward = AssetDatabase.LoadAssetAtPath<StatusEffectData>("Assets/StatusData/Ward.asset");
        Assert.That(player, Is.Not.Null);
        Assert.That(enemy, Is.Not.Null);
        Assert.That(ward, Is.Not.Null);

        foreach (BattleCharacter defender in new BattleCharacter[] { player, enemy })
        {
            BattleCharacter attacker = defender == player ? (BattleCharacter)enemy : player;
            var existing = GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>();
            if (existing != null) existing.Stop();
            defender.RestoreHealth(20, 20);
            defender.TakeDamage(1, attacker);
            existing = GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>();
            Assert.That(existing != null && existing.isPlaying, Is.False, "A hit without block or Ward should be silent.");
            defender.AddBlock(5);
            Assert.That(defender.StatusEffects.Apply(ward, 1), Is.True);
            existing = GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>();
            if (existing != null) existing.Stop();
            defender.TakeDamage(4, attacker);
            Assert.That(defender.GetBlock(), Is.EqualTo(5), "Ward should absorb the hit before block.");
            Assert.That(defender.StatusEffects.HasStatus(StatusEffectType.Ward), Is.False);
            existing = GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>();
            Assert.That(existing, Is.Not.Null, "A consumed Ward should use the shared SFX player.");
            Assert.That(existing.isPlaying, Is.True, "A consumed Ward should play its own sound.");
            existing.Stop();
            defender.ResetBlock();
            Assert.That(existing.isPlaying, Is.False, "Resetting block should be silent.");

            foreach (var scenario in new[]
            {
                (Damage: 3, Block: 2, Health: 20),
                (Damage: 5, Block: 0, Health: 20),
                (Damage: 7, Block: 0, Health: 18),
            })
            {
                defender.RestoreHealth(20, 20);
                defender.AddBlock(5);
                existing.Stop();
                defender.TakeDamage(scenario.Damage, attacker);
                string description = $"{defender.GetType().Name} with damage {scenario.Damage}";
                Assert.That(defender.GetBlock(), Is.EqualTo(scenario.Block), description);
                Assert.That(defender.GetCurrentHP(), Is.EqualTo(scenario.Health), description);

                var shared = GameObject.Find(nameof(GameSfx));
                Assert.That(shared, Is.Not.Null, description);
                var audio = shared.GetComponent<AudioSource>();
                Assert.That(audio.isPlaying, Is.True, description);
                // The collision clip lasts 0.24 s and the break clip lasts 0.50 s.
                yield return new WaitForSecondsRealtime(.35f);
                Assert.That(audio.isPlaying, Is.EqualTo(scenario.Block == 0), description);
                audio.Stop();
            }
        }
    }
}
