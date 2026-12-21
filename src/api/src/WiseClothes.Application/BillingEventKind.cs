
namespace WiseClothes.Application;

/// <summary>Kinds of billing webhook events the app reacts to.</summary>
public enum BillingEventKind
{
    /// <summary>Checkout completed (subscription mode).</summary>
    CheckoutCompleted,

    /// <summary>Subscription became active/trialing or was renewed.</summary>
    SubscriptionActive,

    /// <summary>Subscription ended, was deleted, or stopped paying.</summary>
    SubscriptionEnded,

    /// <summary>Any other event (acknowledged and ignored).</summary>
    Ignored,
}
