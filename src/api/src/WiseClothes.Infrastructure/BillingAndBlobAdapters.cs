using System.Text;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Stripe;
using Stripe.Checkout;
using WiseClothes.Application;
using WiseClothes.Domain;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Azure Blob Storage adapter (production object storage). Keys mirror the
/// local adapter's folder/file layout; the container is created privately
/// on first use. Local development can point it at Azurite via
/// <c>UseDevelopmentStorage=true</c>.
/// </summary>
public sealed class AzureBlobObjectStorage : IObjectStorage
{
    private readonly BlobContainerClient _container;
    private readonly SemaphoreSlim _ensureLock = new SemaphoreSlim(1, 1);
    private bool _ensured;

    /// <summary>Creates the blob storage adapter.</summary>
    /// <param name="connectionString">Azure storage connection string.</param>
    /// <param name="containerName">Container name (created when missing).</param>
    public AzureBlobObjectStorage(string connectionString, string containerName)
    {
        BlobServiceClient service = new BlobServiceClient(connectionString);
        _container = service.GetBlobContainerClient(
            string.IsNullOrWhiteSpace(containerName) ? "wiseclothes" : containerName);
    }

    /// <summary>Saves content and returns the blob name as the storage key.</summary>
    /// <param name="folder">Logical folder.</param>
    /// <param name="fileName">File name inside the folder.</param>
    /// <param name="content">Content stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The blob name.</returns>
    public async Task<string> SaveAsync(
        string folder,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);
        string key = Sanitize(folder) + "/" + Sanitize(fileName);
        BlobClient blob = _container.GetBlobClient(key);
        await blob.UploadAsync(content, overwrite: true, cancellationToken).ConfigureAwait(false);
        return key;
    }

    /// <summary>Opens a blob for reading, or null when missing.</summary>
    /// <param name="key">Blob name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stream, or null when missing.</returns>
    public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            BlobClient blob = _container.GetBlobClient(key);
            return await blob.OpenReadAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    /// <summary>Deletes a blob when present.</summary>
    /// <param name="key">Blob name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        await _container.GetBlobClient(key).DeleteIfExistsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureContainerAsync(CancellationToken cancellationToken)
    {
        if (_ensured)
        {
            return;
        }

        await _ensureLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_ensured)
            {
                await _container.CreateIfNotExistsAsync(
                    PublicAccessType.None,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
                _ensured = true;
            }
        }
        finally
        {
            _ensureLock.Release();
        }
    }

    private static string Sanitize(string value)
    {
        StringBuilder builder = new StringBuilder();
        foreach (char c in value.Replace('\\', '/'))
        {
            builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == '/' ? c : '_');
        }

        return builder.ToString().Trim('/');
    }
}

/// <summary>
/// Stripe billing adapter: hosted Checkout Sessions (subscription mode)
/// for Premium, plus webhook signature verification and event mapping.
/// Entitlement decisions live in Application's BillingService; this
/// adapter only talks to Stripe and translates its payloads.
/// </summary>
public sealed class StripeBillingProvider : IBillingProvider
{
    private readonly string _secretKey;
    private readonly string _webhookSecret;
    private readonly string _priceId;

