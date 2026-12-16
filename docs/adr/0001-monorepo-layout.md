# ADR-0001: Monorepo layout and modular monolith API

- Status: Accepted
- Date: 2026-12-16

## Context

WiseClothes ships three clients — Angular web, Flutter mobile (iOS/Android) — against a
single .NET API. The OpenAPI contract is the source of truth for both generated clients,
so contract, server, and client changes are tightly coupled. Product scope is v1 only;
providers for AI tagging/cutout, weather, auth, and hosting are not yet decided.

## Decision

- Single monorepo: `src/api` (.NET 11), `src/web` (Angular), `src/mobile` (Flutter),
  with `contracts/` for the committed OpenAPI snapshot and `infra/` for local dev services.
- The API is a modular monolith, not microservices: `Api` (host) → `Application`
  (use cases, ports, DTOs) → `Domain` (entities, value objects, codes); `Infrastructure`
  holds EF Core/Postgres, storage, queue, and external provider adapters behind the
  Application ports. `Worker` hosts async scan jobs and shares Application/Infrastructure.
- Generated clients are built from the committed contract snapshot in `contracts/` and are
  treated as do-not-edit output in each app's `core/api/generated` folder.
- Web and mobile keep their own feature folders and localization files; there is no shared
  frontend code. Clients localize the API's language-neutral codes.

## Consequences

- [+] Contract changes land atomically with server and both clients in one PR; one CI gates drift.
- [+] Undecided vendors (AI, weather, auth, hosting) swap behind ports without touching the domain.
- [-] Three toolchains in one repo; CI must use path filters so unrelated apps are not rebuilt.
- [-] Localization and UI work is duplicated across web and mobile by design (see AGENTS.md).

## Pending decisions

AI provider(s), weather provider, auth provider, hosting, object storage, and queue
technology are intentionally not chosen here; each gets its own ADR when picked.
