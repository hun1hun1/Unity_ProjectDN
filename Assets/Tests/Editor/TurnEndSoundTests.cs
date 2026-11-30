using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class TurnEndSoundTests
{
    [UnityTearDown]
    public IEnumerator ExitBattle()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator TurnEndButtonOnlyPlaysSoundWhenTheTurnEndIsAccepted()
    {
        yield return new EnterPlayMode();
        yield return VerifyTurnEndSound();
    }

    private static IEnumerator VerifyTurnEndSound()
    {
        var loading = SceneManager.LoadSceneAsync("BattleScene");
        while (!loading.isDone) yield return null;
        yield return null;

        var battle = Object.FindFirstObjectByType<BattleManager>();
        Assert.That(battle, Is.Not.Null);
        var buttonObject = GameObject.Find("TurnEndButton");
        Assert.That(buttonObject, Is.Not.Null);
        var button = buttonObject.GetComponent<Button>();
        Assert.That(button, Is.Not.Null);

        yield return new WaitUntil(() => battle.BlocksCardInteraction,
            System.TimeSpan.FromSeconds(10), () => Assert.Fail("The opening announcement did not start."));
        GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>().Stop();
        button.onClick.Invoke();
        Assert.That(IsSharedSoundPlaying(), Is.False, "A blocked click should be silent.");

        yield return new WaitUntil(() => battle.CanInspectCards,
            System.TimeSpan.FromSeconds(10), () => Assert.Fail("The player's turn did not become interactive."));
        GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>().Stop();
        button.onClick.Invoke();
        Assert.That(IsSharedSoundPlaying(), Is.True, "An accepted click should play the turn end sound.");

        GameObject.Find(nameof(GameSfx)).GetComponent<AudioSource>().Stop();
        button.onClick.Invoke();
        Assert.That(IsSharedSoundPlaying(), Is.False, "A repeated click should be silent.");
    }

    private static bool IsSharedSoundPlaying()
    {
        var sharedPlayer = GameObject.Find(nameof(GameSfx));
        return sharedPlayer != null && sharedPlayer.GetComponent<AudioSource>().isPlaying;
    }
}
