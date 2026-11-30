using TMPro;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;

public class CardUI : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    [SerializeField] private Image artwork;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text typeText;

    [Header("Card Front Images")]
    [SerializeField] private UnityEngine.UI.Image frontImage;
    [SerializeField] private Sprite dreamFrontImage;
    [SerializeField] private Sprite nightmareFrontImage;

    [Header("Card BackImages")]
    [SerializeField] private Image backImage;
    [SerializeField] private Sprite dreamBackImage;
    [SerializeField] private Sprite nightmareBackImage;

    [Header("Card Faces")]
    [SerializeField] private GameObject front;
    [SerializeField] private GameObject back;

    [Header("Cost Images")]
    [SerializeField] private UnityEngine.UI.Image costImage;
    [SerializeField] private Sprite dreamCostImage;
    [SerializeField] private Sprite nightmareCostImage;

    [Header("Card Rarity Images")]
    [SerializeField] private Image rarityImage;
    [SerializeField] private Sprite commonImage;
    [SerializeField] private Sprite uncommonImage;
    [SerializeField] private Sprite rareImage;

    [Header("Animation")]
    [SerializeField] private RectTransform cardVisual;
    [SerializeField] private float drawMoveDuration = 0.35f;
    [SerializeField] private float useMoveDuration = 0.35f;
    [SerializeField] private float usedCardDiscardMoveDuration = 0.35f;
    [SerializeField] private float handDiscardMoveDuration = 0.35f;
    [SerializeField] private float absorbOrExhaustDuration = 0.35f;
    [SerializeField] private float flipDuration = 0.25f;
    [SerializeField] private float discardShrinkDuration = 0.05f;
    [SerializeField] private float returnDuration = 0.2f;

    [Header("Drag")]
    [SerializeField] private float selectedScale = 1.3f;
    [SerializeField] private float scaleDuration = 0.1f;

    private CardData cardData;
    private CardDescriptionBinding descriptionBinding;

    private void OnEnable() { if (!isUsed) descriptionBinding?.Enable(); }
    private void OnDisable() { descriptionBinding?.Disable(); SetMulliganSelected(false); }
    private void OnDestroy() { descriptionBinding?.Disable(); }

    private BattleManager battleManager;
    private CardHandController handController;

    private bool isFaceUp = true;
    private Coroutine drawCoroutine;

    private bool isDragging = false;
    private bool isUsed;
    private bool presentationBusy;
    private GameObject mulliganBorder;
    private CanvasGroup usedInputGroup;
    public bool IsMoving => isDragging || presentationBusy || drawCoroutine != null;
    public bool CanMulligan => isActiveAndEnabled && cardData != null && !isUsed && !IsMoving &&
        handController != null && transform.parent == handController.transform;

    public bool CanHover => !CardInspectionUI.BlocksGameplayInput && !DeckOverviewUI.BlocksBattleInput && !SettingsUI.BlocksBattleInput &&
        (battleManager == null || !battleManager.BlocksCardInteraction) && CanMulligan;

    public static bool HasBusyCards(BattleManager battle)
    {
        foreach (CardUI card in FindObjectsByType<CardUI>(FindObjectsSortMode.None))
            if (card.battleManager == battle && (card.isDragging || card.presentationBusy || card.drawCoroutine != null || card.isUsed)) return true;
        return false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && battleManager != null && battleManager.Mulligans.IsSelecting)
        {
            battleManager.Mulligans.Toggle(this);
            return;
        }
        if (eventData.button == PointerEventData.InputButton.Right && CanHover)
            CardInspectionUI.TryOpen(cardData, battleManager);
    }

    private void ResetHover() { GetComponent<CardHoverUI>()?.ResetHover(); }

    private void StopScaleAnimation()
    {
        if (scaleCoroutine == null) return;
        StopCoroutine(scaleCoroutine);
        scaleCoroutine = null;
    }

    public bool IsUsed => isUsed;
    internal TMP_Text DescriptionText => descriptionText;

    public void PresentWhileResolving(RectTransform usingPoint)
    {
        if (isUsed && cardVisual != null && usingPoint != null) cardVisual.position = usingPoint.position;
    }

    public void SetMulliganSelected(bool selected)
    {
        if (mulliganBorder == null && selected && cardVisual != null)
        {
            mulliganBorder = new GameObject("MulliganSelectionBorder", typeof(RectTransform));
            mulliganBorder.layer = gameObject.layer;
            RectTransform rect = (RectTransform)mulliganBorder.transform;
            rect.SetParent(cardVisual, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            AddMulliganEdge("Top", new Vector2(0, 1), Vector2.one, new Vector2(0, 4), new Vector2(0, -2));
            AddMulliganEdge("Bottom", Vector2.zero, new Vector2(1, 0), new Vector2(0, 4), new Vector2(0, 2));
            AddMulliganEdge("Left", Vector2.zero, new Vector2(0, 1), new Vector2(4, 0), new Vector2(2, 0));
            AddMulliganEdge("Right", new Vector2(1, 0), Vector2.one, new Vector2(4, 0), new Vector2(-2, 0));
        }
        if (mulliganBorder != null) mulliganBorder.SetActive(selected);
    }

    private void AddMulliganEdge(string name, Vector2 min, Vector2 max, Vector2 size, Vector2 position)
    {
        var edge = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        edge.layer = gameObject.layer;
        RectTransform rect = (RectTransform)edge.transform; rect.SetParent(mulliganBorder.transform, false);
        rect.anchorMin = min; rect.anchorMax = max; rect.sizeDelta = size; rect.anchoredPosition = position;
        UnityEngine.UI.Image image = edge.GetComponent<UnityEngine.UI.Image>();
        image.color = new Color(0.1f, 1f, 0.2f, 1f); image.raycastTarget = false;
    }

    internal void PauseDescriptionUpdates() { descriptionBinding?.Disable(); }

    internal void ResumeDescriptionUpdates()
    {
        if (isActiveAndEnabled && !isUsed) descriptionBinding?.Enable();
    }

    public void MarkAsUsed()
    {
        PauseDescriptionUpdates();
        ResetHover();
        StopScaleAnimation();
        isUsed = true;
        isDragging = false;
        if (usedInputGroup == null) usedInputGroup = GetComponent<CanvasGroup>();
        if (usedInputGroup == null) usedInputGroup = gameObject.AddComponent<CanvasGroup>();
        usedInputGroup.blocksRaycasts = false;
    }

    private Transform originalParent;
    private int originalSiblingIndex;
    private Vector3 dragOffset;
    private Vector3 originalPosition;

    private Vector3 originalVisualScale;
    private Coroutine scaleCoroutine;

    private Vector2 baseHandSize;
    private TMP_Text[] responsiveTexts;
    private float[] baseFontSizes;

    public void ResizeForHand(float ratio)
    {
        RectTransform rect = (RectTransform)transform;
        if (responsiveTexts == null)
        {
            baseHandSize = rect.rect.size;
            responsiveTexts = GetComponentsInChildren<TMP_Text>(true);
            baseFontSizes = new float[responsiveTexts.Length];
            for (int i = 0; i < responsiveTexts.Length; i++)
                baseFontSizes[i] = responsiveTexts[i].fontSize;
        }

        ratio = Mathf.Clamp01(ratio);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, baseHandSize.x * ratio);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, baseHandSize.y * ratio);
        for (int i = 0; i < responsiveTexts.Length; i++)
        {
            if (responsiveTexts[i] != null)
                responsiveTexts[i].fontSize = baseFontSizes[i] * ratio;
        }
    }

    private void Update()
    {
        if (!isDragging || CardInspectionUI.BlocksGameplayInput || DeckOverviewUI.BlocksBattleInput || SettingsUI.BlocksBattleInput)
            return;

        transform.position =
            Input.mousePosition + dragOffset;

        if (Input.GetMouseButtonUp(0))
        {
            EndDrag();
        }
    }

    public void SetFaceUp(bool faceUp)
    {
        isFaceUp = faceUp;

        front.SetActive(faceUp);
        back.SetActive(!faceUp);
    }

    public void PlayDrawAnimation(RectTransform startPoint)
    {
        ResetHover();
        if (drawCoroutine != null)
            StopCoroutine(drawCoroutine);

        drawCoroutine = StartCoroutine(
            DrawAnimation(startPoint));
    }

    private IEnumerator DrawAnimation(RectTransform startPoint)
    {
        GameSfx.PlayThrottled(SfxId.CardDraw, .08f);
        SetFaceUp(false);

        cardVisual.localScale = Vector3.one;

        // 시작점의 월드 좌표를 CardVisual 부모 기준 좌표로 변환
        RectTransform visualParent =
            cardVisual.parent as RectTransform;

        Vector3 startLocalPosition =
            visualParent.InverseTransformPoint(startPoint.position);

        // 목표 위치는 Card 루트의 중심
        Vector3 targetLocalPosition = Vector3.zero;

        cardVisual.localPosition = startLocalPosition;

        float elapsed = 0f;

        while (elapsed < drawMoveDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / drawMoveDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            cardVisual.localPosition =
                Vector3.Lerp(startLocalPosition, targetLocalPosition, t);

            yield return null;
        }

        cardVisual.localPosition = targetLocalPosition;

        // 뒷면을 접고 앞면으로 전환
        yield return FlipHalf(1f, 0f, flipDuration * 0.5f);

        SetFaceUp(true);

        yield return FlipHalf(0f, 1f, flipDuration * 0.5f);

        cardVisual.localScale = Vector3.one;
        drawCoroutine = null;
    }

    private IEnumerator FlipHalf(
        float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 scale = cardVisual.localScale;
            scale.x = Mathf.Lerp(from, to, t);
            cardVisual.localScale = scale;

            yield return null;
        }

        Vector3 finalScale = cardVisual.localScale;
        finalScale.x = to;
        cardVisual.localScale = finalScale;
    }

    public IEnumerator DiscardAnimation(RectTransform discardPilePoint) =>
        DiscardAnimation(discardPilePoint, handDiscardMoveDuration);

    private IEnumerator DiscardAnimation(RectTransform discardPilePoint, float discardMoveDuration)
    {
        if (cardVisual == null || discardPilePoint == null)
            yield break;

        GameSfx.PlayThrottled(SfxId.CardDiscard, .08f);
        ResetHover();
        StopScaleAnimation();
        presentationBusy = true;

        // 현재 위치와 크기 저장
        Vector3 startPosition = cardVisual.position;
        Vector3 startScale = cardVisual.localScale;

        // 버림 더미의 위치
        Vector3 endPosition = discardPilePoint.position;

        // 버림 더미의 크기를 기준으로 목표 크기 계산
        Vector3 targetScale = CalculateTargetScale(discardPilePoint);

        // -------------------------------------------------
        // 1. 카드 뒷면으로 변경
        // -------------------------------------------------

        SetFaceUp(false);

        // -------------------------------------------------
        // 2. 카드 크기 축소
        // -------------------------------------------------

        float elapsed = 0f;

        while (elapsed < discardShrinkDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / discardShrinkDuration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            cardVisual.localScale =
                Vector3.Lerp(startScale, targetScale, t);

            yield return null;
        }

        cardVisual.localScale = targetScale;

        // -------------------------------------------------
        // 3. 버림 더미 위치로 이동
        // -------------------------------------------------

        elapsed = 0f;

        while (elapsed < discardMoveDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / discardMoveDuration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            cardVisual.position =
                Vector3.Lerp(startPosition, endPosition, t);

            yield return null;
        }

        cardVisual.position = endPosition;
        presentationBusy = false;
    }

    private Vector3 CalculateTargetScale(
        RectTransform discardPilePoint)
    {
        RectTransform cardRect = cardVisual;

        // 카드와 버림 더미의 실제 크기 비율
        float scaleX =
            discardPilePoint.rect.width /
            cardRect.rect.width;

        float scaleY =
            discardPilePoint.rect.height /
            cardRect.rect.height;

        float scale = Mathf.Min(scaleX, scaleY);

        return new Vector3(
            scale,
            scale,
            1f
        );
    }

    public IEnumerator UsedCardAnimation(
        RectTransform cardUsingPoint, RectTransform discardPilePoint,
        Transform absorbPoint = null, bool exhaust = false)
    {
        yield return MoveToUsingAreaAnimation(cardUsingPoint);
        yield return CompleteUsedCardAnimation(discardPilePoint, absorbPoint, exhaust);
    }

    public IEnumerator MoveToUsingAreaAnimation(RectTransform cardUsingPoint)
    {
        if (cardVisual == null || cardUsingPoint == null) yield break;
        try
        {
            ResetHover();
            StopScaleAnimation();
            presentationBusy = true;

            // 카드 사용 연출 중에는 카드 뒷면을 표시
            SetFaceUp(true);

            // 1. CardUsingArea로 이동
            Vector3 startPosition = cardVisual.position;
            Vector3 usingPosition = cardUsingPoint.position;

            // 시작 스케일
            Vector3 startScale = cardVisual.localScale;

            // CardUsingArea에 맞는 목표 스케일 계산
            RectTransform usingArea = cardUsingPoint;

            float scaleX =
                usingArea.rect.width / cardVisual.rect.width;

            float scaleY =
                usingArea.rect.height / cardVisual.rect.height;

            // 카드 비율을 유지하면서 영역 안에 맞춤
            float targetScaleFactor = Mathf.Min(scaleX, scaleY);

            Vector3 targetScale =
                startScale * targetScaleFactor;

            float elapsed = 0f;

            while (elapsed < useMoveDuration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / useMoveDuration);
                t = Mathf.SmoothStep(0f, 1f, t);

                cardVisual.position = Vector3.Lerp(
                    startPosition,
                    usingPosition,
                    t
                );

                // 크기 축소
                cardVisual.localScale = Vector3.Lerp(
                    startScale,
                    targetScale,
                    t
                );

                yield return null;
            }

            cardVisual.position = usingPosition;
            cardVisual.localScale = targetScale;
        }
        finally { presentationBusy = false; }
    }

    public IEnumerator CompleteUsedCardAnimation(
        RectTransform discardPilePoint, Transform absorbPoint = null, bool exhaust = false)
    {
        if (cardVisual == null || discardPilePoint == null) yield break;
        presentationBusy = true;
        try
        {
            if (absorbPoint != null || exhaust)
            {
                GameSfx.Play(exhaust ? SfxId.CardExhaust : SfxId.CardAbsorb);
                Vector3 destination = absorbPoint != null && !exhaust ? absorbPoint.position : cardVisual.position;
                Vector3 fromPosition = cardVisual.position;
                Vector3 fromScale = cardVisual.localScale;
                float elapsed = 0f;
                while (elapsed < absorbOrExhaustDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / absorbOrExhaustDuration));
                    cardVisual.position = Vector3.Lerp(fromPosition, destination, t);
                    cardVisual.localScale = Vector3.Lerp(fromScale, Vector3.zero, t);
                    yield return null;
                }
                cardVisual.localScale = Vector3.zero;
            }
            else
                yield return DiscardAnimation(discardPilePoint, usedCardDiscardMoveDuration);
        }
        finally { presentationBusy = false; }
    }

    public void SetCard(CardData data, BattleManager manager)
    {
        SetMulliganSelected(false);
        ResetHover();
        cardData = data;
        battleManager = manager;
        isUsed = false;
        if (usedInputGroup != null) usedInputGroup.blocksRaycasts = true;

        artwork.sprite = data.artwork;
        if (frontImage != null)
        {
            Sprite selectedFront = data.deckType == CardDeckType.TypeDream ? dreamFrontImage : nightmareFrontImage;
            if (selectedFront != null) frontImage.sprite = selectedFront;
        }
        if (costImage != null)
        {
            costImage.sprite = data.deckType == CardDeckType.TypeDream
                ? dreamCostImage
                : nightmareCostImage;
        }
        if (data.deckType == CardDeckType.TypeDream)
        {
            costText.text = data.CostLabel;
            backImage.sprite = dreamBackImage;
        }
        if (data.deckType == CardDeckType.TypeNightmare)
        {
            costText.text = data.CostLabel;
            backImage.sprite = nightmareBackImage;
        }
        nameText.text = data.cardName;
        if (descriptionBinding == null)
            descriptionBinding = new CardDescriptionBinding(text =>
            {
                if (descriptionText != null) descriptionText.text = text;
            });
        descriptionBinding.Bind(data, manager, isActiveAndEnabled);
        typeText.text = data.TypeLabel;

        if (data.rarity == CardRarity.Common)
        {
            rarityImage.sprite = commonImage;
        }
        else if (data.rarity == CardRarity.Uncommon)
        {
            rarityImage.sprite = uncommonImage;
        }
        else
        {
            rarityImage.sprite = rareImage;
        }
    }

    public void SetHandController(CardHandController controller)
    {
        handController = controller;
    }

    //public void OnPointerClick(PointerEventData eventData)
    //{
    //    Debug.Log($"Card Clicked: {eventData.clickCount}");

    //    if (eventData.clickCount == 2)
    //    {
    //        Debug.Log("더블클릭 감지");
    //        UseCard();
    //    }
    //}

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        StartDrag();
    }

    private RectTransform GetCardAnimationLayer()
    {
        if (handController == null)
            return null;

        return handController.GetCardAnimationLayer();
    }

    private RectTransform GetBattleArea()
    {
        if (handController == null)
            return null;

        return handController.GetBattleArea();
    }

    private void StartDrag()
    {
        if (!CanHover) return;
        if (cardData == null)
            return;

        if (battleManager == null)
            return;

        if (handController == null)
        {
            Debug.LogError("HandController가 설정되지 않았습니다.");
            return;
        }

        RectTransform animationLayer =
            handController.GetCardAnimationLayer();

        if (animationLayer == null)
        {
            Debug.LogError("CardAnimationLayer가 설정되지 않았습니다.");
            return;
        }

        ResetHover();
        isDragging = true;
        GameSfx.Play(SfxId.CardPickUp);

        originalPosition = transform.position;

        // 원래 크기 저장
        originalVisualScale = cardVisual.localScale;

        // 원래 부모와 위치 기억
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();

        // LayoutGroup의 영향을 받지 않도록 이동
        transform.SetParent(animationLayer, true);

        // 카드가 현재 위치에서 시작하도록 유지
        dragOffset = transform.position - Input.mousePosition;

        // 카드 확대
        SetSelected(true);
    }

    private void SetSelected(bool selected)
    {
        if (scaleCoroutine != null)
        {
            StopCoroutine(scaleCoroutine);
        }

        Vector3 targetScale;

        if (selected)
        {
            targetScale =
                originalVisualScale * selectedScale;
        }
        else
        {
            targetScale =
                originalVisualScale;
        }

        scaleCoroutine = StartCoroutine(
            ScaleCard(targetScale)
        );
    }

    private IEnumerator ScaleCard(Vector3 targetScale)
    {
        Vector3 startScale = cardVisual.localScale;

        float elapsed = 0f;

        while (elapsed < scaleDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / scaleDuration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            cardVisual.localScale =
                Vector3.Lerp(
                    startScale,
                    targetScale,
                    t
                );

            yield return null;
        }

        cardVisual.localScale = targetScale;

        scaleCoroutine = null;
    }

    private void EndDrag()
    {
        isDragging = false;

        if (handController == null)
        {
            ReturnToHand();
            return;
        }

        RectTransform battleArea =
            handController.GetBattleArea();

        if (battleArea == null)
        {
            Debug.LogError("BattleArea가 설정되지 않았습니다.");
            ReturnToHand();
            return;
        }

        bool isInsideBattleArea =
            RectTransformUtility.RectangleContainsScreenPoint(
                battleArea,
                Input.mousePosition,
                null
            );

        if (isInsideBattleArea)
        {
            UseCard();
        }
        else
        {
            ReturnToHand();
        }
    }

    //private void ReturnToHand()
    //{
    //    transform.SetParent(originalParent, true);
    //    transform.SetSiblingIndex(originalSiblingIndex);

    //    LayoutRebuilder.ForceRebuildLayoutImmediate(
    //        originalParent as RectTransform
    //    );
    //}

    private void ReturnToHand()
    {
        StartCoroutine(ReturnToHandAnimation());
    }

    private IEnumerator ReturnToHandAnimation()
    {
        ResetHover();
        StopScaleAnimation();
        presentationBusy = true;
        Vector3 startPosition = transform.position;
        Vector3 startScale = cardVisual.localScale;

        float elapsed = 0f;

        while (elapsed < returnDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / returnDuration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(
                startPosition,
                originalPosition,
                t
            );

            cardVisual.localScale =
            Vector3.Lerp(
                startScale,
                originalVisualScale,
                t
            );

            yield return null;
        }

        transform.position = originalPosition;
        cardVisual.localScale = originalVisualScale;

        // 원래 손패로 복귀
        transform.SetParent(originalParent, true);
        transform.SetSiblingIndex(originalSiblingIndex);
        GameSfx.Play(SfxId.CardReturn);
        if (handController != null) handController.RefreshCardSizes();

        RectTransform parentRect =
            originalParent as RectTransform;

        if (parentRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
        }
        presentationBusy = false;
    }

    private void UseCard()
    {
        Debug.Log("UseCard 호출");

        if (cardData == null)
        {
            Debug.LogError("cardData가 null입니다.");
            return;
        }

        if (battleManager == null)
        {
            Debug.LogError("battleManager가 null입니다.");
            return;
        }

        Debug.Log($"카드 사용 요청: {cardData.cardName}");

        if (!battleManager.UseCard(this))
        {
            ReturnToHand();
            return;
        }
    }

    public CardData GetCardData()
    {
        return cardData;
    }

    public CardHandController GetHandController()
    {
        return handController;
    }
}
