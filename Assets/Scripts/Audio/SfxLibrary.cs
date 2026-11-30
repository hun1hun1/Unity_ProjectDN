using System;
using UnityEngine;

public enum SfxId
{
    None = 0,
    TitleButtonHover = 1,
    TitleButtonClick = 2,
    SettingsButtonHover = 3,
    SettingsButtonClick = 4,
    SoldierFire = 5,
    BlockImpact = 6,
    BlockBreak = 7,
    TurnEnd = 8,
    DeckButtonHover = 9,
    DeckButtonClick = 10,
    OptionsButtonHover = 11,
    OptionsButtonClick = 12,
    CardHover = 13,
    MapChoiceHover = 14,
    CardUseConfirm = 15,
    WardAbsorb = 16,
    AmmoReload = 17,
    GatekeeperOpen = 18,
    BellCharge = 19,
    BellStrike = 20,
    HourglassCharge = 21,
    HourglassBurst = 22,
    CostInsufficient = 23,
    AmmoInsufficient = 24,
    GoldInsufficient = 25,
    SaveFail = 26,
    RestoreFail = 27,
    PlayerTurnReady = 28,
    Heal = 29,
    BlockGain = 30,
    BuffApplied = 31,
    DebuffApplied = 32,
    ThornsRetaliate = 33,
    BurnDamage = 34,
    CostCharge = 35,
    AmmoCapacity = 36,
    DelayScheduled = 37,
    Victory = 38,
    Defeat = 39,
    BossVictory = 40,
    RunComplete = 41,
    GoldReceived = 42,
    CardReceived = 43,
    ConduitReceived = 44,
    GoldSpent = 45,
    CardRemoved = 46,
    CardUpgraded = 47,
    CardPickUp = 48,
    CardReturn = 49,
    CardDraw = 50,
    CardDiscard = 51,
    DeckShuffle = 52,
    CardAbsorb = 53,
    CardExhaust = 54,
    RapidFireAccent = 55,
    SniperAccent = 56,
    HeavyImpact = 57,
    MeleeSwing = 58,
    NeedleImpact = 59,
    LiquidImpact = 60,
    AxeImpact = 61,
    PaperClothDefeat = 62,
    MetalDefeat = 63,
    GatekeeperClosedDefeat = 64,
    GatekeeperOpenDefeat = 65,
    RouteProgress = 66,
    UnknownReveal = 67,
    ConduitFound = 68,
    FogTransition = 69,
    UiSelection = 70,
    GeneralConfirm = 71,
    PanelOpen = 72,
    PanelClose = 73,
    UiBack = 74,
    GenericUiClick = 75,
    GenericUiHover = 76,
    GatekeeperEntrance = 77,
    BrokenBellRing = 78,
}

public sealed class SfxLibrary : ScriptableObject
{
    [Serializable]
    private struct Entry
    {
        public SfxId id;
        public AudioClip clip;
    }

    [SerializeField] private Entry[] entries = Array.Empty<Entry>();

    public AudioClip GetClip(SfxId id)
    {
        if (id == SfxId.None) return null;

        foreach (Entry entry in entries)
        {
            if (entry.id == id) return entry.clip;
        }

        return null;
    }
}
