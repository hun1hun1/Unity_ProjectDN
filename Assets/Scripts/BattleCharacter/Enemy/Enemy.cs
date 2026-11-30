using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : BattleCharacter
{
    [SerializeField]
    private EnemyBehavior behavior;

    [SerializeField]
    private EnemyActionUI actionUI;

    private bool isActing;
    private int currentActionIndex;
    private EnemyBehavior preparedBehavior;
    private EnemyAction nextAction;
    private EnemyAction lastAction;
    private int consecutiveCount;
    private readonly List<EnemyAction> actionCandidates = new List<EnemyAction>();
    private readonly List<float> candidateWeights = new List<float>();
    public EnemyAction NextAction => nextAction;
    private BattleManager battleContext;
    private Player subscribedPlayer;
    private EnemyHealthPhase encounterPhase;
    internal bool IsChangingPhase { get; private set; }
    internal bool CanExecutePattern => isActiveAndEnabled && GetCurrentHP() > 0 && !IsChangingPhase;

    public void ConfigureEncounter(BattleEncounterDefinition encounter)
    {
        if (encounter == null) throw new System.ArgumentNullException(nameof(encounter));
        encounter.Validate();
        EffectSequence.Stop(this);
        behavior = encounter.behavior;
        encounterPhase = behavior.HealthPhase;
        ResetActionPattern();
        StatusEffects.Remove(StatusEffectType.GateClosed);
        if (TryGetComponent(out BattleCharacterPresentation view))
        {
            view.SetBattleIdle(null);
            view.SetBattleDefeat(null);
        }
        int maximumHealth = GetMaxHP();
        RestoreHealth(maximumHealth, maximumHealth);
        PrepareEncounterPhase();
        RefreshNextActionUI();
    }

    public void BindBattle(BattleManager battleManager)
    {
        UnsubscribeStatuses();
        bool changedBattle = battleContext != null && battleContext != battleManager;
        battleContext = battleManager;
        if (changedBattle) ResetActionPattern();
        if (isActiveAndEnabled) SubscribeStatuses();
        PrepareEncounterPhase();
        RefreshNextActionUI();
    }

    public void BindActionUI(EnemyActionUI ui)
    {
        actionUI = ui;
        RefreshNextActionUI();
    }

    private void OnEnable()
    {
        SubscribeStatuses();
        PrepareEncounterPhase();
        RefreshNextActionUI();
    }

    private void OnDisable()
    {
        UnsubscribeStatuses();
        EffectSequence.Stop(this);
    }

    private void SubscribeStatuses()
    {
        UnsubscribeStatuses();
        StatusEffects.Changed += RefreshNextActionUI;
        VitalsChanged += RefreshNextActionUI;
        HealthChanged += OnEncounterHealthChanged;
        subscribedPlayer = battleContext != null ? battleContext.GetPlayer() : null;
        if (subscribedPlayer != null)
        {
            subscribedPlayer.StatusEffects.Changed += RefreshNextActionUI;
            subscribedPlayer.VitalsChanged += RefreshNextActionUI;
        }
    }

    private void UnsubscribeStatuses()
    {
        StatusEffects.Changed -= RefreshNextActionUI;
        VitalsChanged -= RefreshNextActionUI;
        HealthChanged -= OnEncounterHealthChanged;
        if (subscribedPlayer != null)
        {
            subscribedPlayer.StatusEffects.Changed -= RefreshNextActionUI;
            subscribedPlayer.VitalsChanged -= RefreshNextActionUI;
        }
        subscribedPlayer = null;
    }

    private void RefreshNextActionUI()
    {
        PrepareNextAction();
        UpdateNextActionUI(nextAction);
    }

    protected override void Awake()
    {
        base.Awake();

        ResetActionPattern();

        RefreshNextActionUI();
    }

    protected override void Die()
    {
        Debug.Log($"{gameObject.name}이(가) 사망했습니다.");

        // 적 사망 처리
    }

    public void EnemyTurn(BattleManager battleManager) =>
        EffectSequence.Start(battleManager, EnemyTurnRoutine(battleManager));

    public IEnumerator EnemyTurnRoutine(BattleManager battleManager)
    {
        if (this == null || isActing || !isActiveAndEnabled || battleManager == null || !battleManager.CanContinueEffects) yield break;
        while (IsChangingPhase && battleManager.CanContinueEffects) yield return null;
        if (!CanExecutePattern || !battleManager.CanContinueEffects) yield break;
        PrepareNextAction();
        if (behavior == null) yield break;
        isActing = true;
        try
        {
            EnemyAction action = nextAction;
            if (action != null) yield return action.ExecuteRoutine(battleManager);
            if (this == null || !battleManager.CanContinueEffects || !CanExecutePattern) yield break;
            yield return CompleteAction(action, battleManager);
        }
        finally { isActing = false; }
    }

    private IEnumerator CompleteAction(EnemyAction action, BattleManager battleManager)
    {
        if (action != null)
        {
            consecutiveCount = action == lastAction ? Mathf.Min(2, consecutiveCount + 1) : 1;
            lastAction = action;
        }

        if (behavior.SelectionMode == EnemyActionSelectionMode.Sequential)
        {
            currentActionIndex++;
            if (currentActionIndex >= behavior.GetActionCount()) currentActionIndex = 0;
        }
        nextAction = null;
        if (battleManager != null && !battleManager.CanContinueEffects)
        {
            UpdateNextActionUI(null);
            yield break;
        }

        if (behavior.SelectionMode == EnemyActionSelectionMode.RandomNoThreeConsecutive && action != null)
        {
            nextAction = action.RollFollowUp(consecutiveCount >= 2 && action.FollowUp == lastAction);
            if (nextAction != null)
            {
                RefreshNextActionUI();
                yield break;
            }
            yield return action.PlayRouteExit(battleManager);
            if (!battleManager.CanContinueEffects) yield break;
        }

        SelectNextAction();
        RefreshNextActionUI();
    }

    private void ResetActionPattern()
    {
        if (behavior != null) behavior.Validate();
        preparedBehavior = behavior;
        currentActionIndex = 0;
        lastAction = null;
        consecutiveCount = 0;
        nextAction = null;
        SelectNextAction();
    }

    private void PrepareNextAction()
    {
        if (IsChangingPhase || GetCurrentHP() <= 0 && encounterPhase != null)
        {
            nextAction = null;
            return;
        }
        if (preparedBehavior != behavior) ResetActionPattern();
        // Sequential intent also respects callers that explicitly reset the sequence index.
        else if (behavior != null && behavior.SelectionMode == EnemyActionSelectionMode.Sequential)
            nextAction = behavior.GetAction(currentActionIndex);
    }

    private void SelectNextAction()
    {
        nextAction = null;
        if (behavior == null) return;
        if (behavior.SelectionMode == EnemyActionSelectionMode.Sequential)
        {
            nextAction = behavior.GetAction(currentActionIndex);
            return;
        }

        actionCandidates.Clear();
        candidateWeights.Clear();
        double totalWeight = 0;
        for (int i = 0; i < behavior.GetActionCount(); i++)
        {
            EnemyAction candidate = behavior.GetAction(i);
            float weight = behavior.GetWeight(i);
            if (weight <= 0 || candidate == null || consecutiveCount >= 2 && candidate == lastAction || actionCandidates.Contains(candidate))
                continue;
            actionCandidates.Add(candidate);
            candidateWeights.Add(weight);
            totalWeight += weight;
        }
        if (actionCandidates.Count == 0) return;
        if (!behavior.HasWeights)
        {
            nextAction = actionCandidates[Random.Range(0, actionCandidates.Count)];
            return;
        }

        double draw = Random.value * totalWeight;
        nextAction = actionCandidates[actionCandidates.Count - 1];
        for (int i = 0; i < actionCandidates.Count; i++)
        {
            draw -= candidateWeights[i];
            if (draw >= 0) continue;
            nextAction = actionCandidates[i];
            break;
        }
    }

    private void PrepareEncounterPhase()
    {
        EnemyHealthPhase phase = encounterPhase;
        if (phase == null || battleContext == null || !battleContext.CanContinueEffects ||
            !isActiveAndEnabled || IsChangingPhase || GetCurrentHP() <= 0) return;
        if (phase.ShouldOpen(GetCurrentHP(), GetMaxHP()))
        {
            IsChangingPhase = true;
            nextAction = null;
            UpdateNextActionUI(null);
            StatusEffects.Remove(phase.ClosedStatus.Type);
            EffectSequence.Start(this, OpenPhase(battleContext, phase));
        }
        else if (!StatusEffects.HasStatus(phase.ClosedStatus.Type))
            StatusEffects.Apply(phase.ClosedStatus, 0);
    }

    private void OnEncounterHealthChanged(int delta)
    {
        if (delta < 0) PrepareEncounterPhase();
    }

    private IEnumerator OpenPhase(BattleManager battle, EnemyHealthPhase phase)
    {
        try
        {
            // Release effects using the previous pose before playing the transition.
            if (Application.isPlaying) yield return null;
            while (battle.CanContinueEffects && (isActing || battle.IsResolvingCard))
                yield return null;
            if (!battle.CanContinueEffects || GetCurrentHP() <= 0) yield break;

            if (TryGetComponent(out BattleCharacterPresentation view) && view.Visual != null &&
                view.Visual.TryGetComponent(out UISpriteAnimator animator) && animator.isActiveAndEnabled)
            {
                using (var context = new CardPresentationContext(battle, PresentationTarget.Enemy))
                {
                    context.Play(animator, phase.OpeningAnimation);
                    bool playedOpeningSound = phase.OpeningSound == SfxId.None;
                    while (context.CanContinue && animator != null && animator.isActiveAndEnabled && !animator.IsComplete)
                    {
                        if (!playedOpeningSound && animator.CurrentFrame >= phase.OpeningSoundFrame)
                        {
                            playedOpeningSound = true;
                            context.Sound(GameSfx.Resolve(phase.OpeningSound), 1f);
                        }
                        yield return null;
                    }
                }
            }

            if (!battle.CanContinueEffects || GetCurrentHP() <= 0) yield break;
            view?.SetBattleIdle(phase.OpenIdle);
            view?.SetBattleDefeat(phase.OpenDefeat);
            encounterPhase = null;
            behavior = phase.OpenBehavior;
            ResetActionPattern();
            AddBlock(phase.OpeningBlock);
        }
        finally
        {
            IsChangingPhase = false;
            if (this != null && battle != null && battle.CanContinueEffects)
                RefreshNextActionUI();
        }
    }

    private void UpdateNextActionUI(EnemyAction action)
    {
        if (actionUI == null) return;
        if (action == null)
        {
            actionUI.ClearAction();
            return;
        }

        actionUI.SetAction(action, battleContext);
    }
}