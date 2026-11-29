using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class EnemyAction : ScriptableObject
{
    [SerializeField]
    private Sprite actionIcon;

    [SerializeField]
    private string actionName;

    [SerializeField]
    [Tooltip("Shared icons by action kinds. Composite combinations take priority; Action Icon is the fallback.")]
    private EnemyActionIconSet iconSet;

    [Header("Presentation")]
    public CardPresentation presentation;
    [SerializeField] private bool replaceIdleAfterAction;
    [SerializeField] private UISpriteAnimation idleAfterAction;
    [Header("Follow-up (random patterns)")]
    [SerializeField] private EnemyAction followUp;
    [SerializeField, Range(0, 1)] private float followUpChance = 1;
    [SerializeField] private UISpriteAnimation returnToDefaultIdle;

    internal EnemyAction FollowUp => followUp;

    public virtual EnemyActionKinds GetActionKinds() => EnemyActionKinds.None;
    protected Sprite GetKindIcon(EnemyActionKinds kinds) => iconSet != null ? iconSet.GetIcon(kinds) : null;
    public void Validate() => Validate(new HashSet<EnemyAction>());
    internal virtual void Validate(HashSet<EnemyAction> visiting)
    {
        presentation?.Validate();
        if (replaceIdleAfterAction) idleAfterAction?.Validate();
        if (float.IsNaN(followUpChance) || followUpChance < 0 || followUpChance > 1)
            throw new System.InvalidOperationException($"Action '{name}' has an invalid follow-up chance.");
        returnToDefaultIdle?.Validate();
    }
    internal virtual string Preview(EnemyActionPreviewContext context)
    {
        string description = GetActionDescription(context.Battle);
        context.AddIntent($"{description} 행동을 합니다");
        return description;
    }

    public virtual Sprite GetActionIcon()
    {
        return actionIcon != null ? actionIcon : GetKindIcon(GetActionKinds());
    }

    public string GetActionName()
    {
        return actionName;
    }

    public abstract string GetActionDescription();

    public virtual string GetActionDescription(BattleManager battleManager)
    {
        return GetActionDescription();
    }

    internal EnemyAction RollFollowUp(bool wouldRepeatThreeTimes) =>
        followUp != null && !wouldRepeatThreeTimes &&
        (followUpChance >= 1 || followUpChance > 0 && Random.value < followUpChance) ? followUp : null;

    internal IEnumerator PlayRouteExit(BattleManager battle)
    {
        if (returnToDefaultIdle == null || !battle.CanContinueEffects) yield break;
        using (var context = new CardPresentationContext(battle, PresentationTarget.Enemy))
        {
            var visual = context.Visual(PresentationTarget.Enemy);
            if (visual != null && visual.TryGetComponent(out UISpriteAnimator animator))
            {
                context.Play(animator, returnToDefaultIdle);
                while (context.CanContinue && animator != null && animator.isActiveAndEnabled && !animator.IsComplete)
                    yield return null;
            }
        }
        if (battle.CanContinueEffects)
            battle.GetTarget()?.GetComponent<BattleCharacterPresentation>()?.SetBattleIdle(null);
    }

    // Actual turns use this bridge. Execute remains the immediate rules-only API.
    public IEnumerator ExecuteRoutine(BattleManager battle)
    {
        if (battle == null || !battle.CanContinueEffects) yield break;
        Enemy actor = battle.GetTarget();
        if (actor == null || !actor.CanExecutePattern) yield break;
        Validate();
        battle.BindBattleCharacters();
        if (presentation == null) yield return ExecuteEffectsRoutine(battle);
        else yield return ExecutePresentedRoutine(battle, actor);

        // The presentation restores its previous animation before the new stance becomes permanent.
        if (replaceIdleAfterAction && battle.CanContinueEffects && actor != null && actor.CanExecutePattern &&
            actor.TryGetComponent(out BattleCharacterPresentation view))
            view.SetBattleIdle(idleAfterAction);
    }

    private IEnumerator ExecutePresentedRoutine(BattleManager battle, Enemy actor)
    {
        using (var context = new CardPresentationContext(battle, PresentationTarget.Enemy,
            () => actor != null && actor.CanExecutePattern))
        {
            if (!context.CanContinue) yield break;
            if (context.Visual(PresentationTarget.Enemy) == null)
            {
                yield return ExecuteEffectsRoutine(battle);
                yield break;
            }
            yield return presentation.PlayBefore(context);
            if (!context.CanContinue) yield break;
            yield return ExecuteEffectsRoutine(battle);
            if (context.CanContinue) yield return presentation.PlayAfter(context);
        }
    }

    protected virtual IEnumerator ExecuteEffectsRoutine(BattleManager battle)
    {
        Execute(battle);
        yield break;
    }

    public abstract void Execute(BattleManager battleManager);
}
