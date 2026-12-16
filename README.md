# WiseClothes

Digital AI wardrobe: scan clothes, build a digital closet, generate outfits,
plan/log them in an in-app calendar, and publish to a community feed.
See `AGENTS.md` for product scope, monetization meters, and domain rules.
See `docs/adr/0001-monorepo-layout.md` for the repo/architecture decision.

## Layout

| Path | What |
| --- | --- |
| `src/api` | .NET 11 modular monolith (`src`: Api, Application, Domain, Infrastructure, Worker; `tests`: UnitTests, IntegrationTests) |
| `src/web` | Angular 22.3 web app |
| `src/mobile` | Flutter 3.50.1 app (Android + iOS) |
| `contracts` | Committed OpenAPI snapshot (populated when the API contract lands) |
| `infra` | Local development services (populated later) |

Status: projects are scaffolded from official generators only — no feature
code has been written yet.

## Prerequisites

- .NET SDK 11.0.101 (`src/api/global.json` pins it, roll-forward allowed)
- Flutter 3.50.1 stable / Dart 3.14
- Node `^24.15.0` for Angular CLI 22.3.2 (the machine that scaffolded this repo
  had Node 24.13.1, which the CLI rejects; a portable Node 24.24.0 was used —
  upgrade your system Node before running web commands). On Windows
  PowerShell use `npm.cmd`/`npx.cmd`; the `.ps1` shims may be blocked by
  execution policy.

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
- AI provider, weather provider, auth provider, hosting, object storage, and
  queue technology are deliberately undecided; see ADR-0001.
