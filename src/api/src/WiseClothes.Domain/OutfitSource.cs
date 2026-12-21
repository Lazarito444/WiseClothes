namespace WiseClothes.Domain;

/// <summary>Where an outfit came from.</summary>
public enum OutfitSource
{
    /// <summary>Produced by the outfit generator (metered per outfit shown).</summary>
    AiGenerated,

    /// <summary>Assembled manually in the outfit builder (free).</summary>
    Manual,

    /// <summary>Recreated from a community outfit using the user's own closet.</summary>
    CommunityRecreated,
}
