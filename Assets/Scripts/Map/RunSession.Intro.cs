using System;
using UnityEngine;

public partial class RunSession
{
    internal RunIntroEventData IntroEvent => Progress == null ? null : checkpoint?.intro;

    internal bool SelectIntroChoice(RunIntroEventData expected, int index)
    {
        if (!IsCurrentIntro(expected, RunIntroStage.Choices)) return false;
        switch (index)
        {
            case 0:
                return CommitIntro(expected.WithStage(RunIntroStage.GoldResult),
                    () => RunGoldInventory.Add(RunIntroEventData.GoldReward), SfxId.GoldReceived);
            case 1:
                return CommitIntro(expected.WithStage(RunIntroStage.SupplyCards), null, SfxId.GeneralConfirm);
            case 2:
                return CommitIntroRisk(expected);
            default:
                return false;
        }
    }

    internal bool SelectIntroCard(RunIntroEventData expected, int index)
    {
        if (!IsCurrentIntro(expected, RunIntroStage.SupplyCards) ||
            index < 0 || index >= expected.supplyCards.Length) return false;

        CardData card = RunAssetCatalog.Load().Resolve<CardData>(expected.supplyCards[index]);
        return CommitIntro(null, () => AddIntroCard(card), SfxId.CardReceived);
    }

    internal bool FinishIntroResult(RunIntroEventData expected)
    {
        if (!IsCurrentIntro(expected, RunIntroStage.GoldResult) &&
            !IsCurrentIntro(expected, RunIntroStage.RiskResult)) return false;
        return CommitIntro(null, null, SfxId.None);
    }

    private bool IsCurrentIntro(RunIntroEventData expected, RunIntroStage stage) =>
        CanCommit && Progress.Phase == RunPhase.Map && expected != null &&
        ReferenceEquals(IntroEvent, expected) && expected.stage == stage;

    private bool CommitIntroRisk(RunIntroEventData expected)
    {
        var catalog = RunAssetCatalog.Load();
        bool rewardsConduit = expected.riskReward == RunIntroReward.Conduit;
        var conduit = rewardsConduit ? catalog.Resolve<ConduitData>(expected.riskAsset) : null;
        var card = rewardsConduit ? null : catalog.Resolve<CardData>(expected.riskAsset);
        int cost = expected.riskCost switch
        {
            RunIntroCost.MaxHealth => Math.Min(RunIntroEventData.MaxHealthCost, Progress.MaxHP - 1),
            RunIntroCost.AllGold => RunGoldInventory.Gold,
            _ => Math.Min(RunIntroEventData.DamageCost, Progress.CurrentHP - 1)
        };
        return CommitIntro(expected.WithStage(RunIntroStage.RiskResult, cost), () =>
        {
            if (expected.riskCost == RunIntroCost.MaxHealth)
            {
                int maximum = Progress.MaxHP - cost;
                Progress.CaptureHealth(Math.Min(Progress.CurrentHP, maximum), maximum);
            }
            else if (expected.riskCost == RunIntroCost.AllGold)
                RunGoldInventory.TrySpend(cost);
            else
                Progress.CaptureHealth(Progress.CurrentHP - cost, Progress.MaxHP);

            if (rewardsConduit)
            {
                if (!conduit.Acquire()) throw new InvalidOperationException("Could not acquire the introductory conduit.");
            }
            else AddIntroCard(card);
        }, rewardsConduit ? SfxId.ConduitReceived : SfxId.CardReceived);
    }

    private void AddIntroCard(CardData card)
    {
        if (!Progress.Definition.introEvent.AddCard(card))
            throw new InvalidOperationException("Could not acquire the introductory card.");
    }

    private bool CommitIntro(RunIntroEventData next, Action apply, SfxId sound)
    {
        RunAssetCatalog catalog = RunAssetCatalog.Load();
        RunInventoryData previous = apply != null ? RunSaveCodec.CaptureInventory(catalog) : null;
        int previousMaxHP = Progress.MaxHP;
        int previousHP = Progress.CurrentHP;
        bool committed;
        try
        {
            apply?.Invoke();
            committed = SaveCheckpointCore(null, "", next);
        }
        catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
        {
            committed = ReportSaveFailure(error.Message);
        }

        if (!committed && previous != null)
        {
            RunSaveCodec.RestoreInventory(previous, catalog);
            Progress.CaptureHealth(previousHP, previousMaxHP);
        }
        if (committed && sound != SfxId.None) GameSfx.Play(sound);
        if (committed) Publish();
        return committed;
    }
}
