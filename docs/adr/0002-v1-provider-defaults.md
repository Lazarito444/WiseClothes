# ADR-0002: v1 provider defaults behind ports

- Status: Accepted (interim defaults for the v1 build; each is replaceable
  behind its Application port without touching Domain/Application logic).
  Storage and billing were superseded by ADR-0003 (Azure Blob, Stripe).
- Date: 2026-12-21

## Context

ADR-0001 left AI tagging/cutout, weather, auth, hosting, object storage, and
queue technology undecided. The full v1 feature set is being built now, so
concrete defaults are needed. Every default sits behind an Application port
(`IAiTaggingService`, `IWeatherProvider`, `IObjectStorage`,
`IScanJobQueue` semantics via the database) so a production vendor can be
swapped by adding one Infrastructure adapter plus a DI registration.

## Decision

- **Database:** PostgreSQL 17 locally via `infra/docker-compose.yml`
  (EF Core + Npgsql). Tests run against SQLite via the
  `Database:Provider=Sqlite` switch so CI needs no Docker.
- **Object storage:** local filesystem adapter (`LocalObjectStorage`,
  root from `Storage:RootPath`, default `data/uploads` next to the API
  working directory). An S3 adapter can replace it behind `IObjectStorage`.
  Image decode/resize/cutout uses SkiaSharp (permissive license); an earlier
  ImageSharp choice was dropped because ImageSharp 4.x requires a paid
  SPLA license for Release builds.
- **Queue:** scan jobs are PostgreSQL rows (`ScanJobs` table) polled by a
  `ScanProcessingHostedService`. The API hosts it (single-process dev) and
  the standalone Worker hosts the same service. No Redis/broker in v1.
- **AI tagging/cutout:** heuristic adapter (`HeuristicAiTaggingService`,
  SkiaSharp): validates/decodes the image, rejects blurry/tiny/corrupt
  photos as `needs_retake` (free, uncounted), estimates dominant color,
  pattern, season, and occasion, and produces a transparent-background
  cutout by flooding the corner background color. Low-confidence fields are
  always shown for the user to confirm/correct. A real ML provider replaces
  this adapter behind `IAiTaggingService`.
- **Outfit generation:** deterministic rule-based generator in Application
  (slot logic by weather/occasion, season/color scoring). Metered per
  outfit shown. Replaceable behind `IOutfitGenerator` when an AI provider
  is chosen.
- **Weather:** Open-Meteo (no API key) behind `IWeatherProvider`, with a
  deterministic stub fallback when the provider is unreachable in dev.
  Cities are a static Americas catalog in Domain (`WeatherCities`); the
  user picks a city, never GPS. Forecasts are snapshotted onto calendar
  entries.
- **Auth:** email + password, BCrypt (cost 12), short-lived JWT access
  tokens (15 min) with rotating hashed refresh tokens. Invite codes gate
  registration only when `Auth:RequireInviteCode=true` (the community
  invite beta); default false for development.
- **Billing:** entitlements live on the user record and are enforced
  server-side. A real payment webhook is pending a provider decision;
  in Development only, `POST /api/v1/me/entitlement/activate` grants a
  30-day Premium pass (`Billing:DevActivationEnabled`, default true in
  Development, false otherwise).

## Consequences

- [+] The whole v1 scope runs locally today with zero external accounts/keys.
- [+] Every undecided vendor swaps behind a port; Domain/Application stay clean.
- [-] Heuristic AI tags are approximate by design; the confirm/correct flow
  is mandatory product surface, not a nicety.
- [-] DB polling adds up to ~2s scan latency; fine at beta scale.
