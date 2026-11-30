using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class CardHoverSoundTests
{
    [Test]
    public void MapChoiceHoverResolvesItsDedicatedClip()
    {
        var library = Resources.Load<SfxLibrary>(nameof(SfxLibrary));
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/map-choice-hover.wav");
        Assert.That(library, Is.Not.Null);
        Assert.That(clip, Is.Not.Null);
        Assert.That(library.GetClip(SfxId.MapChoiceHover), Is.SameAs(clip));
        Assert.That(library.GetClip(SfxId.CardHover), Is.Not.Null.And.Not.SameAs(clip));
    }

    [UnityTearDown]
    public IEnumerator ExitBattle()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BattleHandPilesAndDeckListPlayOnHoverEntry()
    {
        yield return new EnterPlayMode();
        yield return VerifyBattleHovers();
    }

    private static IEnumerator VerifyBattleHovers()
    {
        var loading = SceneManager.LoadSceneAsync("BattleScene");
        while (!loading.isDone) yield return null;
        var battle = Object.FindFirstObjectByType<BattleManager>();
        Assert.That(battle, Is.Not.Null);
        yield return new WaitUntil(() => battle.CanInspectCards, TimeSpan.FromSeconds(10),
            () => Assert.Fail("The player's hand did not become interactive."));

        var handCard = Object.FindObjectsByType<CardUI>(FindObjectsSortMode.None).First(card => card.CanHover);
        AssertHoverSound(handCard.gameObject);

        var piles = Object.FindObjectsByType<DeckPileButton>(FindObjectsSortMode.None);
        Assert.That(piles, Has.Length.EqualTo(4));
        foreach (var pile in piles) AssertHoverSound(pile.gameObject);

        var settings = Object.FindFirstObjectByType<SettingsUI>();
        settings.Toggle();
        Assert.That(settings.IsOpen, Is.True);
        SharedSource()?.Stop();
        foreach (var target in new[] { handCard.gameObject, piles[0].gameObject })
        {
            ExecuteEvents.Execute(target, Pointer(), ExecuteEvents.pointerEnterHandler);
            Assert.That(SharedSource()?.isPlaying, Is.False, target.name);
            ExecuteEvents.Execute(target, Pointer(), ExecuteEvents.pointerExitHandler);
        }
        settings.Close();
        yield return null;

        piles.Single(pile => pile.name == "DreamDrawPileButton").GetComponent<Button>().onClick.Invoke();
        yield return null;
        AssertHoverSound(Object.FindFirstObjectByType<DeckCardHoverUI>().gameObject);
        Object.FindObjectsByType<DeckListUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(list => list.name == "DeckListPanel").Close();
        yield return null;

        var overview = Object.FindFirstObjectByType<DeckOverviewUI>();
        overview.Toggle();
        Assert.That(overview.IsOpen, Is.True);
        AssertHoverSound(Object.FindFirstObjectByType<DeckCardHoverUI>().gameObject);
    }

    internal static void AssertHoverSound(GameObject target)
    {
        SharedSource()?.Stop();
        var pointer = Pointer();
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerExitHandler);
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerEnterHandler);
        var source = SharedSource();
        Assert.That(source, Is.Not.Null, target.name);
        Assert.That(source.isPlaying, Is.True, target.name);
        source.Stop();
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerEnterHandler);
        Assert.That(source.isPlaying, Is.False, $"{target.name} replayed while already hovered.");
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerExitHandler);
    }

    private static PointerEventData Pointer() => new PointerEventData(EventSystem.current);

    private static AudioSource SharedSource() => GameObject.Find(nameof(GameSfx))?.GetComponent<AudioSource>();
}
