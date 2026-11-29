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
