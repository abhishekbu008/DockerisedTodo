# TodoService Implementation — Task Tracker

Plan: see `tasks/plan.md`. Spec: `master_prompt.md`. Status legend: [ ] pending · [~] in progress · [x] done

## Phase 0 — Foundation
- [x] T1: Scaffold (sln, projects, props, .gitignore, .dockerignore, .env.example)
- [x] T2: Config plumbing + startup validation + dev .env loader

## Phase 1 — Domain + Application (TDD)
- [x] T3: Todo entity + rules + domain exceptions + unit tests
- [x] T4: Application use cases + validators + unit tests

## Phase 2 — Infrastructure
- [x] T5: EF Core DbContext + migration + repository + DI + readiness retry + health check

## Phase 3 — API
- [x] T6: Minimal API endpoints + ProblemDetails + OpenAPI + versioning + health + headers
- [x] T7: Integration tests (Testcontainers MsSql) — 11 endpoint tests green

## Phase 4 — Keycloak
- [x] T8: Realm import + JWT auth + policies + empirical token flows — realm import verified; token claims: azp/typ/realm_access/resource_access
- [x] T9: Auth integration tests (Testcontainers Keycloak) — 6 auth-flow tests green (17/17 integration total)

## Phase 5 — Containers
- [x] T10: Dockerfile (multi-stage, non-root) — image builds and runs (todoservice:0.1.0, 465 MB)
- [x] T11: docker-compose.yml + Workflow B end-to-end verification — full stack healthy; health/openapi 200; CRUD, 401 and 403 verified with real Keycloak tokens (Keycloak published on 18080 locally)

## Phase 6 — Kubernetes / Helm / AKS
- [x] T12: Helm chart + values + docker-desktop install verification — release "todo" installed; pod 1/1 Ready; probes 200; CRUD + 401/403 with real Keycloak tokens via port-forward
- [x] T13: AKS docs — README "Deployment → AKS" section (workload identity, Key Vault secrets, migration job, TLS/issuers)

## Phase 7 — Hardening, docs, final validation
- [x] T14: Architecture tests (NetArchTest) — 5/5 passing
- [x] T15: README — architecture, Workflow A/B, testing, configuration, auth, API, Helm/AKS deployment, security notes, adaptation guide
- [x] T16: Final full validation pass — full suite green (35 unit + 5 architecture + 17 integration), vulnerability scan clean across all 7 projects, temp artifacts removed, helm release + compose stack torn down after verification (`sqlserver-data` volume kept)

## Status notes (2026-12-21)
- Unit tests 35/35, architecture tests 5/5 and integration tests 17/17 passing; `dotnet list package --vulnerable --include-transitive` clean (CVE-2026-128145 mitigated by pinning Microsoft.Bcl.Cryptography 10.0.16).
- Testcontainers.Keycloak 4.17.0 API: `new KeycloakBuilder(image)` + `.WithRealm(path)` (single realm file; NOT `WithRealmImport`); issuer discovered from the running container's OIDC discovery document.
- Gotchas found empirically: `KeycloakContainer.GetBaseAddress()` carries a trailing slash and Keycloak rejects `//realms/...` with 400 "missingNormalization"; Keycloak client roles are emitted under `resource_access.<client>.roles` (no `client_roles` claim); realm import creates client roles implicitly from user `clientRoles` (a client-level "roles" block is invalid); `WriteAsJsonAsync` overrides a pre-set `application/problem+json` content type; custom auth handlers must set `ClaimsIdentity` roleType to "role" for `RequireRole` policies.
- Helm e2e on docker-desktop (2026-12-21): release `todo` → `todo-todoservice` 1/1 Ready; `/health/*` 200; CRUD via port-forward with real Keycloak tokens (201/403/204). Fixes: `values-dev.yaml` needed `requireHttpsMetadata: "false"` for plain-HTTP Keycloak; Keycloak stamps `iss` from the hostname it *sees* (tokens fetched via `localhost:18080` carry `iss=http://localhost:18080/realms/todo`), so `extraIssuers` must list every URL tokens can carry while `authority` points at a pod-reachable URL for metadata/JWKS.
- Local `.env` publishes Keycloak on **18080** (host port 8080 occupied by another process); compose defaults remain 8080.
- `.env` loader replaced: hand-rolled `DotEnvLoader` (lowest-priority in-memory source) → **DotNetEnv 3.2.0** (MIT, tonerdo/dotnet-env; transitive deps: Superpower 3.0.0 + Microsoft.Extensions.Configuration*). `DotNetEnv.Env.NoClobber().TraversePath().Load()` runs before `WebApplication.CreateBuilder` (the env-var configuration snapshot is fixed at build time), guarded on `ASPNETCORE_ENVIRONMENT`/`DOTNET_ENVIRONMENT` == Development. Precedence is now: real env vars > `.env` > `appsettings.json` — which fixes Workflow A, where `appsettings.json`'s `Database:MigrateOnStartup=false` used to beat `.env`'s `true`. Deleted `Configuration/DotEnvLoader.cs`. Workflow A live-verified after the switch: app listens on 5080 (launchSettings URL wins), migrations run from `.env`'s `Database__MigrateOnStartup=true` (beats `appsettings.json` `false`), CRUD 201 with a real token while a pre-set `Keycloak__Authority` env var survived over `.env` (NoClobber proven). Full suite re-run green (35+5+17); vulnerability scan clean incl. Superpower 3.0.0 transitive.