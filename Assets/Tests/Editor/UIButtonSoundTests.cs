using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class UIButtonSoundTests
{
    [TestCase("TitleScene")]
    [TestCase("MapScene")]
    [TestCase("BattleScene")]
    public void EachSceneRoutesOnlyItsDesignatedButtons(string sceneName)
    {
        var library = Resources.Load<SfxLibrary>(nameof(SfxLibrary));
        Assert.That(library, Is.Not.Null);
        Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/{sceneName}.unity", OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            var settings = roots.SelectMany(root => root.GetComponentsInChildren<SettingsUI>(true)).Single();
            var panel = (GameObject)new SerializedObject(settings).FindProperty("panel").objectReferenceValue;
            var settingsButtons = panel.GetComponentsInChildren<Button>(true);
            Assert.That(settingsButtons.Length, Is.GreaterThan(0));
            foreach (Button button in settingsButtons)
                AssertClips(button, library, SfxId.SettingsButtonHover, SfxId.SettingsButtonClick, "button-hover", "button-click");

            Button[] sceneButtons;
            if (sceneName == "TitleScene")
            {
                var title = roots.SelectMany(root => root.GetComponentsInChildren<TitleMenuUI>(true)).Single();
                var menu = new SerializedObject(title);
                sceneButtons = new[] { "startButton", "continueButton", "tutorialButton", "optionsButton",
                    "quitButton", "cancelQuitButton", "confirmQuitButton" }
                    .Select(field => (Button)menu.FindProperty(field).objectReferenceValue).ToArray();
                foreach (Button button in sceneButtons)
                    AssertClips(button, library, SfxId.TitleButtonHover, SfxId.TitleButtonClick, "title-button-hover", "title-button-click");
            }
            else
            {
                var overview = roots.SelectMany(root => root.GetComponentsInChildren<DeckOverviewUI>(true)).Single();
                var deck = (Button)new SerializedObject(overview).FindProperty("toggleButton").objectReferenceValue;
                var options = (Button)new SerializedObject(settings).FindProperty("settingButton").objectReferenceValue;
                AssertClips(deck, library, SfxId.DeckButtonHover, SfxId.DeckButtonClick, "deck-button-hover", "deck-button-click");
                AssertClips(options, library, SfxId.OptionsButtonHover, SfxId.OptionsButtonClick, "options-button-hover", "options-button-click");
                sceneButtons = new[] { deck, options };
            }

            var otherButtons = roots.SelectMany(root => root.GetComponentsInChildren<Button>(true))
                .Except(settingsButtons).Except(sceneButtons);
            foreach (Button button in otherButtons)
                Assert.That(button.GetComponent("UIButtonSound"), Is.Null, button.name);

            Assert.That(roots.SelectMany(root => root.GetComponentsInChildren<AudioListener>())
                .Count(listener => listener.isActiveAndEnabled), Is.EqualTo(1));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [UnityTest]
    public IEnumerator HoverAndClosingClickPlayThroughTheEffectsSource()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("TitleScene");
        var title = Object.FindFirstObjectByType<TitleMenuUI>();
        var settings = Object.FindFirstObjectByType<SettingsUI>();
        var close = (Button)new SerializedObject(settings).FindProperty("closeButton").objectReferenceValue;
        var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        title.OpenOptions();
        Assert.That(settings.IsOpen, Is.True);

        close.interactable = false;
        ExecuteEvents.Execute(close.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        Assert.That(Object.FindFirstObjectByType<SettingsAudioSource>(), Is.Null);
        close.interactable = true;
        close.enabled = false;
        ExecuteEvents.Execute(close.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        Assert.That(Object.FindFirstObjectByType<SettingsAudioSource>(), Is.Null);
        close.enabled = true;
        ExecuteEvents.Execute(close.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        var routing = Object.FindFirstObjectByType<SettingsAudioSource>();
        Assert.That(routing, Is.Not.Null, "Hovering an enabled option button should start the sound.");
        var source = routing.GetComponent<AudioSource>();
        Assert.That(source.isPlaying, Is.True);

        yield return new WaitForSecondsRealtime(.2f);
        Assert.That(source.isPlaying, Is.False);
        ExecuteEvents.Execute(close.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        Assert.That(settings.IsOpen, Is.False);
        Assert.That(source.isPlaying, Is.True, "Closing the window must not stop or skip its click.");
        Assert.That(source.gameObject.name, Is.EqualTo("GameSfx"));

        var service = new GameSettingsService(new FakeGameSettingsPlatform());
        routing.BindSettings(service);
        service.SetVolumes(.8f, .6f, .25f);
        Assert.That(source.volume, Is.EqualTo(.25f).Within(.0001f));
        service.SetVolumes(.8f, .6f, 0f);
        Assert.That(source.volume, Is.Zero);

        var previousStore = RunSaves.Store;
        string savePath = System.IO.Path.GetFullPath(".utmp/game-sfx/scene-test-" + System.Guid.NewGuid().ToString("N") + ".json");
        RunSaves.UseStore(new RunSaveStore(savePath));
        try
        {
            yield return SceneManager.LoadSceneAsync("MapScene");
            Assert.That(source != null, Is.True, "The effects source should survive a scene load.");
            var mapSettings = Object.FindFirstObjectByType<SettingsUI>();
            mapSettings.Toggle();
            Assert.That(mapSettings.IsOpen, Is.True);
            var mapClose = (Button)new SerializedObject(mapSettings).FindProperty("closeButton").objectReferenceValue;
            var mapPointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            service.SetVolumes(.8f, .6f, .25f);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(source.isPlaying, Is.False, "The title click should have finished before hovering in the map.");
            ExecuteEvents.Execute(mapClose.gameObject, mapPointer, ExecuteEvents.pointerEnterHandler);
            Assert.That(source.isPlaying, Is.True, "The map hover should start playback on the preserved source.");
            Assert.That(Object.FindObjectsByType<SettingsAudioSource>(FindObjectsSortMode.None), Is.EqualTo(new[] { routing }));
        }
        finally { RunSaves.UseStore(previousStore); }
        yield return new ExitPlayMode();
    }

    private static void AssertClips(Button button, SfxLibrary library, SfxId hoverId, SfxId clickId, string hoverName, string clickName)
    {
        Assert.That(button, Is.Not.Null);
        var sound = button.GetComponent("UIButtonSound");
        Assert.That(sound, Is.Not.Null, $"{button.name} needs button sounds.");
        var clips = new SerializedObject(sound);
        Assert.That(clips.FindProperty("hoverSfx").intValue, Is.EqualTo((int)hoverId), button.name);
        Assert.That(clips.FindProperty("clickSfx").intValue, Is.EqualTo((int)clickId), button.name);
        Assert.That(library.GetClip(hoverId)?.name, Is.EqualTo(hoverName));
        Assert.That(library.GetClip(clickId)?.name, Is.EqualTo(clickName));
    }
}
