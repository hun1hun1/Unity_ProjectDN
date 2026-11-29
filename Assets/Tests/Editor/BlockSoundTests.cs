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
        var player = battle.GetPlayer();
        var enemy = battle.GetTarget();
        var ward = AssetDatabase.LoadAssetAtPath<StatusEffectData>("Assets/StatusData/Ward.asset");
        Assert.That(player, Is.Not.Null);
        Assert.That(enemy, Is.Not.Null);
        Assert.That(ward, Is.Not.Null);

        foreach (BattleCharacter defender in new BattleCharacter[] { player, enemy })
        {
            BattleCharacter attacker = defender == player ? (BattleCharacter)enemy : player;
            defender.RestoreHealth(20, 20);
            defender.TakeDamage(1, attacker);
            defender.AddBlock(5);
            Assert.That(defender.StatusEffects.Apply(ward, 1), Is.True);
            defender.TakeDamage(4, attacker);
            Assert.That(defender.GetBlock(), Is.EqualTo(5), "Ward should absorb the hit before block.");
            defender.ResetBlock();
            var existing = GameObject.Find(nameof(GameSfx));
            Assert.That(existing != null && existing.GetComponent<AudioSource>().isPlaying, Is.False,
                "A hit without block, a warded hit, and a block reset should be silent.");

            foreach (var scenario in new[]
            {
                (Damage: 3, Block: 2, Health: 20),
                (Damage: 5, Block: 0, Health: 20),
                (Damage: 7, Block: 0, Health: 18),
            })
            {
                defender.RestoreHealth(20, 20);
                defender.AddBlock(5);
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