    /// <summary>Creates the Stripe adapter (values may be empty in dev).</summary>
    /// <param name="secretKey">Stripe secret key (sk_...).</param>
    /// <param name="webhookSecret">Webhook signing secret (whsec_...).</param>
    /// <param name="priceId">Premium subscription price id (price_...).</param>
    public StripeBillingProvider(string secretKey, string webhookSecret, string priceId)
    {
        _secretKey = secretKey ?? string.Empty;
        _webhookSecret = webhookSecret ?? string.Empty;
        _priceId = priceId ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(_secretKey))
        {
            StripeConfiguration.ApiKey = _secretKey;
        }
    }

    /// <summary>Gets whether checkout creation is configured.</summary>
    public bool IsCheckoutConfigured =>
        !string.IsNullOrWhiteSpace(_secretKey) && !string.IsNullOrWhiteSpace(_priceId);

    /// <summary>Gets whether webhook verification is configured.</summary>
    public bool IsWebhookConfigured => !string.IsNullOrWhiteSpace(_webhookSecret);

    /// <summary>Creates a hosted Checkout Session for the Premium subscription.</summary>
    /// <param name="user">The subscribing user.</param>
    /// <param name="successUrl">Redirect URL after payment.</param>
    /// <param name="cancelUrl">Redirect URL on cancellation.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The session URL and id.</returns>
    public async Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
        User user,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default)
    {
        if (!IsCheckoutConfigured)
        {
            throw new AppException(
                ErrorCodes.BillingNotConfigured,
                501,
                "Stripe checkout is not configured (set Stripe:SecretKey and Stripe:PriceId).");
        }

        SessionCreateOptions options = new SessionCreateOptions
        {
            Mode = "subscription",
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            ClientReferenceId = user.Id.ToString("D"),
            CustomerEmail = string.IsNullOrWhiteSpace(user.StripeCustomerId) ? user.Email : null,
            Customer = string.IsNullOrWhiteSpace(user.StripeCustomerId) ? null : user.StripeCustomerId,
            LineItems = new List<SessionLineItemOptions>
            {
                new SessionLineItemOptions { Price = _priceId, Quantity = 1 },
            },
            Metadata = new Dictionary<string, string> { ["userId"] = user.Id.ToString("D") },
        };
        SessionService service = new SessionService();
        Session session = await service.CreateAsync(options, cancellationToken: cancellationToken).ConfigureAwait(false);
        return new CheckoutSessionResult(session.Url ?? string.Empty, session.Id);
    }

    /// <summary>Verifies the webhook signature and maps the Stripe event.</summary>
    /// <param name="payloadJson">Raw request body.</param>
    /// <param name="signatureHeader">Stripe-Signature header value.</param>
    /// <returns>The mapped provider-neutral event.</returns>
    public BillingWebhookEvent ConstructEvent(string payloadJson, string signatureHeader)
    {
        if (!IsWebhookConfigured)
        {
            throw new AppException(
                ErrorCodes.BillingNotConfigured,
                501,
                "Stripe webhook is not configured (set Stripe:WebhookSecret).");
        }

        Event stripeEvent;
        try
        {
            // Signature verification is the security gate; do not reject
            // events whose api_version differs from this SDK build.
            stripeEvent = EventUtility.ConstructEvent(
                payloadJson,
                signatureHeader,
                _webhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (Exception ex) when (ex is StripeException or System.Text.Json.JsonException)
        {
            throw new AppException(
                ErrorCodes.BillingInvalidSignature,
                400,
                "Stripe webhook signature verification failed.");
        }

        return Map(stripeEvent);
    }

    /// <summary>Gets the current period end of a subscription.</summary>
    /// <param name="subscriptionId">Subscription id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Period end (UTC), or null when unavailable.</returns>
    public async Task<DateTimeOffset?> GetSubscriptionPeriodEndAsync(
        string subscriptionId,
        CancellationToken cancellationToken = default)
    {
        if (!IsCheckoutConfigured)
        {
            return null;
        }

        SubscriptionService service = new SubscriptionService();
        Subscription subscription = await service.GetAsync(subscriptionId, cancellationToken: cancellationToken).ConfigureAwait(false);
        return ToUtc(PeriodEndOf(subscription));
    }

    private static BillingWebhookEvent Map(Event stripeEvent)
    {
        string type = stripeEvent.Type ?? string.Empty;
        if (string.Equals(type, "checkout.session.completed", StringComparison.Ordinal))
        {
            Session? session = stripeEvent.Data.Object as Session;
            string? userId = session?.ClientReferenceId;
            if (string.IsNullOrWhiteSpace(userId) && session?.Metadata is not null)
            {
                if (session.Metadata.TryGetValue("userId", out string? fromMetadata))
                {
                    userId = fromMetadata;
                }
            }

            return new BillingWebhookEvent(
                BillingEventKind.CheckoutCompleted,
                userId,
                session?.CustomerId,
                session?.SubscriptionId,
                null);
        }

        if (string.Equals(type, "customer.subscription.created", StringComparison.Ordinal)
            || string.Equals(type, "customer.subscription.updated", StringComparison.Ordinal)
            || string.Equals(type, "customer.subscription.deleted", StringComparison.Ordinal))
        {
            Subscription? subscription = stripeEvent.Data.Object as Subscription;
            bool ended = string.Equals(type, "customer.subscription.deleted", StringComparison.Ordinal)
                || IsEndedStatus(subscription?.Status);
            return new BillingWebhookEvent(
                ended ? BillingEventKind.SubscriptionEnded : BillingEventKind.SubscriptionActive,
                null,
                subscription?.CustomerId,
                subscription?.Id,
                ToUtc(PeriodEndOf(subscription)));
        }

        return new BillingWebhookEvent(BillingEventKind.Ignored, null, null, null, null);
    }

    private static DateTime? PeriodEndOf(Subscription? subscription)
    {
        SubscriptionItem? item = subscription?.Items?.Data?.FirstOrDefault();
        return item?.CurrentPeriodEnd;
    }

    private static bool IsEndedStatus(string? status) =>
        string.Equals(status, "canceled", StringComparison.OrdinalIgnoreCase)
        || string.Equals(status, "unpaid", StringComparison.OrdinalIgnoreCase)
        || string.Equals(status, "incomplete_expired", StringComparison.OrdinalIgnoreCase);

    private static DateTimeOffset? ToUtc(DateTime? value)
    {
        if (value is null)
        {
            return null;
        }

        DateTime utc = value.Value.Kind == DateTimeKind.Utc
            ? value.Value
            : value.Value.ToUniversalTime();
        return new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
    }
}
