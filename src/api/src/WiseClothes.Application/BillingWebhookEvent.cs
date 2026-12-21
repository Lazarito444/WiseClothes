
namespace WiseClothes.Application;

/// <summary>
/// Provider-neutral billing webhook event mapped by the billing adapter.
/// </summary>
/// <param name="Kind">Mapped event kind.</param>
/// <param name="UserId">User id from checkout metadata, if present.</param>
/// <param name="CustomerId">Billing customer id (cus_...).</param>
/// <param name="SubscriptionId">Billing subscription id (sub_...).</param>
/// <param name="ExpiresAtUtc">Current paid period end, if known.</param>
public sealed record BillingWebhookEvent(
    BillingEventKind Kind,
    string? UserId,
    string? CustomerId,
    string? SubscriptionId,
    DateTimeOffset? ExpiresAtUtc);
