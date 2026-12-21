using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Applies billing webhook events to server-side entitlements. Stripe is
/// the source of truth: checkout completion and active subscription events
/// grant Premium until the paid period ends; ended/deleted subscriptions
/// revoke it. The Development-only manual activation stays separate.
/// </summary>
public sealed class BillingService
{
    private readonly IAppDbContext _db;
    private readonly IBillingProvider _billing;

    /// <summary>Creates the billing service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="billing">Billing provider port.</param>
    public BillingService(IAppDbContext db, IBillingProvider billing)
    {
        _db = db;
        _billing = billing;
    }

    /// <summary>Creates a checkout session for a user.</summary>
    /// <param name="user">The subscribing user.</param>
    /// <param name="successUrl">Redirect URL after payment.</param>
    /// <param name="cancelUrl">Redirect URL on cancellation.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The checkout session (redirect the client to its URL).</returns>
    public Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
        User user,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default) =>
        _billing.CreateCheckoutSessionAsync(user, successUrl, cancelUrl, cancellationToken);

    /// <summary>
    /// Verifies and applies one webhook delivery. Unknown event types are
    /// acknowledged as <see cref="BillingEventKind.Ignored"/> so the
    /// provider stops retrying; bad signatures throw a 400 AppException.
    /// </summary>
    /// <param name="payloadJson">Raw webhook body.</param>
    /// <param name="signatureHeader">Provider signature header.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mapped event kind that was applied.</returns>
    public async Task<BillingEventKind> HandleWebhookAsync(
        string payloadJson,
        string signatureHeader,
        CancellationToken cancellationToken = default)
    {
        BillingWebhookEvent billingEvent = _billing.ConstructEvent(payloadJson, signatureHeader);
        if (billingEvent.Kind == BillingEventKind.Ignored)
        {
            return billingEvent.Kind;
        }

        User? user = await FindUserAsync(billingEvent, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            // Not ours (or user already deleted): acknowledge without changes.
            return billingEvent.Kind;
        }

        if (!string.IsNullOrWhiteSpace(billingEvent.CustomerId))
        {
            user.StripeCustomerId = billingEvent.CustomerId;
        }

        if (!string.IsNullOrWhiteSpace(billingEvent.SubscriptionId))
        {
            user.StripeSubscriptionId = billingEvent.SubscriptionId;
        }

        if (billingEvent.Kind == BillingEventKind.SubscriptionEnded)
        {
            user.SubscriptionTier = SubscriptionTier.Free;
            user.PremiumExpiresAtUtc = null;
        }
        else
        {
            DateTimeOffset? expiry = billingEvent.ExpiresAtUtc;
            if (expiry is null && !string.IsNullOrWhiteSpace(billingEvent.SubscriptionId))
            {
                expiry = await _billing
                    .GetSubscriptionPeriodEndAsync(billingEvent.SubscriptionId, cancellationToken)
                    .ConfigureAwait(false);
            }

            user.SubscriptionTier = SubscriptionTier.Premium;
            user.PremiumExpiresAtUtc = expiry;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return billingEvent.Kind;
    }

    private async Task<User?> FindUserAsync(BillingWebhookEvent billingEvent, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(billingEvent.UserId)
            && Guid.TryParse(billingEvent.UserId, out Guid userId))
        {
            User? byId = await _db.Users
                .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken)
                .ConfigureAwait(false);
            if (byId is not null)
            {
                return byId;
            }
        }

        if (!string.IsNullOrWhiteSpace(billingEvent.SubscriptionId))
        {
            User? bySubscription = await _db.Users
                .FirstOrDefaultAsync(
                    u => u.StripeSubscriptionId == billingEvent.SubscriptionId && !u.IsDeleted,
                    cancellationToken)
                .ConfigureAwait(false);
            if (bySubscription is not null)
            {
                return bySubscription;
            }
        }

        if (!string.IsNullOrWhiteSpace(billingEvent.CustomerId))
        {
            return await _db.Users
                .FirstOrDefaultAsync(
                    u => u.StripeCustomerId == billingEvent.CustomerId && !u.IsDeleted,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return null;
    }
}
