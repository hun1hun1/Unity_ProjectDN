using UnityEngine;
using UnityEngine.UI;

public class DeckPileButton : MonoBehaviour
{
    [SerializeField]
    private DeckController deckController;

    [SerializeField]
    private DeckListUI deckListUI;

    [SerializeField]
    private CardHandController handController;

    [SerializeField]
    private CardDeckType deckType;

    [SerializeField]
    private bool isDiscardPile;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        if (CardInspectionUI.BlocksGameplayInput || DeckOverviewUI.BlocksBattleInput || SettingsUI.BlocksBattleInput) return;
        bool opening = !deckListUI.IsOpen;
        if (isDiscardPile)
        {
            deckListUI.ShowCards(deckController.GetDiscardPile(deckType), handController);
        }
        else
        {
            deckListUI.ShowCards(deckController.GetDrawPile(deckType), handController);
        }
        if (opening && deckListUI.IsOpen) GameSfx.Play(SfxId.PanelOpen);
    }
}
