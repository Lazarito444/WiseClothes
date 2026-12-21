using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Billing provider port (Stripe in Infrastructure). Entitlements stay
/// server-side: the webhook is the source of truth for Premium state.
/// </summary>
public interface IBillingProvider
{
    /// <summary>Gets whether checkout creation is configured.</summary>
    bool IsCheckoutConfigured { get; }

    /// <summary>Gets whether webhook verification is configured.</summary>
    bool IsWebhookConfigured { get; }

    /// <summary>Creates a hosted checkout session for Premium.</summary>
    /// <param name="user">The subscribing user.</param>
    /// <param name="successUrl">Redirect URL after payment.</param>
    /// <param name="cancelUrl">Redirect URL on cancellation.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The checkout session URL and id.</returns>
    Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
        User user,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default);

    /// <summary>Verifies a webhook signature and maps the event.</summary>
    /// <param name="payloadJson">Raw request body.</param>
    /// <param name="signatureHeader">Provider signature header.</param>
    /// <returns>The mapped event.</returns>
    BillingWebhookEvent ConstructEvent(string payloadJson, string signatureHeader);

    /// <summary>Gets the current period end of a subscription.</summary>
    /// <param name="subscriptionId">Subscription id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Period end (UTC), or null when unavailable.</returns>
    Task<DateTimeOffset?> GetSubscriptionPeriodEndAsync(
        string subscriptionId,
        CancellationToken cancellationToken = default);
}
