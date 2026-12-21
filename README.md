# WiseClothes

Digital AI wardrobe: scan clothes, build a digital closet, generate outfits,
plan/log them in an in-app calendar, and publish to a community feed.
See `AGENTS.md` for product scope, monetization meters, and domain rules.
See `docs/adr/0001-monorepo-layout.md` for the repo/architecture decision.

## Layout

| Path | What |
| --- | --- |
| `src/api` | .NET 11 modular monolith (`src`: Api, Application, Domain, Infrastructure, Worker; `tests`: UnitTests, IntegrationTests, ArchitectureTests) |
| `src/web` | Angular 22.3 web app (closet, outfits, calendar, community, profile) |
| `src/mobile` | Flutter 3.50.1 app (Android + iOS), same five sections |
| `contracts` | Committed OpenAPI snapshot (`openapi.json`, exported from the running API) |
| `infra` | Local PostgreSQL via `docker-compose.yml` |

Status: the full v1 feature set is implemented — auth with rotating refresh
tokens, scan & digital closet (async heuristic AI tagging/cutout behind a
port, confirm/correct flow), metered outfit generation + manual builder +
swaps, in-app calendar with weather snapshots, weather from Open-Meteo
(stub fallback), community publish/like/save/recreate, server-side meters
and Premium entitlements, en-US/es/pt-BR in both clients. See ADR-0002 for
the interim provider defaults (local storage, DB-polling queue, SkiaSharp
heuristic AI) and their swap points.

## Run locally

```powershell
# 1. Database (Postgres 17 on :5432, db/user/password: wiseclothes)
docker compose -f infra/docker-compose.yml up -d

# 2. API on http://127.0.0.1:5199 (Development applies EF migrations,
#    hosts the scan processor, and enables the dev seed + Premium activation)
dotnet run --project src/api/src/WiseClothes.Api --urls http://127.0.0.1:5199

# 3. Optional: seed the demo account (demo@wiseclothes.dev / Demo123!)
curl.exe -X POST http://127.0.0.1:5199/dev/seed

# 4. Web on http://localhost:4200 (Node ^24.15.0; see Prerequisites)
cd src/web; npm.cmd install; npm.cmd start

# Optional: Azure Blob via Azurite (Storage:Provider=AzureBlob, ADR-0003)
docker compose -f infra/docker-compose.yml --profile azure up -d azurite
$env:Storage__Provider = "AzureBlob"   # then run the API as in step 2

# Optional: API + web in containers (built from the repo root)
docker compose -f infra/docker-compose.yml --profile app up -d --build
# API http://localhost:5199, web http://localhost:8081

# 5. Mobile: Android emulator reaches the host API at 10.0.2.2
cd src/mobile
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5199
# iOS simulator / desktop: omit the define (default http://127.0.0.1:5199)
```

## Prerequisites

- .NET SDK 11.0.101 (`src/api/global.json` pins it, roll-forward allowed)
- Flutter 3.50.1 stable / Dart 3.14
- Node `^24.15.0` for Angular CLI 22.3.2 (the machine that scaffolded this repo
  had Node 24.13.1, which the CLI rejects; a portable Node 24.24.0 was used —
  upgrade your system Node before running web commands). On Windows
  PowerShell use `npm.cmd`/`npx.cmd`; the `.ps1` shims may be blocked by
  execution policy.

## Configuration (API)

Defaults run offline; set these as env vars (`Section__Key`) in deployment:

| Variable | Default | Purpose |
| --- | --- | --- |
| `ConnectionStrings__Default` | local compose Postgres | Database |
| `Database__Provider` | `Npgsql` | `Sqlite` for tests/offline |
| `Jwt__SigningKey` | dev-only key | Required outside Development |
| `Storage__Provider` | `Local` | `AzureBlob` for Azure/Azurite |
| `Storage__AzureConnectionString` | `UseDevelopmentStorage=true` (Dev) | Blob credentials |
| `Stripe__SecretKey` / `Stripe__WebhookSecret` / `Stripe__PriceId` | empty | Billing (checkout returns 501 until set) |
| `Email__Provider` | `Log` | `Smtp` sends verification/reset mail |
| `Email__SmtpHost` / `SmtpPort` / `SmtpUser` / `SmtpPassword` | empty / 587 | SMTP relay |
| `App__BaseUrl` | `http://localhost:4200` | Links inside emails |
| `Auth__RequireInviteCode` / `Auth__RequireVerifiedEmail` | `false` | Beta gating |
| `Ai__Provider` | `Heuristic` | `Ollama` for local AI (ADR-0004) |
| `Ai__OllamaBaseUrl` | `http://localhost:11434` | Ollama endpoint |
| `Ai__OllamaTextModel` / `Ai__OllamaVisionModel` | `qwen2.5:7b-instruct` / `qwen2.5vl:7b` | Generation / tagging models |
| `Cors__Origins__0` | `http://localhost:4200` | Allowed web origins |

Client crash reporting is DSN-gated and off by default: set `sentryDsn`
in `src/web/src/environments/environment.ts` (or a production environment
file) and pass `--dart-define=SENTRY_DSN=...` to Flutter.

## Commands (verified 2026-12-16 against scaffold builds)

From the repo root, API (the build is also the lint gate — warnings as
errors, XML docs required on non-private members, no `var`, no unused
usings; NuGet versions are pinned centrally in
`src/api/Directory.Packages.props`):

```powershell
dotnet build src/api/WiseClothes.slnx
dotnet test src/api/WiseClothes.slnx
dotnet test src/api/WiseClothes.slnx --filter "FullyQualifiedName~<ClassName>"
```

Web (`src/web`, lint errors on `var`, unused imports, and missing JSDoc
on non-private declarations):

```powershell
npm.cmd install
npm.cmd start      # dev server
npm.cmd run build  # production build
npm.cmd run lint   # eslint, warnings treated as errors
npm.cmd test       # Vitest via ng test
```

Mobile (`src/mobile`):

```powershell
flutter run
flutter analyze  # lint gate: unused imports, missing public docs, var-over-final, relative imports are errors
flutter test
flutter test test/widget_test.dart   # single test file
```

## Notes

- Flutter bundle/org identifier is confirmed as `dev.lazarito`, giving bundle
  id `dev.lazarito.wiseclothes` on Android and iOS. Changing it later touches
  Android/iOS project files.
- Billing is **Stripe** (hosted Checkout subscriptions +
  signature-verified webhook entitlements; set `Stripe__SecretKey`,
  `Stripe__WebhookSecret`, `Stripe__PriceId` and subscribe the webhook to
  `checkout.session.completed` + `customer.subscription.*` — see ADR-0003).
  Object storage is **Azure Blob** (`Storage__Provider=AzureBlob`, local
  Azurite supported) with local-disk as the offline default. AI/weather run
  on the ADR-0002 interim defaults (heuristic SkiaSharp tagging, Open-Meteo);
  ADR-0003 recommends Azure AI Vision for production AI and keeping
  Open-Meteo for weather.
