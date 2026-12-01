using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class RunIntroEventTests
{
    [Test]
    public void FirstFloorIntroReferencesItsSpritesAndSharedCardPresentation()
    {
        var run = AssetDatabase.LoadAssetAtPath<RunDefinition>("Assets/MapData/FirstFloorRun.asset");
        Assert.That(run.introEvent, Is.Not.Null);
        var definition = new SerializedObject(run.introEvent);
        foreach (string field in new[] { "font", "illustration", "choiceButton", "panelFrame", "continueButton", "cardView" })
            Assert.That(definition.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
        var button = (Sprite)definition.FindProperty("choiceButton").objectReferenceValue;
        Assert.That(button.rect.width / button.rect.height, Is.GreaterThan(5));
        Assert.That(button.border.x, Is.GreaterThan(0));
    }

    [UnityTest]
    public IEnumerator SupplyAndRiskUseSavedOffersAndFailedWritesDoNotGrantRewards()
    {
        yield return new EnterPlayMode();
        yield return VerifySupplyAndRisk();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifySupplyAndRisk()
    {
        string path = Path.GetFullPath(".utmp/run-intro/" + Guid.NewGuid().ToString("N") + ".json");
        RunSaves.UseStore(new RunSaveStore(path));
        var session = RunSession.GetOrCreate();
        var run = AssetDatabase.LoadAssetAtPath<RunDefinition>("Assets/MapData/FirstFloorRun.asset");
        var dreamDb = AssetDatabase.LoadAssetAtPath<CardDatabase>("Assets/CardDatabase/Soldier/Dream/SoldierDreamStartingDeck.asset");
        var nightmareDb = AssetDatabase.LoadAssetAtPath<CardDatabase>("Assets/CardDatabase/Soldier/Nightmare/SoldierNightmareStartingDeck.asset");
        var types = (MapContentType[])Enum.GetValues(typeof(MapContentType));

        session.StartNewRun(run, SeedFor(1, 0, 0), types, showIntro: true);
        yield return Until(() => SceneManager.GetActiveScene().name == "MapScene" && !session.IsTransitioning);
        var map = Object.FindFirstObjectByType<MapController>();
        var offered = SavedIntro();
        Assert.That(offered.supplyCards.Length, Is.EqualTo(2));
        IntroButton("TakeSupplies").onClick.Invoke();
        Assert.That(SavedIntro().supplyCards, Is.EqualTo(offered.supplyCards));
        var catalog = RunAssetCatalog.Load();
        var nightmare = catalog.Resolve<CardData>(offered.supplyCards[0]);
        Assert.That(nightmare.deckType, Is.EqualTo(CardDeckType.TypeNightmare));
        int count = RunDeckInventory.GetCardSelections(dreamDb, nightmareDb, CardDeckType.TypeNightmare).Count;
        var supply = IntroButton("SupplyCard1");
        Directory.CreateDirectory(path + ".tmp");
        try
        {
            supply.onClick.Invoke();
            Assert.That(map.CanChoose(0), Is.False);
            Assert.That(SavedIntro().supplyCards, Is.EqualTo(offered.supplyCards));
            Assert.That(RunDeckInventory.GetCardSelections(dreamDb, nightmareDb, CardDeckType.TypeNightmare).Count, Is.EqualTo(count));
        }
        finally { Directory.Delete(path + ".tmp"); }
        supply.onClick.Invoke();
        supply.onClick.Invoke();
        Assert.That(map.CanChoose(0), Is.True);
        var cards = RunDeckInventory.GetCardSelections(dreamDb, nightmareDb, CardDeckType.TypeNightmare);
        Assert.That(cards.Count, Is.EqualTo(count + 1));
        Assert.That(cards.Last().Card, Is.SameAs(nightmare));

        session.StartNewRun(run, SeedFor(0, 0, 0), types, showIntro: true);
        IntroButton("TakeSupplies").onClick.Invoke();
        Assert.That(GameObject.Find("RunIntroEvent").GetComponentsInChildren<DeckCardUI>().Length, Is.EqualTo(3));
        Assert.That(SavedIntro().supplyCards.Select(id => catalog.Resolve<CardData>(id)).Distinct().Count(), Is.EqualTo(3));

        for (int branch = 0; branch < 3; branch++)
        {
            session.StartNewRun(run, SeedFor(0, branch, branch), types, showIntro: true);
            var offer = SavedIntro();
            var risk = IntroButton("TakeThornWeapon");
            ScriptableObject reward = branch == 2 ? catalog.Resolve<ConduitData>(offer.riskAsset) : catalog.Resolve<CardData>(offer.riskAsset);
            string rewardName = reward is CardData card ? card.cardName : ((ConduitData)reward).RelicName;
            Assert.That(risk.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text.Contains(rewardName)), Is.False);
            if (branch == 1)
            {
                Directory.CreateDirectory(path + ".tmp");
                try
                {
                    risk.onClick.Invoke();
                    Assert.That(RunGoldInventory.Gold, Is.EqualTo(100));
                    Assert.That(SavedIntro().stage, Is.EqualTo(1));
                }
                finally { Directory.Delete(path + ".tmp"); }
            }
            risk.onClick.Invoke();
            risk.onClick.Invoke();
            var result = SavedIntro();
            Assert.That(result.stage, Is.EqualTo(4));
            Assert.That(result.riskAsset, Is.EqualTo(offer.riskAsset));
            Assert.That(RunGoldInventory.Gold, Is.EqualTo(branch == 1 ? 0 : 100));
            Assert.That(session.Progress.MaxHP, Is.EqualTo(branch == 0 ? 75 : 80));
            Assert.That(session.Progress.CurrentHP, Is.EqualTo(branch == 0 ? 75 : branch == 2 ? 60 : 80));
            Assert.That(GameObject.Find("RunIntroEvent").GetComponentsInChildren<TMPro.TMP_Text>()
                .Any(t => t.text == rewardName + " 획득"), Is.True);
            Assert.That(map.CanChoose(0), Is.False);

            if (branch == 2)
            {
                Assert.That(session.ReturnToTitle(), Is.True);
                yield return Until(() => SceneManager.GetActiveScene().name == "TitleScene" && !session.IsTransitioning);
                Assert.That(session.ResumeSavedRun(), Is.True);
                yield return Until(() => SceneManager.GetActiveScene().name == "MapScene" && !session.IsTransitioning);
                map = Object.FindFirstObjectByType<MapController>();
                Assert.That(RunRelicInventory.Count, Is.EqualTo(1));
                Assert.That(session.Progress.CurrentHP, Is.EqualTo(60));
                Assert.That(SavedIntro().riskAsset, Is.EqualTo(offer.riskAsset));
            }
            IntroButton("Continue").onClick.Invoke();
            Assert.That(map.CanChoose(0), Is.True);
        }
    }

    internal static IEnumerator CompleteUsingGold()
    {
        yield return Until(() => GameObject.Find("RunIntroEvent") != null && !RunSession.Instance.IsTransitioning,
            "The introduction did not open after character selection.");
        IntroButton("TakeGold").onClick.Invoke();
        yield return Until(() => GameObject.Find("RunIntroEvent") == null,
            "The introduction did not close after the gold reward.");
    }

    private static Button IntroButton(string name) =>
        GameObject.Find("RunIntroEvent").GetComponentsInChildren<Button>().Single(b => b.name == name);

    [Serializable]
    private class IntroSnapshot
    {
        public int stage;
        public string[] supplyCards;
        public string riskAsset;
    }

    private static IntroSnapshot SavedIntro()
    {
        Assert.That(RunSaves.TryLoad(out RunSaveData save, out string error), Is.True, error);
        Assert.That(save.intro, Is.Not.Null);
        return JsonUtility.FromJson<IntroSnapshot>(JsonUtility.ToJson(save.intro));
    }

    private static int SeedFor(int supply, int reward, int cost)
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            var random = new System.Random(seed ^ 0x04A3CE79);
            if (random.Next(2) == supply && random.Next(3) == reward && random.Next(3) == cost)
                return seed;
        }
        throw new InvalidOperationException("No fixture seed for the requested outcome.");
    }

    [UnityTest]
    public IEnumerator CharacterSelectionShowsIntroBeforeTheFirstNodeAndGoldFinishesOnce()
    {
        yield return new EnterPlayMode();
        yield return VerifyGoldPath();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifyGoldPath()
    {
        RunSaves.UseStore(new RunSaveStore(Path.GetFullPath(".utmp/run-intro/" + Guid.NewGuid().ToString("N") + ".json")));
        AsyncOperation load = SceneManager.LoadSceneAsync("TitleScene");
        yield return Until(() => load.isDone);
        yield return null;
        yield return null;
        var title = Object.FindFirstObjectByType<TitleMenuUI>();
        Assert.That(title, Is.Not.Null);
        title.StartGame();
        var selection = Object.FindFirstObjectByType<CharacterSelectionUI>();
        yield return TitleMenuTests.WaitForCharacterSelection(selection);
        var toggle = (Toggle)new SerializedObject(selection).FindProperty("soldierToggle").objectReferenceValue;
        toggle.isOn = true;
        title.ConfirmAdventure();
        yield return Until(() => SceneManager.GetActiveScene().name == "MapScene" && !RunSession.Instance.IsTransitioning);

        var session = RunSession.Instance;
        var map = Object.FindFirstObjectByType<MapController>();
        var intro = GameObject.Find("RunIntroEvent");
        Assert.That(intro, Is.Not.Null, "The title's new-run path must show the intro.");
        Assert.That(map.CanChoose(0), Is.False);
        Assert.That(session.SelectOption(0), Is.False);
        Assert.That(RunGoldInventory.Gold, Is.EqualTo(100));
        var gold = intro.GetComponentsInChildren<Button>().Single(b => b.name == "TakeGold");
        gold.onClick.Invoke();
        gold.onClick.Invoke();
        Assert.That(RunGoldInventory.Gold, Is.EqualTo(150));
        yield return Until(() => map.CanChoose(0));
        Assert.That(GameObject.Find("RunIntroEvent"), Is.Null);
        Assert.That(session.Progress.NodeIndex, Is.Zero);
        Assert.That(RunSaves.TryLoad(out RunSaveData saved, out string error), Is.True, error);
        Assert.That(saved.inventory.gold, Is.EqualTo(150));
    }

    private static IEnumerator Until(Func<bool> condition, string message = "The expected game state did not appear.")
    {
        float deadline = Time.realtimeSinceStartup + 12;
        while (!condition())
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), message);
            yield return null;
        }
    }
}
