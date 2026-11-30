using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class MapChoiceLayoutTests
{
    private RunDefinition previewRun;
    private FloorMapDefinition previewFloor;
    private RunAssetCatalog previewCatalog;
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if (RunSession.Instance != null) Object.Destroy(RunSession.Instance.gameObject);
        if (previewRun != null) Object.Destroy(previewRun);
        if (previewFloor != null) Object.Destroy(previewFloor);
        RunAssetCatalog.SetRuntimeCatalog(null);
        if(previewCatalog!=null)Object.Destroy(previewCatalog);
        if (Application.isPlaying) { yield return null; yield return new ExitPlayMode(); }
        RunDeckInventory.ResetForNewGame(); RunRelicInventory.ResetForNewGame();
    }

    private static Transform ActiveNode(Transform nodes, string name) =>
        nodes.Cast<Transform>().Single(node => node.name == name && node.gameObject.activeSelf);

    private static string MarkerPath(Transform node) =>
        AssetDatabase.GetAssetPath(node.Find("Marker").GetComponent<Image>().sprite);

    [UnityTest] public IEnumerator ChoicesUseCenteredHorizontalCardsWithArtworkTitleAndDescription()
    {
        yield return new EnterPlayMode();
        AsyncOperation load = SceneManager.LoadSceneAsync("MapScene");
        float deadline = Time.realtimeSinceStartup + 15;
        while (!load.isDone)
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline));
            yield return null;
        }
        yield return null;
        Transform row = GameObject.Find("Canvas/Content/Choices").transform;
        var horizontal = row.GetComponent<HorizontalLayoutGroup>();
        Assert.That(horizontal, Is.Not.Null, "Node choices must be laid out horizontally.");
        Assert.That(horizontal.childAlignment, Is.EqualTo(TextAnchor.MiddleCenter));
        Assert.That(row.GetComponent<VerticalLayoutGroup>(), Is.Null);
        Transform card = row.Find("Choice1");
        RectTransform rect = (RectTransform)card;
        Assert.That(rect.rect.width, Is.GreaterThanOrEqualTo(300));
        Assert.That(rect.rect.height, Is.GreaterThanOrEqualTo(380));
        Assert.That(card.Find("ArtworkFrame/Artwork").GetComponent<Image>(), Is.Not.Null);
        Assert.That(card.Find("Title").GetComponent<TMP_Text>().text, Is.EqualTo("일반 전투"));
        Assert.That(card.Find("Description").GetComponent<TMP_Text>().text, Is.Not.Empty);
        Assert.That(card.Find("ArtworkFrame/Artwork").GetComponent<Image>().raycastTarget, Is.False);
        Assert.That(card.GetComponent<Button>().interactable, Is.True);
        Image background = GameObject.Find("Canvas/Background").GetComponent<Image>();
        Assert.That(background.sprite, Is.Not.Null);
        Assert.That(GameObject.Find("Canvas/Content").GetComponent<Image>().color.a, Is.LessThan(1f));
        Image frame = card.Find("DecorativeFrame").GetComponent<Image>();
        Assert.That(frame.sprite, Is.Not.Null);
        Assert.That(frame.raycastTarget, Is.False);
        Assert.That(card.GetComponent<Button>().targetGraphic, Is.SameAs(frame));
        Assert.That(card.Find("Nameplate").GetComponent<Image>().sprite, Is.Not.Null);
        Assert.That(card.Find("CombatIcon").GetComponent<Image>().sprite, Is.Not.Null);
        Assert.That(GameObject.Find("Canvas/Content/ResourceBadges/Health/Icon").GetComponent<Image>().sprite, Is.Not.Null);
        Assert.That(GameObject.Find("Canvas/Content/ResourceBadges/Gold/Icon").GetComponent<Image>().sprite, Is.Not.Null);
        Transform nodes = GameObject.Find("Canvas/Content/ProgressScrollView/Viewport/Nodes").transform;
        Assert.That(MarkerPath(ActiveNode(nodes, "Node1")), Does.EndWith("/node-current.png"));
        Assert.That(MarkerPath(ActiveNode(nodes, "Node2")), Does.EndWith("/node-pending.png"));
        Assert.That(ActiveNode(nodes, "Node1").Find("Connector").gameObject.activeSelf, Is.False);
        Assert.That(ActiveNode(nodes, "Node2").Find("Connector").gameObject.activeSelf, Is.True);
        Assert.That(GameObject.Find("Canvas/Content/Resources").GetComponent<TMP_Text>().text, Is.EqualTo("HP 80 / 80"));
        Assert.That(GameObject.Find("Canvas/Content/ResourceBadges/Gold/Value").GetComponent<TMP_Text>().text, Is.EqualTo("골드 100"));
        MapSceneTests.CaptureMap("map-ui-first-node.png");

        Vector3 center = rect.TransformPoint(rect.rect.center);
        RectTransform canvas = (RectTransform)row.GetComponentInParent<Canvas>().transform;
        Vector3 screenCenter = canvas.TransformPoint(canvas.rect.center);
        Assert.That(center.x, Is.EqualTo(screenCenter.x).Within(1));
        Assert.That(center.y, Is.EqualTo(screenCenter.y).Within(1));

        // Authoring data must drive separate labels and replace, rather than retain, old art.
        Image artwork = card.Find("ArtworkFrame/Artwork").GetComponent<Image>();
        Assert.That(AssetDatabase.GetAssetPath(artwork.sprite), Does.EndWith("/normal-battle-v1-296x196.png"));
        var config = new SerializedObject(Object.FindFirstObjectByType<MapController>());
        var presentation = config.FindProperty("choicePresentations").GetArrayElementAtIndex(0);
        presentation.FindPropertyRelative("title").stringValue = "검증용 노드";
        presentation.FindPropertyRelative("description").stringValue = "사용자 지정 설명";
        presentation.FindPropertyRelative("artwork").objectReferenceValue = null;
        config.ApplyModifiedPropertiesWithoutUndo();
        RunSession.Instance.StartNewRun(RunSession.Instance.Progress.Definition, 12);
        Assert.That(card.Find("Title").GetComponent<TMP_Text>().text, Is.EqualTo("검증용 노드"));
        Assert.That(card.Find("Description").GetComponent<TMP_Text>().text, Is.EqualTo("사용자 지정 설명"));
        Assert.That(artwork.sprite, Is.Null); Assert.That(artwork.enabled, Is.False);
        Assert.That(card.Find("ArtworkFrame/ArtworkPlaceholder").gameObject.activeSelf, Is.True);
    }

    [UnityTest] public IEnumerator OneTwoAndThreeChoicesStayCenteredAndDoNotOverlap()
    {
        yield return new EnterPlayMode();
        AsyncOperation load = SceneManager.LoadSceneAsync("MapScene");
        float deadline = Time.realtimeSinceStartup + 15;
        while (!load.isDone)
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline));
            yield return null;
        }
        yield return null;
        RunSession session = RunSession.Instance;
        previewRun = Object.Instantiate(session.Progress.Definition);
        previewCatalog=RunSaveTestCatalog.Register(previewRun);
        previewFloor = Object.Instantiate(previewRun.floors[0]);
        previewRun.floors = new[] { previewFloor };
        previewRun.enabledContent = (MapContentType[])System.Enum.GetValues(typeof(MapContentType));
        previewFloor.mode = FloorMapMode.PlannedFloor; previewFloor.nodeCount = 6;
        previewFloor.unknown = new UnknownNodeSettings();
        previewFloor.eliteBattles = previewFloor.bossBattles = previewFloor.normalBattles;
        previewFloor.nonBattleContents = new[] { new WeightedMapContent { type = MapContentType.Shop, weight = 1 } };
        for (int count = 1; count <= 3; count++)
        {
            previewFloor.nonBattleChance = count >= 2 ? 1 : 0;
            previewFloor.eliteChance = count == 3 ? 1 : 0;
            session.StartNewRun(previewRun, 9, new[] { MapContentType.Relic, MapContentType.Shop });
            RunProgress progress = session.Progress;
            progress.TrySelectOption(0);
            session.RecordBattleResult(progress, 0, 0, BattleResult.Victory, 80, 80);
            session.CompleteBattle(progress, 0, 0, 80, 80);
            float until = Time.realtimeSinceStartup + 20;
            while (session.IsTransitioning && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(session.IsTransitioning, Is.False);
            yield return null; yield return null;
            Transform row = GameObject.Find("Canvas/Content/Choices").transform;
            Canvas.ForceUpdateCanvases();
            var rowCorners = new Vector3[4]; ((RectTransform)row).GetWorldCorners(rowCorners);
            float firstCenter = 0, lastCenter = 0, previousRight = float.NegativeInfinity;
            int active = 0;
            for (int i = 0; i < 3; i++)
            {
                Transform card = row.Find("Choice" + (i + 1));
                if (!card.gameObject.activeSelf) continue;
                active++;
                var corners = new Vector3[4]; ((RectTransform)card).GetWorldCorners(corners);
                Assert.That(corners[0].x, Is.GreaterThan(previousRight)); previousRight = corners[2].x;
                Assert.That(corners[0].x, Is.GreaterThanOrEqualTo(rowCorners[0].x - 1));
                Assert.That(corners[2].x, Is.LessThanOrEqualTo(rowCorners[2].x + 1));
                float center = (corners[0].x + corners[2].x) / 2;
                if (i == 0) firstCenter = center;
                lastCenter = center;
                Assert.That(card.Find("Description").GetComponent<TMP_Text>().text, Is.Not.Empty);
                MapContentType type = session.Progress.CurrentNode.Choices[i].Type;
                Assert.That(card.Find("CombatIcon").GetComponent<Image>().enabled, Is.EqualTo(type == MapContentType.NormalBattle));
                if (type == MapContentType.EliteBattle)
                {
                    Sprite sprite = card.Find("ArtworkFrame/Artwork").GetComponent<Image>().sprite;
                    Assert.That(AssetDatabase.GetAssetPath(sprite), Does.EndWith("/elite-battle-v1-296x196.png"));
                }
            }
            Assert.That(active, Is.EqualTo(count));
            Assert.That((firstCenter + lastCenter) / 2, Is.EqualTo((rowCorners[0].x + rowCorners[2].x) / 2).Within(1));
            MapSceneTests.CaptureMap("map-card-" + count + ".png");
        }

        RunProgress bossPreview = session.Progress;
        while (bossPreview.NodeIndex < previewFloor.nodeCount - 1)
        {
            Assert.That(bossPreview.TrySelectOption(0), Is.True);
            if (bossPreview.Phase == RunPhase.Battle)
                Assert.That(bossPreview.RecordBattleResult(BattleResult.Victory), Is.True);
            Assert.That(bossPreview.CompleteNode(0, bossPreview.NodeIndex), Is.True);
        }
        Assert.That(bossPreview.CurrentNode.Choices.Single().Type, Is.EqualTo(MapContentType.BossBattle));
        yield return SceneManager.LoadSceneAsync("MapScene");
        yield return null;

        Image bossArtwork = GameObject.Find("Canvas/Content/Choices/Choice1/ArtworkFrame/Artwork").GetComponent<Image>();
        Assert.That(AssetDatabase.GetAssetPath(bossArtwork.sprite), Does.EndWith("/boss-battle-v1-296x196.png"));
        MapSceneTests.CaptureMap("map-card-boss.png");
    }

    [UnityTest] public IEnumerator ThirteenNodesFitInOneRowAndLongerFloorsRevealTheCurrentNode()
    {
        yield return new EnterPlayMode();
        AsyncOperation load = SceneManager.LoadSceneAsync("MapScene");
        float deadline = Time.realtimeSinceStartup + 15;
        while (!load.isDone)
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline));
            yield return null;
        }
        yield return null;
        RunSession session = RunSession.Instance;
        previewRun = Object.Instantiate(session.Progress.Definition);
        previewCatalog=RunSaveTestCatalog.Register(previewRun);
        previewFloor = Object.Instantiate(previewRun.floors[0]); previewRun.floors = new[] { previewFloor };
        foreach (int count in new[] { 13, 21 })
        {
            previewFloor.nodeCount = count; session.StartNewRun(previewRun, 19);
            yield return null;
            MapController map = Object.FindFirstObjectByType<MapController>();
            var config = new SerializedObject(map);
            Transform nodes = (Transform)config.FindProperty("nodeContainer").objectReferenceValue;
            ScrollRect scroll = nodes.GetComponentInParent<ScrollRect>();
            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            Canvas.ForceUpdateCanvases();
            var clip = new Vector3[4]; scroll.viewport.GetWorldCorners(clip);
            var status = new Vector3[4]; ((RectTransform)GameObject.Find("Status").transform).GetWorldCorners(status);
            Assert.That(clip[2].y, Is.LessThan(status[0].y));
            if (count == 13)
            {
                var corners = new Vector3[4];
                float rowBottom = ((RectTransform)ActiveNode(nodes, "Node1")).position.y;
                float previousRight = float.NegativeInfinity;
                for (int i = 1; i <= count; i++)
                {
                    var node = (RectTransform)ActiveNode(nodes, "Node" + i);
                    Assert.That(node.position.y, Is.EqualTo(rowBottom).Within(.01f), node.name);
                    node.GetWorldCorners(corners);
                    Assert.That(corners[0].x, Is.GreaterThan(previousRight), node.name);
                    Assert.That(corners[0].x, Is.GreaterThanOrEqualTo(clip[0].x - .01f), node.name);
                    Assert.That(corners[2].x, Is.LessThanOrEqualTo(clip[2].x + .01f), node.name);
                    previousRight = corners[2].x;
                    Assert.That(node.Find("Connector").gameObject.activeSelf, Is.EqualTo(i > 1), node.name);
                }
                Assert.That(scroll.vertical, Is.False);
                Assert.That(scroll.verticalScrollbar.gameObject.activeSelf, Is.False);
                MapSceneTests.CaptureMap("map-route-row-1280x720.png");
                MapSceneTests.CaptureMap("map-route-row-1920x1080.png", width: 1920, height: 1080);
            }
            else
            {
                Assert.That(scroll.vertical, Is.True);
                Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
            }

            RunProgress progress = session.Progress;
            for (int i = 0; i < count - 1; i++)
            {
                progress.TrySelectOption(0); progress.RecordBattleResult(BattleResult.Victory); progress.CompleteNode(0, i);
            }
            progress.TrySelectOption(0);
            session.RecordBattleResult(progress, 0, count - 1, BattleResult.Victory, 80, 80);
            Canvas.ForceUpdateCanvases();
            var current = (RectTransform)nodes.Find("Node" + count);
            Vector3 center = current.TransformPoint(current.rect.center);
            Assert.That(center.y, Is.InRange(clip[0].y, clip[2].y));
            Assert.That(MarkerPath(ActiveNode(nodes, "Node1")), Does.EndWith("/node-completed.png"));
            Assert.That(MarkerPath(current), Does.EndWith("/node-current.png"));
            Assert.That(ActiveNode(nodes, "Node13").Find("Connector").gameObject.activeSelf, Is.True);
            if (count > 13)
                Assert.That(ActiveNode(nodes, "Node14").Find("Connector").gameObject.activeSelf, Is.False);
        }
    }
}
