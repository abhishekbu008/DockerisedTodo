# Implementation Plan: TodoService — .NET Microservice Starter

Source spec: `master_prompt.md` (plan approved by user 2026-12-21)

## Overview

Reusable Clean Architecture microservice starter: ASP.NET Core Minimal APIs (net10.0 LTS), EF Core + SQL Server, Keycloak JWT auth, Docker Compose (API + SQL Server + Keycloak), Helm chart verified on the local `docker-desktop` cluster and documented for AKS, xUnit + Testcontainers tests, complete README. The Todo app (CRUD + pagination + completion) proves the template end-to-end.

## Approved Decisions

- Target framework: **net10.0 (LTS)**; SDK 11.0.101 builds it. Docker: `sdk:10.0` → `aspnet:10.0`.
- Solution: `TodoService.sln` (`dotnet new sln -f sln`); empty placeholder `Microservice.Template.slnx` deleted (user-approved).
- No MediatR: hand-rolled use-case classes, vertical slices under `Application/Features/Todos`.
- Validation: FluentValidation (latest stable) + domain invariants.
- API versioning: Asp.Versioning package for Minimal APIs if viable; otherwise documented lightweight strategy (`/api/v1` route groups) — verified at implementation.
- Keycloak 26.8.4 (immutable tag), realm import JSON, dual-issuer validation (host + container URLs), `azp`→audience and `realm_access.roles`/`client_roles`→role claim mapping via framework JWT handler. Policies: Todos.Read / Todos.Write / Todos.Admin.
- Ports: containers API 8080 / Keycloak 8080 / SQL 1433; host: Keycloak 8080, SQL 1433, **API 5080**.
- `.env`: `.env.example` committed; dev-only `.env` loader in API (Development-guarded, no package); Compose overrides container connection/authority; `.env` excluded from Git and Docker context.
- Migrations: committed EF migration; `Database__MigrateOnStartup` (default true in dev/compose) behind SQL-readiness retry loop.
- Tests: unit (hand-rolled in-memory fakes), integration (WebApplicationFactory + Testcontainers MsSql + Testcontainers Keycloak real-JWT), architecture (NetArchTest.Rules).
- Git: no commits unless user requests.
- Verified locally: build, all test suites, Dockerfile build, full Compose stack (Workflows A + B), Keycloak token flows, Helm lint/template/install on docker-desktop. Documented only: Docker Hub push (MCP unauthenticated), AKS deploy (no credentials).

## Task List

### Phase 0 — Foundation
- [ ] T1: Scaffold solution, projects, Directory.Build.props, Directory.Packages.props, .gitignore, .dockerignore, .env.example
- [ ] T2: Configuration plumbing + startup validation + dev-only .env loader

### Phase 1 — Domain + Application (TDD)
- [ ] T3: Todo entity, business rules, domain exceptions (+ unit tests)
- [ ] T4: Application interfaces, use cases, validators, DTOs (+ unit tests)

### Phase 2 — Infrastructure
- [ ] T5: DbContext, Fluent config, indexes, migration, repository, time provider, DI, SQL readiness retry, DB health check

### Phase 3 — API
- [ ] T6: Minimal API endpoints (/api/v1/todos + pagination), ProblemDetails, exception handler, OpenAPI, versioning, logging, cancellation, security headers, health checks
- [ ] T7: Integration tests (CRUD, status codes, pagination, health) via Testcontainers MsSql

### Phase 4 — Keycloak
- [ ] T8: Realm import, JWT auth config (dual issuers, audience, role mapping), policies, authorization on endpoints
- [ ] T9: Auth integration tests via Testcontainers Keycloak (real tokens)

### Phase 5 — Containers
- [ ] T10: Multi-stage Dockerfile (non-root, layer caching, graceful shutdown)
- [ ] T11: docker-compose.yml (api + sqlserver + keycloak, healthchecks, volumes, .env) — Workflow B verified end-to-end

### Phase 6 — Kubernetes / Helm / AKS
- [ ] T12: Helm chart + dev/staging/prod values; lint/template/install on docker-desktop; cleanup
- [ ] T13: AKS documentation (Secrets, Key Vault + Workload Identity, upgrade/rollback)

### Phase 7 — Hardening, docs, final validation
- [ ] T14: Architecture tests (NetArchTest)
- [ ] T15: README (Mermaid diagram, all workflows, commands, auth, testing, deployment)
- [ ] T16: Final pass: build, all suites, compose up/down, helm validate, security + self code review, Definition-of-Done vs spec §15

## Risks & Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| Keycloak issuer vs container DNS | High | Dual valid issuers; empirical curl verification; KC_* env tuning |
| Keycloak audience (azp) semantics | Med | Framework claim mapping + real-token tests; verify vs official docs |
| Testcontainers Keycloak startup cost | Med | Shared fixture per collection; GenericContainer fallback |
| docker-desktop k8s image availability | Med | Test local-image path; fallback documented |
| Docker Hub MCP unauthenticated | Low | Commands documented; user verifies push locally |
| AKS unverifiable here | Low | Documented only; no cloud verification claimed |