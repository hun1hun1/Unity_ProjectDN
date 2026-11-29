using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class StatusIconUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [SerializeField] private UnityEngine.UI.Image icon;
    [SerializeField] private TMP_Text turnsText;
    public StatusEffectType StatusType { get; private set; }
    private StatusTooltipUI tooltip;
    private ActiveStatusEffect status;
    private ActiveContinuousCard continuousCard;
    private PendingDelayedEffect delayedEffect;
    public long DelayedEffectId => delayedEffect != null ? delayedEffect.Id : 0;
    public long ContinuousCardId => continuousCard != null ? continuousCard.Id : 0;
    private bool hovered;

    public void BindTooltip(StatusTooltipUI value)
    {
        if (tooltip != null) tooltip.Hide(this);
        tooltip = value;
        hovered = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || tooltip == null || (status == null && continuousCard == null && delayedEffect == null)) return;
        hovered = true;
        if (delayedEffect != null) tooltip.ShowDelayed(this, delayedEffect, eventData.position);
        else if (continuousCard != null) tooltip.ShowContinuous(this, continuousCard, eventData.position);
        else tooltip.Show(this, status, eventData.position);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (hovered && tooltip != null) tooltip.Move(this, eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData) { CloseTooltip(); }
    private void OnDisable() { CloseTooltip(); }

    public void CloseTooltip()
    {
        hovered = false;
        if (tooltip != null) tooltip.Hide(this);
    }

    public void SetDelayedEffect(PendingDelayedEffect entry)
    {
        status = null; continuousCard = null; delayedEffect = entry;
        gameObject.name = entry.Card != null ? entry.Card.cardName : "지연 효과";
        if (icon != null && entry.Icon != null) icon.sprite = entry.Icon;
        if (turnsText != null) turnsText.text = entry.RemainingTurns.ToString();
        if (hovered && tooltip != null) tooltip.RefreshDelayed(this, entry);
    }

    public void SetContinuousCard(ActiveContinuousCard card)
    {
        delayedEffect = null;
        status = null;
        continuousCard = card;
        gameObject.name = card.Card.cardName;
        if (icon != null)
        {
            Sprite sprite = card.Card.continuousIcon != null ? card.Card.continuousIcon : card.Card.artwork;
            if (sprite != null) icon.sprite = sprite;
        }
        if (turnsText != null) turnsText.text = card.IsPermanent ? "∞" : card.RemainingTurns.ToString();
        if (hovered && tooltip != null) tooltip.RefreshContinuous(this, card);
    }

    public void SetStatus(ActiveStatusEffect effect)
    {
        delayedEffect = null;
        continuousCard = null;
        status = effect;
        StatusType = effect.Type;
        gameObject.name = effect.Definition.DisplayName;
        if (icon != null && effect.Definition.Icon != null) icon.sprite = effect.Definition.Icon;
        int amount = effect.Type == StatusEffectType.Burn ? effect.StackCount : effect.RemainingTurns;
        if (turnsText != null)
        {
            if (effect.Type == StatusEffectType.GateClosed) turnsText.text = "";
            else if (effect.Definition.IsAttackPower) turnsText.text = Mathf.Abs(effect.AttackPowerModifier).ToString();
            else if (effect.IsPermanent) turnsText.text = "∞";
            else if (effect.IsPending && !effect.IsActive) turnsText.text = "–";
            else if (amount == 0 && (effect.HasNextAttackBuff || effect.HasNextIncomingAttackBuff)) turnsText.text = "1";
            else turnsText.text = amount.ToString();
        }
        if (hovered && tooltip != null) tooltip.Refresh(this, effect);
    }
}
