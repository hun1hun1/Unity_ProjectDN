using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

internal enum RunIntroStage { None, Choices, SupplyCards, GoldResult, RiskResult }
internal enum RunIntroReward { DreamCard, NightmareCard, Conduit }
internal enum RunIntroCost { MaxHealth, AllGold, Damage }

[Serializable]
public sealed class RunIntroEventData
{
    internal const int GoldReward = 50;
    internal const int MaxHealthCost = 5;
    internal const int DamageCost = 20;

    [SerializeField] internal RunIntroStage stage;
    [SerializeField] internal string[] supplyCards;
    [SerializeField] internal RunIntroReward riskReward;
    [SerializeField] internal RunIntroCost riskCost;
    [SerializeField] internal string riskAsset;
    [SerializeField] internal int paidCost;

    internal RunIntroEventData WithStage(RunIntroStage next, int paid = 0)
    {
        var copy = (RunIntroEventData)MemberwiseClone();
        copy.stage = next;
        copy.paidCost = paid;
        return copy;
    }

    internal void Validate(RunProgress progress, RunAssetCatalog catalog)
    {
        if (progress.Definition.introEvent == null || progress.Phase != RunPhase.Map ||
            progress.FloorIndex != 0 || progress.NodeIndex != 0 ||
            stage < RunIntroStage.Choices || stage > RunIntroStage.RiskResult ||
            !Enum.IsDefined(typeof(RunIntroCost), riskCost) ||
            !Enum.IsDefined(typeof(RunIntroReward), riskReward) ||
            supplyCards == null || supplyCards.Length < 2 || supplyCards.Length > 3 ||
            supplyCards.Distinct().Count() != supplyCards.Length ||
            (stage != RunIntroStage.RiskResult && paidCost != 0) || paidCost < 0)
            throw new InvalidOperationException("Invalid introductory event checkpoint.");

        CardDeckType supplyDeck = supplyCards.Length == 3 ? CardDeckType.TypeDream : CardDeckType.TypeNightmare;
        foreach (string id in supplyCards)
            ValidateCard(catalog.Resolve<CardData>(id), supplyDeck, CardRarity.Common);

        if (riskReward == RunIntroReward.Conduit)
        {
            ConduitData conduit = catalog.Resolve<ConduitData>(riskAsset);
            if (conduit == null || conduit.Rarity != ConduitRarity.Uncommon || !conduit.HasEffect)
                throw new InvalidOperationException("Invalid introductory conduit.");
        }
        else ValidateCard(catalog.Resolve<CardData>(riskAsset),
            riskReward == RunIntroReward.DreamCard ? CardDeckType.TypeDream : CardDeckType.TypeNightmare,
            CardRarity.Uncommon);
    }

    private static void ValidateCard(CardData card, CardDeckType deck, CardRarity rarity)
    {
        if (card == null || card.deckType != deck || card.rarity != rarity)
            throw new InvalidOperationException("Invalid introductory card.");
    }
}

[CreateAssetMenu(menuName = "Map/Run Intro Event")]
public sealed class RunIntroEventDefinition : ScriptableObject
{
    [SerializeField] private CardRewardPoolCatalog rewardPools;
    [SerializeField] private CardDatabase startingDream;
    [SerializeField] private CardDatabase startingNightmare;
    [SerializeField] private CardData[] uncommonNightmareFallback = Array.Empty<CardData>();
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite illustration;
    [SerializeField] private Sprite choiceButton;
    [SerializeField] private Sprite panelFrame;
    [SerializeField] private Sprite continueButton;
    [SerializeField] private DeckCardUI cardView;

    internal TMP_FontAsset Font => font;
    internal Sprite Illustration => illustration;
    internal Sprite ChoiceButton => choiceButton;
    internal Sprite PanelFrame => panelFrame;
    internal Sprite ContinueButton => continueButton;
    internal DeckCardUI CardView => cardView;

    internal bool AddCard(CardData card) => RunDeckInventory.TryAddCard(startingDream, startingNightmare, card);

    internal RunIntroEventData Generate(RunProgress progress, ConduitData startingConduit, RunAssetCatalog catalog)
    {
        if (rewardPools == null || startingDream == null || startingNightmare == null || font == null || illustration == null ||
            choiceButton == null || panelFrame == null || continueButton == null || cardView == null)
            throw new InvalidOperationException("The introductory event has missing asset references.");

        const CardDeckType dream = CardDeckType.TypeDream;
        const CardDeckType nightmare = CardDeckType.TypeNightmare;
        var commonDream = Cards(dream, CardRarity.Common);
        var commonNightmare = Cards(nightmare, CardRarity.Common);
        var uncommonDream = Cards(dream, CardRarity.Uncommon);
        var uncommonNightmare = Cards(nightmare, CardRarity.Uncommon);
        if (commonNightmare.Count < 2)
            AddMatching(commonNightmare, startingNightmare.GetAllCards(), nightmare, CardRarity.Common);
        if (uncommonNightmare.Count == 0)
            AddMatching(uncommonNightmare, uncommonNightmareFallback, nightmare, CardRarity.Uncommon);
        var conduits = progress.Definition.floors[0].uncommonConduitRewards?.conduits
            ?.Where(c => c != null && c != startingConduit && c.HasEffect && c.Rarity == ConduitRarity.Uncommon)
            .Distinct().ToArray();
        if (commonDream.Count < 3 || commonNightmare.Count < 2 || uncommonDream.Count == 0 ||
            uncommonNightmare.Count == 0 || conduits == null || conduits.Length == 0)
            throw new InvalidOperationException("The introductory event has insufficient reward candidates.");

        var random = new System.Random(progress.Seed ^ 0x04A3CE79);
        bool dreamSupplies = random.Next(2) == 0;
        var riskReward = (RunIntroReward)random.Next(3);
        var riskCost = (RunIntroCost)random.Next(3);
        var supplyPool = dreamSupplies ? commonDream : commonNightmare;
        var offers = new string[dreamSupplies ? 3 : 2];
        for (int i = 0; i < offers.Length; i++)
        {
            int index = random.Next(supplyPool.Count);
            offers[i] = catalog.Key(supplyPool[index]);
            supplyPool.RemoveAt(index);
        }

        ScriptableObject riskAsset = riskReward switch
        {
            RunIntroReward.DreamCard => uncommonDream[random.Next(uncommonDream.Count)],
            RunIntroReward.NightmareCard => uncommonNightmare[random.Next(uncommonNightmare.Count)],
            _ => conduits[random.Next(conduits.Length)]
        };
        return new RunIntroEventData
        {
            stage = RunIntroStage.Choices,
            supplyCards = offers,
            riskReward = riskReward,
            riskCost = riskCost,
            riskAsset = catalog.Key(riskAsset)
        };
    }

    private List<CardData> Cards(CardDeckType deck, CardRarity rarity)
    {
        var result = new List<CardData>();
        foreach (CardRewardPool pool in rewardPools.Pools)
            if (pool != null && pool.rarity == rarity)
                pool.AddCandidates(deck, result);
        return result;
    }

    private static void AddMatching(List<CardData> target, IEnumerable<CardData> candidates,
        CardDeckType deck, CardRarity rarity)
    {
        foreach (CardData card in candidates)
            if (card != null && card.deckType == deck && card.rarity == rarity && !target.Contains(card))
                target.Add(card);
    }
}
