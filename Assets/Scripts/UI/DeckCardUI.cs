using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DeckCardUI : MonoBehaviour, IPointerClickHandler, ISelectHandler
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

    [Header("Cost Images")]
    [SerializeField] private UnityEngine.UI.Image costImage;
    [SerializeField] private Sprite dreamCostImage;
    [SerializeField] private Sprite nightmareCostImage;

    [Header("Card Rarity Images")]
    [SerializeField] private UnityEngine.UI.Image rarityImage;
    [SerializeField] private Sprite commonImage;
    [SerializeField] private Sprite uncommonImage;
    [SerializeField] private Sprite rareImage;

    [SerializeField] private bool allowInspection = true;
    [SerializeField] private bool inspectOnLeftClick;
    private CardData cardData;
    private System.Action onSelectionFocused;
    private BattleManager battleContext;
    private CardDescriptionBinding descriptionBinding;
    internal TMP_Text DescriptionText => descriptionText;
    internal System.Action InspectionOverride { get; set; }

    public void OnPointerClick(PointerEventData eventData)
    {
        var button = inspectOnLeftClick ? PointerEventData.InputButton.Left : PointerEventData.InputButton.Right;
        if (!allowInspection || eventData.button != button) return;
        if (InspectionOverride != null) InspectionOverride();
        else CardInspectionUI.TryOpen(cardData, battleContext);
    }

    internal void MakeSelectable(System.Action select, System.Action onFocused)
    {
        allowInspection = false;
        onSelectionFocused = onFocused;
        var button = gameObject.AddComponent<Button>();
        button.targetGraphic = frontImage;
        button.onClick.AddListener(() => select());
    }

    void ISelectHandler.OnSelect(BaseEventData eventData) => onSelectionFocused?.Invoke();

    internal void DisableInspection() => allowInspection = false;

    internal void HideEmptyArtwork()
    {
        if (artwork.sprite == null) artwork.enabled = false;
    }

    private void OnEnable() { descriptionBinding?.Enable(); }
    private void OnDisable() { descriptionBinding?.Disable(); }
    private void OnDestroy() { descriptionBinding?.Disable(); }

    private TMP_Text[] cardTexts;
    private float[] originalFontSizes;

    public void ResizeForList(float ratio)
    {
        if (cardTexts == null)
        {
            cardTexts = GetComponentsInChildren<TMP_Text>(true);
            originalFontSizes = new float[cardTexts.Length];
            for (int i = 0; i < cardTexts.Length; i++)
                originalFontSizes[i] = cardTexts[i].fontSize;
        }

        for (int i = 0; i < cardTexts.Length; i++)
            cardTexts[i].fontSize = originalFontSizes[i] * ratio;
    }

    public void SetCard(CardData data, BattleManager manager = null, bool applyStatusModifiers = true)
    {
        cardData = data;
        battleContext = manager;
        GetComponent<DeckCardHoverUI>()?.ResetHover();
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
        }
        if (data.deckType == CardDeckType.TypeNightmare)
        {
            costText.text = data.CostLabel;
        }
        nameText.text = data.cardName;
        if (descriptionBinding == null)
            descriptionBinding = new CardDescriptionBinding(text =>
            {
                if (descriptionText != null) descriptionText.text = text;
            });
        descriptionBinding.Bind(data, manager, isActiveAndEnabled, applyStatusModifiers);
        typeText.text = data.TypeLabel;
        if (rarityImage != null)
            rarityImage.sprite = data.rarity == CardRarity.Common ? commonImage
                : data.rarity == CardRarity.Uncommon ? uncommonImage : rareImage;
    }
}