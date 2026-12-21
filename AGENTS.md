# WiseClothes — agent instructions

## Status

- v1 feature set implemented 2026-12-21 across all three apps (auth with rotating refresh tokens, scan/closet with async AI tagging + confirm/correct, metered outfit generation, manual builder, swaps, calendar with weather snapshots, community publish/like/save/recreate, server-side meters, Stripe billing, data export/deletion, en-US/es/pt-BR). GitHub Actions CI lives in `.github/workflows/ci.yml` (path-filtered per app). Trust each app's manifest/scripts over this file.
- Code organization: strict DDD layering in the API and **one type per file** in all three apps (Flutter widget+State pairs stay together; EF migrations are exempt). Every new type goes in its own file named after it.
- Product: digital AI wardrobe — scan clothes, build a digital closet, generate outfits, plan/log them in an in-app calendar, publish to a community feed.

## Stack (decided, scaffolded 2026-12-16)

- Web: **Angular**. Mobile: **Flutter** (iOS + Android). API: **.NET (ASP.NET Core)** — single backend for both clients.
- PostgreSQL for domain data; object storage for original photos and AI cutouts; async job queue for scan processing (upload returns immediately, AI tags arrive when ready).
- API-first: OpenAPI contract is the source of truth, generate typed clients for Angular and Flutter. There is no shared frontend code between web and mobile — expect duplicated UI/localization work, coordinated through the API.
- Decided (ADR-0002/0003): Stripe billing, Azure Blob object storage (Azurite locally), Open-Meteo weather, Postgres-backed scan queue, JWT+BCrypt auth. AI tagging runs on a heuristic adapter behind `IAiTaggingService`; Azure AI Vision is the recommended production provider. Still undecided: hosting. Pinned scaffold versions: .NET 11.0.101, Angular 22.3.x (CLI 22.3.2), Flutter 3.50.1 / Dart 3.14.

## Commands

Verified 2026-12-16 against the scaffolds including strict lint gates (see below). Trust `package.json` scripts, `pubspec.yaml`, and the `.slnx` over this list if they change. Tests themselves have not been run yet (only generator placeholders exist).

- API (repo root): `dotnet build src/api/WiseClothes.slnx` · `dotnet test src/api/WiseClothes.slnx` · single test: `dotnet test src/api/WiseClothes.slnx --filter "FullyQualifiedName~<ClassName>"`. The build is the lint gate: `src/api/Directory.Build.props` sets `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, and `GenerateDocumentationFile` (missing XML docs on non-private members = CS1591 error); `src/api/Directory.Packages.props` pins all NuGet versions centrally (no `Version=` in .csproj); `src/api/.editorconfig` bans `var` (IDE0008) and unused usings (IDE0005) as errors.
- Web (`src/web`): `npm.cmd install` · `npm.cmd start` · `npm.cmd run build` · `npm.cmd run lint` · `npm.cmd test` (Vitest). `eslint.config.mjs` (angular-eslint 22.8 + typescript-eslint + eslint-plugin-jsdoc) errors on `var`, unused imports/vars, and missing JSDoc on non-private declarations; `tsconfig.json` also sets `noUnusedLocals`/`noUnusedParameters`. Requires Node `^24.15.0` (Angular CLI 22.3.2 rejects older Node; scaffolding used portable Node 24.24.0 because this machine had 24.13.1). On Windows PowerShell use `npm.cmd`/`npx.cmd`, not the `.ps1` shims.
- Mobile (`src/mobile`): `flutter run` · `flutter analyze` (the lint gate) · `flutter test` · single test: `flutter test test/widget_test.dart`. `analysis_options.yaml` promotes unused imports/code, missing public-member docs, `var`-that-could-be-`final`, and relative imports to errors, plus strict casts/inference.
- No CI exists yet — add its commands here when it lands; do not guess them.

## v1 scope (locked — do not expand without user approval)

1. **Scan & digital closet** — photo upload/camera capture, background removal, AI tagging (type, color, pattern, season, occasion) with fast user confirm/correct.
2. **Make outfits** — AI generation from closet + occasion/season/weather; manual builder; swap items in a generated outfit.
3. **In-app calendar** — planned outfits and worn outfits per day. This is the only calendar; no external calendar sync.
4. **Weather recommendations** — suggestions use forecast for the planned day; user picks a city, never require precise GPS. Snapshot weather onto calendar entries.
5. **Community (invite beta)** — publish outfits, browse/save others', recreate a community outfit from your own closet. Light/read-mostly social only.

Explicitly out of v1 (were proposed and trimmed/rejected — do not re-add silently): insights/recaps, trip packing, cost-per-wear and never-worn analytics, shopping/affiliate links (later), external calendar sync, comments/DMs.

## Monetization & meters (enforce server-side in the .NET API, never client-side)

- Revenue from day one; AI scanning/generation is COGS.
- Free = Premium in features. The only difference is outfit generation volume.
- All users: **300 AI scans/month**, **300-item closet**.
- Free: **10 generated outfits/week**. Premium: **unlimited** generations (still apply server-side rate limiting/anti-abuse).
- Counting: a scan counts only when an item is successfully tagged — rejected/blurry photos needing retake are free. A generation counts per outfit shown (a 3-outfit result = 3); editing/swapping a shown outfit and the manual builder are free. Weekly meter resets Monday 00:00 in the user's local timezone; monthly meter uses local timezone too.

## Domain, localization & privacy rules

- All genders: no gender field on users or items. Taxonomy is garment-based (tops, bottoms, layers, footwear…) with fit attributes; store sizes with their system (US/MX/BR/EU/UK).
- Americas simultaneous at launch: **en-US, es (LatAm), pt-BR** in UI, emails, and push. API returns language-neutral codes for tags, occasions, and errors; clients localize. Units: °F/inches (US), °C/cm (MX/BR); regional currencies and pricing.
- Closets are private by default. Published community outfits show item cutouts/flat-lays only, never photos of the user's room.
- Premium entitlements are validated and stored by the API (mobile store purchases + web billing), so status syncs across web and mobile automatically.
