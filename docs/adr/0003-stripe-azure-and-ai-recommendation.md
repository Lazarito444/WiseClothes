# ADR-0003: Stripe billing, Azure Blob storage, AI/weather recommendations

- Status: Accepted
- Date: 2026-12-21
- Supersedes the storage and billing parts of ADR-0002.

## Context

ADR-0002 shipped interim defaults (local-disk storage, DB polling, heuristic
AI, dev-only Premium activation) so v1 could run with zero vendor accounts.
Provider decisions are now made: **Stripe** for billing and **Azure Blob
Storage** for objects. AI tagging/cutout and weather still need a production
choice; this ADR records the recommendation and rationale.

## Decision

### Billing — Stripe (implemented)

- Premium is a **Stripe subscription** sold through hosted Checkout
  (`POST /api/v1/me/entitlement/checkout` creates the session;
  `POST /billing/webhook` is the source of truth for entitlements).
- `StripeBillingProvider` (Infrastructure, Stripe.net SDK) verifies webhook
  signatures (tolerating api-version skew between the account and the SDK),
  maps `checkout.session.completed` / `customer.subscription.*` events, and
  `BillingService` (Application) applies them to the server-side entitlement
  (`SubscriptionTier`, `PremiumExpiresAtUtc`, Stripe ids on the user).
- Config: `Stripe:SecretKey`, `Stripe:WebhookSecret`, `Stripe:PriceId`,
  `Stripe:SuccessUrl`, `Stripe:CancelUrl` (env: `Stripe__*`). Unconfigured
  environments return `501 billing_not_configured`; the Development-only
  activation endpoint remains for local testing and must stay disabled
  outside Development.
- Webhook events to subscribe to: `checkout.session.completed`,
  `customer.subscription.created`, `customer.subscription.updated`,
  `customer.subscription.deleted`. Point them at
  `https://<api-host>/billing/webhook`.

### Storage — Azure Blob Storage (implemented)

- `AzureBlobObjectStorage` (Infrastructure, Azure.Storage.Blobs) sits
  behind `IObjectStorage`; select with `Storage:Provider=AzureBlob` plus
  `Storage:AzureConnectionString` / `Storage:AzureContainerName`.
  The container is private and auto-created; keys mirror the local layout
  (`<userId>/<itemId>/<role>.ext`).
- Local development: Azurite. Either the compose profile
  (`docker compose --profile azure up azurite`) or
  `UseDevelopmentStorage=true` (the Development default connection string).
  Verified against Azurite end-to-end (scan upload → tag → cutout served).
- `Storage:Provider=Local` (default) keeps the filesystem adapter for
  offline dev and tests.

### AI tagging/cutout — recommendation: Azure AI Vision

**Recommended: Azure AI Vision Image Analysis** (one Azure resource, same
account as Blob) because a single service covers both needs behind our
existing `IAiTaggingService` port:

- **Tags:** object/tag detection mapped onto our garment taxonomy
  (shirt→Top, pants→Bottom, shoes→Footwear, dress→Dress...), with our own
  dominant-color estimate from pixels (Vision tags carry no reliable color).
- **Cutout:** Vision's background-removal mode produces the transparent PNG
  the community feed needs, replacing the flood-fill heuristic.

Alternatives considered: Google Cloud Vision (similar tagging, but a second
cloud + separate cutout product), Clarifai (strong general models, another
vendor/API key), self-hosted Fashionpedia/YOLO (best garment accuracy
long-term, but hosting/training cost now). The heuristic adapter remains
the no-key default; the Azure adapter is the next implementation step once
an AI Vision endpoint/key exists — the port, meter rules (retakes free),
and confirm/correct UX do not change.

### Weather — recommendation: keep Open-Meteo

Open-Meteo (already implemented and verified live) is free with no API key,
covers the Americas launch cities, and offers the forecast fields we
snapshot. Alternatives (WeatherAPI.com free tier, Tomorrow.io) add a key
and cost without a feature we need at beta scale. The stub fallback covers
offline development. Revisit only if forecast accuracy complaints arise in
beta; the swap is one `IWeatherProvider` adapter.

## Consequences

- [+] Billing and storage are production-shaped and testable today
  (signature-verified webhook tests, Azurite E2E).
- [+] One cloud (Azure) for storage + recommended AI simplifies ops/secrets.
- [-] Stripe requires dashboard setup (product/price, webhook endpoint,
  restricted key for production) before checkout works live.
- [-] Azure AI Vision garment accuracy is unproven for our taxonomy; the
  mandatory confirm/correct step absorbs errors, and a specialized model
  can replace the adapter later without API changes.
