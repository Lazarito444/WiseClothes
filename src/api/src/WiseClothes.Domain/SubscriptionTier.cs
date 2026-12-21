namespace WiseClothes.Domain;

/// <summary>Subscription tier. Premium is validated and stored server-side.</summary>
public enum SubscriptionTier
{
    /// <summary>Free tier (10 generated outfits per week).</summary>
    Free,

    /// <summary>Premium tier (unlimited generated outfits).</summary>
    Premium,
}
