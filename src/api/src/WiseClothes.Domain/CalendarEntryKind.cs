namespace WiseClothes.Domain;

/// <summary>Whether a calendar entry is a plan or a worn outfit log.</summary>
public enum CalendarEntryKind
{
    /// <summary>Planned for that day.</summary>
    Planned,

    /// <summary>Actually worn that day.</summary>
    Worn,
}
