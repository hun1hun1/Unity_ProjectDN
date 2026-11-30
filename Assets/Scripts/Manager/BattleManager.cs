using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    [SerializeField] private DeckController deckController;

    [Header("Card Hand")]
    [SerializeField] private CardHandController dreamCardHand;
    [SerializeField] private CardHandController nightmareCardHand;

    [SerializeField] private Player player;
    [SerializeField] private Enemy target;

    [Header("Enemy Prefab")]
    [SerializeField] private RectTransform enemySpawnRoot;
    [SerializeField] private EnemyActionUI enemyActionUI;

    [Header("Card Using Area")]
    [SerializeField] private RectTransform cardUsingPoint;
    [SerializeField] private TurnBannerUI turnBanner;

    public BattleResult Result { get; private set; }
    public event System.Action<BattleResult> BattleEnded;
    private BattleState currentState;
    private bool isResolvingEffects;
    private int activeCardUses;
    private int cardsPlayedThisTurn;
    private int playerTurnNumber;
    private bool turnReadySoundPending;
    public CardUseContext CurrentCardUse { get; private set; }
    public int CurrentSpentAmmo { get; private set; }
    public bool OpeningAvailable => currentState == BattleState.PlayerTurn && CanContinueEffects && cardsPlayedThisTurn == 0;
    public event System.Action OpeningChanged;

    private void ResetOpeningForTurn()
    {
        cardsPlayedThisTurn = 0;
        OpeningChanged?.Invoke();
    }
    private CardUI resolvingCard;
    private Player boundPlayer;
    private Enemy boundEnemy;
    private readonly MulliganSystem mulligans = new MulliganSystem();
    public MulliganSystem Mulligans => mulligans;
    public DelayedEffectSystem DelayedEffects { get; } = new DelayedEffectSystem();
    public CardData CurrentEffectCard { get; private set; }
    public bool BlocksCardInteraction => isResolvingEffects || target != null && target.IsChangingPhase ||
        (turnBanner != null && turnBanner.IsShowing);
    internal bool IsResolvingCard => resolvingCard != null;
    public bool CanContinueEffects => isActiveAndEnabled && currentState != BattleState.BattleEnd;
    public bool HasOtherCardUses => activeCardUses > (resolvingCard != null ? 1 : 0);
    public bool HandsAreMoving => HandIsMoving(dreamCardHand) || HandIsMoving(nightmareCardHand);
    public CardHandController GetHand(CardDeckType type) => GetHandController(type);
    public DeckController GetDeckController() => deckController;
    public void PresentResolvingCard()
    {
        if (resolvingCard != null) resolvingCard.PresentWhileResolving(cardUsingPoint);
    }

    private static bool HandIsMoving(CardHandController hand)
    {
        if (hand == null) return false;
        foreach (CardUI card in hand.GetCardsSnapshot())
            if (card != null && card.isActiveAndEnabled && !card.IsUsed && card.IsMoving) return true;
        return false;
    }

    public IEnumerator ExecuteEffectsRoutine(CardEffect[] effects, ActiveContinuousCard source = null, CardData sourceCard = null)
    {
        if (effects == null) yield break;
        BindBattleCharacters();
        CardData previousCard = CurrentEffectCard;
        CurrentEffectCard = sourceCard ?? source?.Card ?? previousCard;
        try
        {
            foreach (CardEffect effect in effects)
            {
                if (!CanContinueEffects || (source != null && !source.IsActive)) yield break;
                if (effect == null) continue;
                IEnumerator step = source == null ? effect.ExecuteRoutine(this) : effect.ActivateContinuousRoutine(this, source);
                if (step != null) yield return step;
            }
        }
        finally { CurrentEffectCard = previousCard; }
    }

    public IEnumerator ExecuteWithSpentAmmoRoutine(CardEffect[] effects, int spentAmmo,
        ActiveContinuousCard source = null, CardData sourceCard = null)
    {
        int previous = CurrentSpentAmmo;
        CurrentSpentAmmo = System.Math.Max(0, spentAmmo);
        try { yield return ExecuteEffectsRoutine(effects, source, sourceCard); }
        finally { CurrentSpentAmmo = CanContinueEffects ? previous : 0; }
    }

    public IEnumerator ExecuteCardEffectsRoutine(CardData card, int repeatCount, ActiveContinuousCard source = null)
    {
        if (card == null) yield break;
        for (int i = 0; i < repeatCount; i++)
        {
            if (!CanContinueEffects || source != null && !source.IsActive) yield break;
            yield return ExecuteEffectsRoutine(card.effects, source, card);
        }
    }

    // Only explicit card uses enter this bridge; delayed/turn-start effects remain unchanged.
    public IEnumerator ExecutePresentedCardRoutine(CardData card, IEnumerator effects)
    {
        CardPresentation definition = card != null ? card.presentation : null;
        if (definition == null) { if (effects != null) yield return effects; yield break; }
        definition.Validate();
        using (var context = new CardPresentationContext(this))
        {
            if (context.Visual(PresentationTarget.Player) == null)
            {
                if (effects != null) yield return effects;
                yield break;
            }
            yield return definition.PlayBefore(context);
            if (!context.CanContinue) yield break;
            if (effects != null) yield return effects;
            if (context.CanContinue) yield return definition.PlayAfter(context);
        }
    }

    public void RunEffectRoutine(IEnumerator sequence) => EffectSequence.Start(this, LockedEffects(sequence));

    private IEnumerator LockedEffects(IEnumerator sequence)
    {
        bool previous = isResolvingEffects;
        isResolvingEffects = true;
        try { if (sequence != null) yield return sequence; }
        finally { isResolvingEffects = previous; }
    }

    internal void BindBattleCharacters()
    {
        if (boundPlayer != player)
        {
            if (boundPlayer != null) boundPlayer.Died -= OnCharacterDied;
            boundPlayer = player;
            if (boundPlayer != null) boundPlayer.Died += OnCharacterDied;
        }
        // Character Awake may have rebound its HUD after our OnEnable. Restore the HUD independently of death subscriptions.
        if (player != null) player.BindDelayedEffects(DelayedEffects);
        if (boundEnemy != target)
        {
            if (boundEnemy != null) boundEnemy.Died -= OnCharacterDied;
            boundEnemy = target;
            if (boundEnemy != null) boundEnemy.Died += OnCharacterDied;
        }
    }

    private void OnEnable() { BindBattleCharacters(); }

    private void OnCharacterDied(BattleCharacter character)
    {
        if (currentState == BattleState.BattleEnd) return;
        bool defeated = character == player || player != null && player.GetCurrentHP() <= 0;
        bool boss = RunSession.Instance?.Progress?.CurrentNode?.SelectedChoice?.Type == MapContentType.BossBattle;
        GameSfx.Play(defeated ? SfxId.Defeat : boss ? SfxId.BossVictory : SfxId.Victory);
        FinishBattle(defeated ? BattleResult.Defeat : BattleResult.Victory);
    }

    public void EndBattle() => FinishBattle(BattleResult.Cancelled);

    public void FinishBattle(BattleResult result)
    {
        if (currentState == BattleState.BattleEnd) return;
        CurrentSpentAmmo = 0;
        Result = result;
        ChangeState(BattleState.BattleEnd);
        if (turnBanner != null) turnBanner.Hide();
        DelayedEffects.Clear();
        mulligans.Cancel();
        if (player != null) player.ContinuousCards.ResetForBattle();
        if (target != null) target.ContinuousCards.ResetForBattle();
        if (player != null) player.StatusEffects.ClearBattleEndStatuses();
        if (target != null) target.StatusEffects.ClearBattleEndStatuses();
        isResolvingEffects = false;
        CardInspectionUI.CloseForBattleEnd();
        BattleEnded?.Invoke(Result);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        EffectSequence.Stop(this);
        if (turnBanner != null) turnBanner.Hide();
        mulligans.Cancel();
        DelayedEffects.Clear();
        if (player != null) player.ContinuousCards.ResetForBattle();
        if (target != null) target.ContinuousCards.ResetForBattle();
        if (boundPlayer != null) boundPlayer.Died -= OnCharacterDied;
        if (boundEnemy != null) boundEnemy.Died -= OnCharacterDied;
        boundPlayer = null; boundEnemy = null;
        CurrentSpentAmmo = 0;
        resolvingCard = null; CurrentEffectCard = null; CurrentCardUse = null; activeCardUses = 0; isResolvingEffects = false;
        ResetOpeningForTurn();
    }

    private void Start()
    {
        // A restored reward checkpoint is already a finished battle.
        if (Result == BattleResult.Victory) return;
        CurrentCardUse = null;
        ResetOpeningForTurn();
        DelayedEffects.Clear();
        BindBattleCharacters();
        if (player != null)
        {
            player.ContinuousCards.ResetForBattle();
            player.StatusEffects.Clear();
            player.StatusEffects.SetRustImmunity(RunRelicInventory.RustImmunity);
        }
        if (target != null)
        {
            target.ContinuousCards.ResetForBattle();
            target.StatusEffects.Clear();
            target.BindBattle(this);
            BindEnemyActionPresentation();
        }
        if (player != null)
        {
            AmmoSystem ammo = player.GetAmmoSystem();
            if (ammo != null)
            {
                ammo.ResetForBattle();
                ammo.Load(RunRelicInventory.BattleStartAmmo);
                // The opening player turn starts here, before the initial draw.
                ammo.Load(RunRelicInventory.TurnStartAmmo);
            }
            RunRelicInventory.ApplyBattleStartBuffs(player);
            int startingBlock = RunRelicInventory.BattleStartBlock;
            if (startingBlock > 0) player.AddBlock(startingBlock);
            if (RunRelicInventory.StartWithHalfDreamGauge) player.GetCostSystem()?.FillDreamGaugeToHalf();
        }
        if (deckController != null)
        {
            deckController.ResetForBattle();
            if (deckController.GetDrawPile(CardDeckType.TypeDream).Count > 1 ||
                deckController.GetDrawPile(CardDeckType.TypeNightmare).Count > 1)
                GameSfx.Play(SfxId.DeckShuffle);
        }
        dreamCardHand?.SetRunHandSizeBonus(RunRelicInventory.DreamHandSizeBonus);
        nightmareCardHand?.SetRunHandSizeBonus(RunRelicInventory.NightmareHandSizeBonus);
        DrawStartingHands();
        playerTurnNumber = 1;
        RunEffectRoutine(ShowOpeningTurn());
    }

    private SfxId encounterEntranceSound;

    internal void QueueEncounterEntranceSound(SfxId cue) => encounterEntranceSound = cue;

    private IEnumerator ShowOpeningTurn()
    {
        // Let the newly loaded battle canvas settle before announcing the first turn.
        yield return null;
        while (CanContinueEffects && RunSession.Instance != null && RunSession.Instance.IsTransitioning)
            yield return null;
        if (CanContinueEffects) GameSfx.Play(encounterEntranceSound);
        encounterEntranceSound = SfxId.None;
        if (!CanContinueEffects) yield break;
        if (turnBanner != null) yield return turnBanner.ShowPlayerTurn(playerTurnNumber);
        turnReadySoundPending = CanContinueEffects;
    }

    private void DrawStartingHands()
    {
        DrawCards(CardDeckType.TypeDream, dreamCardHand);

        DrawCards(CardDeckType.TypeNightmare, nightmareCardHand);
    }

    public bool DrawCard(CardDeckType deckType, CardHandController handController)
    {
        if (handController.IsFull())
            return false;

        CardData cardData = deckController.DrawCard(deckType);

        if (cardData == null)
            return false;

        handController.AddCard(cardData, this);

        return true;
    }

    public void DrawCards(CardDeckType deckType, CardHandController handController)
    {
        while (!handController.IsFull())
        {
            if(!DrawCard(deckType, handController)) break;
        }
    }

    private CardHandController GetHandController(CardDeckType deckType)
    {
        switch (deckType)
        {
            case CardDeckType.TypeDream:
                return dreamCardHand;

            case CardDeckType.TypeNightmare:
                return nightmareCardHand;
        }

        return null;
    }

    public void RefillHand(CardDeckType deckType)
    {
        CardHandController handController = GetHandController(deckType);

        if (handController == null) return;

        DrawCards(deckType, handController);
    }

    public Player GetPlayer()
    {
        return player;
    }

    public Enemy GetTarget()
    {
        return target;
    }

    public void ConfigureEncounter(BattleEncounterDefinition encounter)
    {
        if (encounter == null) throw new System.ArgumentNullException(nameof(encounter));
        encounter.Validate();
        if (encounter.enemyPrefab == null)
        {
            if (target == null) throw new System.InvalidOperationException("A legacy encounter needs an existing enemy.");
            target.ConfigureEncounter(encounter);
            BindBattleCharacters();
            target.BindBattle(this);
            BindEnemyActionPresentation();
            return;
        }
        if (enemySpawnRoot == null)
            throw new System.InvalidOperationException("An enemy prefab needs a battle spawn root.");

        // Defer Awake so the selected encounter is applied before inherited prefab settings can execute.
        GameObject staging = new GameObject("Enemy initialization");
        staging.SetActive(false);
        staging.transform.SetParent(enemySpawnRoot, false);
        Enemy spawned = null;
        try
        {
            spawned = Instantiate(encounter.enemyPrefab, staging.transform, false);
            spawned.gameObject.SetActive(false);
            spawned.transform.SetParent(enemySpawnRoot, false);
            spawned.ConfigureEncounter(encounter);
        }
        catch
        {
            if (spawned != null) DisposeEnemy(spawned);
            throw;
        }
        finally
        {
            if (Application.isPlaying) Destroy(staging);
            else DestroyImmediate(staging);
        }
        Enemy previous = target;
        if (previous != null)
        {
            previous.ContinuousCards.ResetForBattle();
            previous.StatusEffects.Clear();
            previous.gameObject.SetActive(false);
        }
        target = spawned;
        BindBattleCharacters();
        target.BindBattle(this);
        BindEnemyActionPresentation();
        target.gameObject.SetActive(true);
        if (previous != null) DisposeEnemy(previous);
    }

    private void BindEnemyActionPresentation()
    {
        if (target == null) return;
        BattleCharacterPresentation presentation = target.GetComponent<BattleCharacterPresentation>();
        EnemyActionUI owned = presentation != null ? presentation.ActionUI : null;
        if (enemyActionUI != null) enemyActionUI.gameObject.SetActive(owned == null);
        if (owned != null) target.BindActionUI(owned);
        else if (enemyActionUI != null) target.BindActionUI(enemyActionUI);
    }

    private static void DisposeEnemy(Enemy enemy)
    {
        enemy.gameObject.SetActive(false);
        if (Application.isPlaying) Destroy(enemy.gameObject);
        else DestroyImmediate(enemy.gameObject);
    }

    public bool CanInspectCards => currentState == BattleState.PlayerTurn && !BlocksCardInteraction &&
        activeCardUses == 0 && !CardUI.HasBusyCards(this);

    public bool CanUseCard(CardData cardData) => CanUseCard(cardData, out _);

    private bool CanUseCard(CardData cardData, out SfxId failureSound)
    {
        failureSound = SfxId.None;
        if (CardInspectionUI.BlocksGameplayInput || DeckOverviewUI.BlocksBattleInput || SettingsUI.BlocksBattleInput || currentState != BattleState.PlayerTurn || BlocksCardInteraction ||
            cardData == null || cardData.requiredAmmo < 0 || player == null)
            return false;

        if (cardData.presentation != null)
        {
            try { cardData.presentation.Validate(); }
            catch (System.ArgumentException) { return false; }
            catch (System.InvalidOperationException) { return false; }
        }

        if (cardData.type == CardType.Continuous &&
            (deckController == null || !ContinuousCardSystem.CanActivate(cardData)))
            return false;

        CostSystem costSystem = player.GetCostSystem();
        if (costSystem == null) return false;
        if (!costSystem.CanPay(cardData))
        {
            failureSound = SfxId.CostInsufficient;
            return false;
        }

        if (cardData.requiredAmmo == 0)
            return true;

        AmmoSystem ammoSystem = player.GetAmmoSystem();
        if (ammoSystem != null && ammoSystem.HasAmmo(cardData.requiredAmmo)) return true;
        if (ammoSystem != null) failureSound = SfxId.AmmoInsufficient;
        return false;
    }

    public bool UseCard(CardUI cardUI)
    {
        if (cardUI == null || cardUI.IsUsed)
            return false;

        CardData cardData = cardUI.GetCardData();
        if (!CanUseCard(cardData, out SfxId failureSound))
        {
            GameSfx.Play(failureSound);
            return false;
        }

        CostSystem costSystem = player.GetCostSystem();
        bool isXCost = cardData.costMode == CardCostMode.X;
        int paidCost;
        CardUseContext cardUse;
        isResolvingEffects = true;
        try
        {
            // Cost notifications must not rewrite the resolving card's pre-payment preview.
            cardUI.PauseDescriptionUpdates();
            if (!costSystem.TryPay(cardData, out paidCost))
            {
                GameSfx.Play(SfxId.CostInsufficient);
                return false;
            }
            if (cardData.consumeRequiredAmmo && cardData.requiredAmmo > 0 &&
                !player.GetAmmoSystem().TrySpend(cardData.requiredAmmo))
            {
                // Restore the card cost if a resource changed after preflight.
                if (cardData.deckType == CardDeckType.TypeDream)
                    costSystem.AddDreamCost(paidCost, playGainSound: false);
                else
                    costSystem.AddNightmareCost(paidCost, playGainSound: false);
                GameSfx.Play(SfxId.AmmoInsufficient);
                return false;
            }

            cardUse = new CardUseContext(cardData, cardsPlayedThisTurn == 0);
            cardUI.MarkAsUsed();
            cardsPlayedThisTurn++;
            OpeningChanged?.Invoke();
            Debug.Log($"Card used: {cardData.cardName}");

        }
        finally
        {
            if (cardUI != null && !cardUI.IsUsed) cardUI.ResumeDescriptionUpdates();
            isResolvingEffects = false;
        }

        activeCardUses++;
        EffectSequence.Start(this, UseCardRoutine(cardUI, cardData, isXCost ? paidCost : 1, cardUse));
        return true;
    }

    private IEnumerator UseCardRoutine(CardUI cardUI, CardData cardData, int repeatCount, CardUseContext cardUse)
    {
        bool settled = false;
        bool exhausts = repeatCount == 0 ? cardData.exhaustOnUse : cardData.ExhaustsOnUse;
        ActiveContinuousCard continuous = null;
        try
        {
            if (cardUI == null) yield break;
            CardHandController handController = cardUI.GetHandController();
            if (handController != null)
            {
                handController.RemoveCard(cardUI);
                cardUI.transform.SetParent(handController.GetCardAnimationLayer(), true);
            }

            resolvingCard = cardUI;
            CardUseContext previousUse = CurrentCardUse;
            CurrentCardUse = cardUse;
            bool previous = isResolvingEffects;
            isResolvingEffects = true;
            try
            {
                if (handController != null)
                {
                    yield return cardUI.MoveToUsingAreaAnimation(cardUsingPoint);
                    if (cardUI == null || !CanContinueEffects) yield break;
                }
                GameSfx.Play(SfxId.CardUseConfirm);
                IEnumerator effects = cardData.type == CardType.Continuous && repeatCount > 0
                    ? player.ContinuousCards.ActivateRoutine(cardData, this, deckController, entry => continuous = entry, repeatCount)
                    : ExecuteCardEffectsRoutine(cardData, repeatCount);
                if (repeatCount > 0) yield return ExecutePresentedCardRoutine(cardData, effects);
                else yield return effects;
            }
            finally
            {
                if (resolvingCard == cardUI) resolvingCard = null;
                CurrentCardUse = previousUse;
                isResolvingEffects = previous;
            }

            // Effect execution also supports callers without a hand/presentation binding.
            if (handController == null) { settled = true; yield break; }
            if (!CanContinueEffects) yield break;
            yield return cardUI.CompleteUsedCardAnimation(handController.GetDiscardPilePoint(),
                continuous != null ? player.transform : null, continuous != null ? continuous.ExhaustsOnUse : exhausts);

            if (continuous == null)
            {
                if (exhausts) deckController.ExhaustCard(cardData, cardData.deckType);
                else deckController.DiscardCard(cardData, cardData.deckType);
            }
            settled = true;
            Destroy(cardUI.gameObject);
            if (currentState == BattleState.PlayerTurn) RefillHand(cardData.deckType);
        }
        finally
        {
            if (!settled && cardUI != null && cardUI.IsUsed)
            {
                // A suspended use still needs a destination when its owner is disabled.
                if (deckController != null && continuous == null)
                {
                    if (exhausts) deckController.ExhaustCard(cardData, cardData.deckType);
                    else deckController.DiscardCard(cardData, cardData.deckType);
                }
                Destroy(cardUI.gameObject);
            }
            activeCardUses = Mathf.Max(0, activeCardUses - 1);
        }
    }

    //private void DiscardPlayerHands()
    //{
    //    DiscardHand(CardDeckType.TypeDream, dreamCardHand);

    //    DiscardHand(CardDeckType.TypeNightmare, nightmareCardHand);
    //}

    private void DiscardHand(CardDeckType deckType, CardHandController handController)
    {
        if (handController == null)
            return;

        List<CardData> cards = handController.RemoveAllCards();

        foreach (CardData cardData in cards)
        {
            deckController.DiscardCard(cardData, deckType);
        }
    }

    private void ProcessTurnStartStatusEffects()
    {
        if (player != null) player.StatusEffects.ReduceRemainingTurns();
        if (target != null) target.StatusEffects.ReduceRemainingTurns();
        if (player != null) player.ContinuousCards.ReduceRemainingTurns();
        if (target != null) target.ContinuousCards.ReduceRemainingTurns();
    }

    private IEnumerator DiscardPlayerHands()
    {
        Coroutine dreamDiscard = StartCoroutine(
            dreamCardHand.DiscardAllCards(
                cardData =>
                {
                    deckController.DiscardCard(
                        cardData,
                        cardData.deckType
                    );
                }
            )
        );

        Coroutine nightmareDiscard = StartCoroutine(
            nightmareCardHand.DiscardAllCards(
                cardData =>
                {
                    deckController.DiscardCard(
                        cardData,
                        cardData.deckType
                    );
                }
            )
        );

        // 두 손패의 버림 처리가 모두 끝날 때까지 대기
        yield return dreamDiscard;
        yield return nightmareDiscard;
    }

    //public void EndPlayerTurn()
    //{
    //    if (currentState != BattleState.PlayerTurn)
    //    {
    //        Debug.Log("플레이어 턴이 아닙니다.");
    //        return;
    //    }

    //    ChangeState(BattleState.PlayerTurnEnd);

    //    Debug.Log("플레이어 턴 종료");

    //    CostSystem costSystem = player.GetCostSystem();

    //    if (costSystem != null)
    //    {
    //        costSystem.AddRemainingCostToGauge();
    //    }

    //    // 1. 현재 손패 전부 버리기
    //    DiscardPlayerHands();

    //    // 2. 플레이어 상태이상 처리

    //    // 3. 적 행동
    //    StartEnemyTurn();

    //    StartPlayerTurn();
    //}

    public void EndPlayerTurn()
    {
        if (CardInspectionUI.BlocksGameplayInput || DeckOverviewUI.BlocksBattleInput || SettingsUI.BlocksBattleInput || BlocksCardInteraction) return;
        EffectSequence.Start(this, EndPlayerTurnRoutine());
    }

    private IEnumerator EndPlayerTurnRoutine()
    {
        if (currentState != BattleState.PlayerTurn)
        {
            Debug.Log("플레이어 턴이 아닙니다.");
            yield break;
        }

        ChangeState(BattleState.PlayerTurnEnd);
        GameSfx.Play(SfxId.TurnEnd);

        while (activeCardUses > 0)
            yield return null;
        if (!CanContinueEffects) yield break;

        Debug.Log("플레이어 턴 종료");

        // 남은 코스트 처리
        CostSystem costSystem =
            player.GetCostSystem();

        if (costSystem != null)
        {
            costSystem.AddRemainingCostToGauge();
        }

        // =========================================
        // 1. 현재 손패 버리기
        // =========================================

        yield return StartCoroutine(
            DiscardPlayerHands()
        );

        // =========================================
        // 2. 적 턴
        // =========================================

        if (!CanContinueEffects) yield break;
        player.StatusEffects.ProcessPlayerTurnEnd(player);
        if (!CanContinueEffects) yield break;
        if (target != null) target.StatusEffects.ProcessPlayerTurnEnd(target);
        if (!CanContinueEffects) yield break;

        yield return StartEnemyTurn();
        if (!CanContinueEffects) yield break;

        // =========================================
        // 3. 플레이어 턴 시작
        // =========================================

        StartPlayerTurn();
    }

    private void StartPlayerTurn() => EffectSequence.Start(this, StartPlayerTurnRoutine());

    private IEnumerator StartPlayerTurnRoutine()
    {
        if (!CanContinueEffects) yield break;
        bool previousResolving = isResolvingEffects;
        isResolvingEffects = true;
        try
        {
            ResetOpeningForTurn();
            DelayedEffects.AdvanceTurn();
            ProcessTurnStartStatusEffects();
            if (!CanContinueEffects) yield break;

            ChangeState(BattleState.PlayerTurn);

            Debug.Log("플레이어 턴 시작");

            CostSystem costSystem = player.GetCostSystem();

            if (costSystem != null)
            {
                CostGaugeState state =
                costSystem.ConsumePendingState();

                ApplyCostGaugeState(state);

                costSystem.ResetForTurn();
            }

            player.ResetBlock();
            player.GetAmmoSystem()?.Load(RunRelicInventory.TurnStartAmmo);

            yield return player.ContinuousCards.ProcessTurnStartEffectsRoutine(this);
            if (target != null) yield return target.ContinuousCards.ProcessTurnStartEffectsRoutine(this);
            if (!CanContinueEffects) yield break;

            yield return DelayedEffects.ProcessDueEffectsRoutine(this);
            if (!CanContinueEffects) yield break;
            DrawCards(CardDeckType.TypeDream, dreamCardHand);
            DrawCards(CardDeckType.TypeNightmare, nightmareCardHand);
            playerTurnNumber++;
            if (turnBanner != null) yield return turnBanner.ShowPlayerTurn(playerTurnNumber);
            turnReadySoundPending = CanContinueEffects;
        }
        finally
        {
            isResolvingEffects = previousResolving;
        }
    }

    private void LateUpdate()
    {
        if (!turnReadySoundPending || !CanInspectCards || HandsAreMoving ||
            CardInspectionUI.BlocksGameplayInput || DeckOverviewUI.BlocksBattleInput || SettingsUI.BlocksBattleInput) return;
        turnReadySoundPending = false;
        GameSfx.Play(SfxId.PlayerTurnReady);
    }

    private void ChangeState(BattleState newState)
    {
        currentState = newState;
        if (newState != BattleState.PlayerTurn) turnReadySoundPending = false;
        OpeningChanged?.Invoke();

        Debug.Log($"Battle State : {currentState}");
    }

    private IEnumerator StartEnemyTurn()
    {
        if (!CanContinueEffects || currentState == BattleState.EnemyTurn) yield break;
        Debug.Log("적 턴 시작");

        bool previousResolving = isResolvingEffects;
        isResolvingEffects = true;
        try
        {
            if (turnBanner != null) yield return turnBanner.ShowEnemyTurn();
            if (!CanContinueEffects) yield break;

            while (CanContinueEffects && target.IsChangingPhase) yield return null;
            if (!CanContinueEffects) yield break;
            ChangeState(BattleState.EnemyTurn);
            target.ResetBlock();
            yield return target.EnemyTurnRoutine(this);
            while (CanContinueEffects && target.IsChangingPhase) yield return null;
            if (CanContinueEffects) EndEnemyTurn();
        }
        finally { isResolvingEffects = previousResolving; }
    }

    private void EndEnemyTurn()
    {
        ChangeState(BattleState.EnemyTurnEnd);

        Debug.Log("적 턴 종료");
    }

    private void ApplyCostGaugeState(CostGaugeState state)
    {
        switch (state)
        {
            case CostGaugeState.Dream:
                Debug.Log("Dream 상태 발동");
                // Dream 상태 효과
                break;

            case CostGaugeState.Nightmare:
                Debug.Log("Nightmare 상태 발동");
                // Nightmare 상태 효과
                break;

            case CostGaugeState.Twilight:
                Debug.Log("황혼 상태 발동");
                // 황혼 상태 효과
                break;
        }
    }
}
