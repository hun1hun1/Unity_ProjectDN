using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class RunIntroEventUI : MonoBehaviour
{
    private const string Story =
        "눈을 뜨니 호숫가의 젖은 흙길 위였다. 하늘에는 달이 없는데, 발치의 물웅덩이에는 푸른 초승달이 비쳤다.\n" +
        "불빛이 보이는 마을 쪽으로 걸었다. 안개를 벗어나고 보니 아까 지나친 돌담이 또 눈앞에 있었다.\n" +
        "돌담 아래에는 누군가 남기고 간 물건들이 흩어져 있었다.";

    private static readonly Color TextColor = new(.96f, .91f, .83f);
    private static readonly Color GoldColor = new(.99f, .82f, .51f);
    private static readonly Color CostColor = new(1f, .65f, .56f);
    private const string SaveFailure = "진행 저장에 실패했습니다. 다시 시도해 주세요.";

    private RunSession session;
    private RunIntroEventData state;
    private RectTransform frame;
    private RectTransform page;
    private CanvasGroup controls;
    private TMP_Text error;
    private Button firstButton;
    private Button continueButton;
    private Coroutine goldDelay;
    private RunIntroEventDefinition Definition => session.Progress.Definition.introEvent;

    internal static RunIntroEventUI Create(RectTransform canvas, RunSession session)
    {
        RectTransform overlay = Region(canvas, "RunIntroEvent", 0, 0, 1, 1);
        var background = overlay.gameObject.AddComponent<Image>();
        background.color = new Color(.015f, .025f, .045f, .86f);
        var view = overlay.gameObject.AddComponent<RunIntroEventUI>();
        view.session = session;
        view.frame = Region(overlay, "EventFrame", .24f, .033f, .76f, .967f);
        Image panel = Artwork(view.frame, view.Definition.PanelFrame);
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 1.4f;
        view.error = view.Text(view.frame, "Error", "", 21, .05f, .018f, .95f, .058f);
        view.error.color = CostColor;
        return view;
    }

    internal void Show(RunIntroEventData current)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (!ReferenceEquals(current, state))
            BuildPage(current);

        bool canInteract = !session.IsTransitioning;
        if (canInteract && (!controls.interactable || EventSystem.current?.currentSelectedGameObject == null) &&
            firstButton != null && firstButton.gameObject.activeInHierarchy)
            EventSystem.current?.SetSelectedGameObject(firstButton.gameObject);
        controls.interactable = canInteract;
    }

    private void OnDisable()
    {
        if (goldDelay != null) StopCoroutine(goldDelay);
        goldDelay = null;
        state = null;
        ClearKeyboardSelection();
    }

    private void ClearKeyboardSelection()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;
        GameObject selection = eventSystem.currentSelectedGameObject;
        if (selection != null && selection.transform.IsChildOf(transform))
            eventSystem.SetSelectedGameObject(null);
    }

    private void BuildPage(RunIntroEventData current)
    {
        if (page != null)
        {
            ClearKeyboardSelection();
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
        }
        if (goldDelay != null) StopCoroutine(goldDelay);
        goldDelay = null;
        state = current;
        error.text = "";
        firstButton = continueButton = null;
        page = Region(frame, current.stage.ToString(), .05f, .062f, .95f, .972f);
        controls = page.gameObject.AddComponent<CanvasGroup>();
        controls.interactable = false;
        switch (current.stage)
        {
            case RunIntroStage.Choices: ShowChoices(current); break;
            case RunIntroStage.SupplyCards: ShowSupplyCards(current); break;
            case RunIntroStage.GoldResult: ShowGold(current); break;
            case RunIntroStage.RiskResult: ShowRiskResult(current); break;
        }
    }

    private void ShowChoices(RunIntroEventData current)
    {
        Artwork(Region(page, "Illustration", 0, .53f, 1, 1), Definition.Illustration).preserveAspect = true;
        TMP_Text story = Text(page, "Story", Story, 28, .026f, .338f, .974f, .527f);
        story.alignment = TextAlignmentOptions.MidlineLeft;

        string benefit = current.riskReward switch
        {
            RunIntroReward.DreamCard => "무작위 고급 꿈 카드 1장 획득",
            RunIntroReward.NightmareCard => "무작위 고급 악몽 카드 1장 획득",
            _ => "무작위 고급 매개체 1개 획득"
        };

        var buttons = new[]
        {
            Choice("TakeGold", 0, "바닥에 흩어진 금화를 줍는다.", "골드 50 획득"),
            Choice("TakeSupplies", 1, "버려진 보급품을 챙긴다.", "일반 꿈 또는 악몽 카드 보상"),
            Choice("TakeThornWeapon", 2, "가시에 걸린 무기를 꺼낸다.",
                benefit + " · " + RiskCostLabel(current, result: false))
        };

        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].onClick.AddListener(() => RunAction(current, () => session.SelectIntroChoice(current, index)));
            buttons[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? buttons[i - 1] : null,
                selectOnDown = i < buttons.Length - 1 ? buttons[i + 1] : null
            };
        }
        firstButton = buttons[0];
    }

    private Button Choice(string name, int row, string action, string result)
    {
        float top = .332f - row * .109f;
        var target = Region(page, name, .025f, top - .098f, .975f, top);
        Button button = MakeButton(target, Definition.ChoiceButton);
        Text(target, "Action", action, 30, .06f, .45f, .94f, .96f);
        Text(target, "Result", result, 25, .06f, .04f, .94f, .49f).color = GoldColor;
        return button;
    }

    private void ShowSupplyCards(RunIntroEventData current)
    {
        bool dream = current.supplyCards.Length == 3;
        Text(page, "Title", dream ? "일반 꿈 카드 보상" : "일반 악몽 카드 보상", 44, .04f, .81f, .96f, .94f);
        Text(page, "Instruction", "가져갈 카드 한 장을 선택하세요.", 28, .04f, .71f, .96f, .82f);
        var catalog = RunAssetCatalog.Load();
        var buttons = new Button[current.supplyCards.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            float center = .5f + (i - (buttons.Length - 1) / 2f) * .317f;
            RectTransform slot = Region(page, "CardSlot", center - .147f, .17f, center + .147f, .67f);
            DeckCardUI card = MakeCard(slot, catalog.Resolve<CardData>(current.supplyCards[i]));
            card.name = "SupplyCard" + (i + 1);
            card.MakeSelectable(() => RunAction(current, () => session.SelectIntroCard(current, index)), null);
            buttons[i] = card.GetComponent<Button>();
            UIButtonSound.AddFallbackHover(buttons[i]);
        }

        for (int i = 0; i < buttons.Length; i++)
            buttons[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? buttons[i - 1] : null,
                selectOnRight = i < buttons.Length - 1 ? buttons[i + 1] : null
            };
        firstButton = buttons[0];
    }

    private void ShowGold(RunIntroEventData current)
    {
        Artwork(Region(page, "Illustration", 0, .34f, 1, .96f), Definition.Illustration).preserveAspect = true;
        Text(page, "GoldReceived", "골드 +50", 52, .05f, .19f, .95f, .34f).color = GoldColor;
        AddContinueButton(current).gameObject.SetActive(false);
        goldDelay = StartCoroutine(AdvanceAfterGold(current));
    }

    private IEnumerator AdvanceAfterGold(RunIntroEventData current)
    {
        yield return new WaitForSecondsRealtime(.7f);
        while (session.IsTransitioning) yield return null;
        goldDelay = null;
        if (!session.FinishIntroResult(current))
        {
            error.text = SaveFailure;
            continueButton.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(continueButton.gameObject);
        }
    }

    private void ShowRiskResult(RunIntroEventData current)
    {
        var catalog = RunAssetCatalog.Load();
        Text(page, "Title", "가시덤불에서 꺼낸 것", 44, .04f, .83f, .96f, .94f);
        string acquired;
        if (current.riskReward == RunIntroReward.Conduit)
        {
            ConduitData conduit = catalog.Resolve<ConduitData>(current.riskAsset);
            acquired = conduit.RelicName;
            Artwork(Region(page, "ConduitArtwork", .24f, .40f, .76f, .80f), conduit.Artwork ?? conduit.HudArtwork)
                .preserveAspect = true;
            Text(page, "ConduitDescription", conduit.Description, 27, .07f, .23f, .93f, .34f);
        }
        else
        {
            CardData card = catalog.Resolve<CardData>(current.riskAsset);
            acquired = card.cardName;
            MakeCard(Region(page, "RewardCard", .29f, .235f, .71f, .815f), card);
        }
        Text(page, "RewardName", acquired + " 획득", 31, .06f, .165f, .94f, .233f).color = GoldColor;
        Text(page, "Cost", RiskCostLabel(current, result: true), 26, .06f, .111f, .94f, .17f).color = CostColor;
        AddContinueButton(current);
    }

    private Button AddContinueButton(RunIntroEventData current)
    {
        var target = Region(page, "Continue", .33f, .012f, .67f, .105f);
        continueButton = MakeButton(target, Definition.ContinueButton);
        continueButton.onClick.AddListener(() => RunAction(current, () => session.FinishIntroResult(current)));
        Text(target, "Label", "계속", 32, .04f, .04f, .96f, .96f);
        firstButton = continueButton;
        return continueButton;
    }

    private static string RiskCostLabel(RunIntroEventData data, bool result) => data.riskCost switch
    {
        RunIntroCost.MaxHealth => $"최대 체력 −{(result ? data.paidCost : RunIntroEventData.MaxHealthCost)}",
        RunIntroCost.AllGold => result ? $"골드 {data.paidCost} 상실" : $"보유 골드 {RunGoldInventory.Gold} 전부 상실",
        _ => $"피해 {(result ? data.paidCost : RunIntroEventData.DamageCost)}"
    };

    private void RunAction(RunIntroEventData expected, Func<bool> action)
    {
        if (!isActiveAndEnabled || !ReferenceEquals(session.IntroEvent, expected) || session.IsTransitioning ||
            DeckOverviewUI.BlocksBattleInput ||
            SettingsUI.BlocksBattleInput || CardInspectionUI.BlocksGameplayInput) return;
        if (!action()) error.text = SaveFailure;
    }

    private DeckCardUI MakeCard(RectTransform slot, CardData data)
    {
        var card = Instantiate(Definition.CardView, slot, false);
        var rect = (RectTransform)card.transform;
        float aspect = rect.sizeDelta.x / rect.sizeDelta.y;
        rect.anchoredPosition = Vector2.zero;
        var fit = card.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = aspect;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        if (card.TryGetComponent(out DeckCardHoverUI hover)) hover.enabled = false;
        card.DisableInspection();
        card.SetCard(data, applyStatusModifiers: false);
        card.HideEmptyArtwork();
        card.ResizeForList(1.35f);
        return card;
    }

    private static Button MakeButton(RectTransform rect, Sprite sprite)
    {
        Image background = Artwork(rect, sprite);
        background.raycastTarget = true;
        if (sprite.border.sqrMagnitude > 0)
        {
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 2.2f;
        }
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.normalColor = new Color(.88f, .90f, .95f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(.95f, .97f, 1f);
        colors.pressedColor = new Color(.67f, .75f, .89f);
        button.colors = colors;
        UIButtonSound.AddFallbackHover(button);
        return button;
    }

    private TMP_Text Text(RectTransform parent, string name, string value, float size, float left, float bottom,
        float right, float top)
    {
        var text = Region(parent, name, left, bottom, right, top).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = Definition.Font;
        text.fontSize = size;
        text.fontSizeMax = size;
        text.fontSizeMin = size * .71f;
        text.enableAutoSizing = true;
        text.color = TextColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    private static Image Artwork(RectTransform rect, Sprite sprite)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Region(RectTransform parent, string name, float left, float bottom, float right, float top)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
