using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class FirstFloorEnemyPatternTests
{
    [UnityTearDown]
    public IEnumerator ExitBattle()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [TestCase("NormalEncounter", "Slime", 2)]
    [TestCase("LizardEncounter", "Lizard", 3)]
    [TestCase("FoldedPaperSoldierEncounter", "FoldedPaperSoldier", 2)]
    [TestCase("LanternMothEncounter", "LanternMoth", 2)]
    [TestCase("SewingSpiderEncounter", "SewingSpider", 2)]
    [TestCase("ScarecrowEncounter", "Scarecrow", 2)]
    [TestCase("HauntedBroomEncounter", "HauntedBroom", 2)]
    [TestCase("InkCrowEncounter", "InkCrow", 2)]
    [TestCase("SheetGhostEncounter", "SheetGhost", 3)]
    [TestCase("EliteTinWoodcutterEncounter", "TinWoodcutter", 3)]
    [TestCase("EliteBrokenBellEncounter", "BrokenBell", 4)]
    [TestCase("EliteInvertedHourglassEncounter", "InvertedHourglass", 5)]
    [TestCase("FirstFloorBossEncounter", "LockedGatekeeper", 2)]
    public void EncounterOwnsItsPatternAssetsAndEveryActionHasAnIconAndPresentation(string asset, string name, int count)
    {
        var encounter = Load<BattleEncounterDefinition>($"Assets/MapData/{asset}.asset");
        Assert.That(encounter.enemyPrefab.name, Is.EqualTo(name));
        encounter.Validate();
        Assert.That(AssetDatabase.GetAssetPath(encounter.behavior), Does.StartWith($"Assets/Enemy/{name}/"));
        Assert.That(encounter.behavior.GetActionCount(), Is.EqualTo(count));
        for (int i = 0; i < count; i++)
        {
            var action = encounter.behavior.GetAction(i);
            Assert.That(action.GetActionName(), Does.StartWith(name + "_"));
            Assert.That(AssetDatabase.GetAssetPath(action), Does.StartWith($"Assets/Enemy/{name}/"));
            Assert.That(action.GetActionIcon(), Is.Not.Null, action.name);
            Assert.That(action.presentation, Is.Not.Null, action.name);
            action.presentation.Validate();
        }
    }

    [UnityTest]
    public IEnumerator GatekeeperKeepsClosedAtSeventyAndCancelsBurnBeforeOpening()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("BattleScene");
        yield return null;
        BattleManager battle = LoadedBattle();
        Enemy boss = SpawnGatekeeper(battle, out var animator);
        Assert.That(boss.StatusEffects.HasStatus(StatusEffectType.GateClosed), Is.True);
        int threshold = boss.GetMaxHP() * 70 / 100;
        boss.TakeDamage(boss.GetMaxHP() - threshold);
        Assert.That(boss.StatusEffects.HasStatus(StatusEffectType.GateClosed), Is.True);
        Assert.That(boss.NextAction.GetActionName(), Is.EqualTo("LockedGatekeeper_Closed_Debuff"));

        boss.EnemyTurn(battle);
        Assert.That(animator.Animation.name, Is.EqualTo("KeyholeFlash"));
        boss.TakeDamage(1);
        Assert.That(boss.NextAction, Is.Null);
        Assert.That(boss.StatusEffects.HasStatus(StatusEffectType.GateClosed), Is.False);
        Assert.That(battle.BlocksCardInteraction, Is.True);

        yield return WaitForAnimation(animator, "DoorOpen");
        Assert.That(GameObject.Find("Card presentation sound"), Is.Null, "The key is still approaching the lock.");
        yield return new WaitUntil(() => GameObject.Find("Card presentation sound") != null,
            System.TimeSpan.FromSeconds(5), () => Assert.Fail("The opening cue did not play."));
        Assert.That(animator.CurrentFrame, Is.GreaterThanOrEqualTo(8));
        var openingSound = GameObject.Find("Card presentation sound")?.GetComponent<AudioSource>();
        Assert.That(openingSound?.clip?.name, Is.EqualTo("gatekeeper-open"));
        Assert.That(openingSound.isPlaying, Is.True);
        Assert.That(boss.GetBlock(), Is.Zero);
        float originalScale = Time.timeScale;
        try
        {
            Time.timeScale = 5;
            yield return WaitForIntent(boss, "LockedGatekeeper_Open_AttackDebuff");
            Assert.That(animator.Animation.name, Is.EqualTo("OpenSuctionIdle"));
            Assert.That(boss.GetBlock(), Is.EqualTo(20));
            Assert.That(battle.GetPlayer().StatusEffects.HasStatus(StatusEffectType.Burn), Is.False);
            Assert.That(boss.NextAction.GetActionName(), Is.EqualTo("LockedGatekeeper_Open_AttackDebuff"));
            boss.Heal(boss.GetMaxHP());
            Assert.That(boss.StatusEffects.HasStatus(StatusEffectType.GateClosed), Is.False);
            Assert.That(animator.Animation.name, Is.EqualTo("OpenSuctionIdle"));

            battle.GetPlayer().ResetBlock();
            int health = battle.GetPlayer().GetCurrentHP();
            boss.EnemyTurn(battle);
            yield return WaitForAnimation(animator, "OpenIdle");
            Assert.That(battle.GetPlayer().GetCurrentHP(), Is.EqualTo(health - 12));
            Assert.That(battle.GetPlayer().StatusEffects.HasStatus(StatusEffectType.AttackPowerDown), Is.True);
            boss.EnemyTurn(battle);
            yield return WaitForIntent(boss, "LockedGatekeeper_Open_Block");
            Assert.That(boss.StatusEffects.GetBuffPower(StatusEffectType.Thorns), Is.EqualTo(2));
            boss.EnemyTurn(battle);
            yield return WaitForIntent(boss, "LockedGatekeeper_Open_Debuff");
            Assert.That(boss.GetBlock(), Is.EqualTo(35));
            boss.EnemyTurn(battle);
            yield return WaitForIntent(boss, "LockedGatekeeper_Open_AttackDebuff");
            Assert.That(animator.Animation.name, Is.EqualTo("OpenSuctionIdle"));
            Assert.That(battle.GetPlayer().StatusEffects.GetRemainingTurns(StatusEffectType.WeaknessExposure), Is.EqualTo(3));

            boss.TakeDamage(1000);
            yield return WaitForAnimation(animator, "OpenDefeat");
            Assert.That(battle.Result, Is.EqualTo(BattleResult.Victory));
        }
        finally { Time.timeScale = originalScale; }
    }

    [UnityTest]
    public IEnumerator GatekeeperKilledDuringOpeningPlaysClosedDefeat()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("BattleScene");
        yield return null;
        BattleManager battle = LoadedBattle();
        Enemy boss = SpawnGatekeeper(battle, out var animator);
        boss.TakeDamage(boss.GetMaxHP() / 2);
        yield return WaitForAnimation(animator, "DoorOpen");
        boss.TakeDamage(1000);
        yield return WaitForAnimation(animator, "LockedGatekeeperDefeat");
        Assert.That(battle.Result, Is.EqualTo(BattleResult.Victory));
    }

    [UnityTest]
    public IEnumerator SpiderIntentAndDamageApplyPowerAndWardPerHit()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("BattleScene");
        yield return null;
        BattleManager battle = LoadedBattle();
        battle.ConfigureEncounter(Load<BattleEncounterDefinition>("Assets/MapData/SewingSpiderEncounter.asset"));
        Enemy enemy = battle.GetTarget();
        Player player = battle.GetPlayer();
        Assert.That(enemy, Is.Not.Null, "Configured spider");
        Assert.That(player, Is.Not.Null, "Battle player");
        var presentation = enemy.GetComponent<BattleCharacterPresentation>();
        Assert.That(presentation, Is.Not.Null, "Spider presentation");
        EnemyActionUI intent = presentation.ActionUI;
        Assert.That(intent, Is.Not.Null, "Spider intent HUD");
        var text = (TMP_Text)typeof(EnemyActionUI).GetField("actionText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(intent);
        Assert.That(text.text, Is.EqualTo("6 x 2"));
        enemy.StatusEffects.Apply(Load<StatusEffectData>("Assets/StatusData/AttackPowerUp.asset"), 0, 2);
        Assert.That(text.text, Is.EqualTo("8 x 2"));
        player.StatusEffects.Apply(Load<StatusEffectData>("Assets/StatusData/Ward.asset"), 0);
        Assert.That(text.text, Is.EqualTo("0 + 8"));

        player.ResetBlock();
        int health = player.GetCurrentHP();
        float originalScale = Time.timeScale;
        try
        {
            Time.timeScale = 5;
            enemy.EnemyTurn(battle);
            yield return WaitForIntent(enemy, "SewingSpider_AttackDebuff");
            Assert.That(player.GetCurrentHP(), Is.EqualTo(health - 8));
            Assert.That(player.StatusEffects.HasStatus(StatusEffectType.Ward), Is.False);
            var animator = enemy.GetComponent<BattleCharacterPresentation>().Visual.GetComponent<UISpriteAnimator>();
            Assert.That(animator.Animation.name, Is.EqualTo("ThreadedIdle"));
        }
        finally { Time.timeScale = originalScale; }
    }

    private static Enemy SpawnGatekeeper(BattleManager battle, out UISpriteAnimator animator)
    {
        battle.ConfigureEncounter(Load<BattleEncounterDefinition>("Assets/MapData/FirstFloorBossEncounter.asset"));
        Enemy boss = battle.GetTarget();
        Assert.That(boss, Is.Not.Null, "Configured boss");
        var presentation = boss.GetComponent<BattleCharacterPresentation>();
        Assert.That(presentation, Is.Not.Null, "Boss presentation");
        Assert.That(presentation.Visual, Is.Not.Null, "Boss visual");
        animator = presentation.Visual.GetComponent<UISpriteAnimator>();
        Assert.That(animator, Is.Not.Null, "Boss sprite animator");
        return boss;
    }

    private static BattleManager LoadedBattle()
    {
        Assert.That(Application.isPlaying, Is.True);
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattleScene"));
        var battle = Object.FindFirstObjectByType<BattleManager>();
        Assert.That(battle, Is.Not.Null, "Active BattleManager");
        return battle;
    }

    private static IEnumerator WaitFor(System.Func<bool> predicate)
    {
        float deadline = Time.realtimeSinceStartup + 10;
        while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(predicate(), Is.True, "Timed out waiting for the expected action or animation.");
    }

    private static IEnumerator WaitForAnimation(UISpriteAnimator animator, string animation) =>
        WaitFor(() => animator.Animation != null && animator.Animation.name == animation);

    private static IEnumerator WaitForIntent(Enemy enemy, string action) =>
        WaitFor(() => enemy.NextAction != null && enemy.NextAction.GetActionName() == action);

    private static T Load<T>(string path) where T : UnityEngine.Object
    {
        T result = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.That(result, Is.Not.Null, path);
        return result;
    }
}
