# TodoService — .NET Clean Architecture Microservice Template

A production-shaped starter template for building microservices with **.NET 10** — copy the repository, rename, and ship.

**Stack:** ASP.NET Core Minimal APIs · EF Core + SQL Server · Keycloak (OIDC/JWT) · Docker Compose · Kubernetes (kustomize) / AKS · xUnit + Testcontainers.

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│ src/TodoService.Api            composition root: minimal API │
│                                endpoints, auth, health,     │
│                                ProblemDetails, OpenAPI      │
├─────────────────────────────────────────────────────────────┤
│ src/TodoService.Infrastructure EF Core DbContext, migrations,│
│                                repository, time provider    │
├─────────────────────────────────────────────────────────────┤
│ src/TodoService.Application    use-case handlers +          │
│                                FluentValidation validators  │
├─────────────────────────────────────────────────────────────┤
│ src/TodoService.Domain         Todo aggregate + invariants  │
│                                (no dependencies)            │
└─────────────────────────────────────────────────────────────┘
```

Dependency rule: `Api → Infrastructure → Application → Domain`. The Domain project has no dependencies; the rule is enforced by architecture tests (`tests/TodoService.ArchitectureTests`).

## Repository layout

```
src/TodoService.Domain/           Entity, domain exceptions
src/TodoService.Application/      Use cases, DTOs, validators, repository interface
src/TodoService.Infrastructure/   EF Core, migrations, repository implementation
src/TodoService.Api/              Program.cs, endpoints, auth, exception handling
tests/TodoService.UnitTests/      Domain + application unit tests (no containers)
tests/TodoService.ArchitectureTests/  NetArchTest dependency-rule tests
tests/TodoService.IntegrationTests/   API tests on Testcontainers (SQL Server + Keycloak)
deploy/keycloak/todo-realm.json   Realm imported by Docker Compose and integration tests
deploy/kubernetes/                Kubernetes manifests (base + dev/staging/prod kustomize overlays)
tasks/                            Implementation plan + task tracker
Dockerfile                        Multi-stage build, non-root runtime image
docker-compose.yml                sqlserver + keycloak + api (health-gated startup)
```

## Prerequisites

- .NET SDK 10.0
- Docker Desktop (Linux containers) — for Compose, Testcontainers and Kubernetes verification
- Optional: `dotnet-ef` tools, kubectl (deployment workflows — kustomize is built in)

## Workflow A — local development (`dotnet run`)

1. **Start SQL Server** (only dependency you need on the host):

   ```powershell
   docker compose up -d sqlserver
   ```

2. **Create your `.env`** (never committed; `.gitignore` excludes it):

   ```powershell
   Copy-Item .env.example .env
   # set MSSQL_SA_PASSWORD and KEYCLOAK_ADMIN_PASSWORD
   ```

   The API loads `.env` automatically when running in Development — via [DotNetEnv](https://www.nuget.org/packages/DotNetEnv) (`ASPNETCORE_ENVIRONMENT=Development` comes from `launchSettings.json`). Pre-existing environment variables win over `.env` values (`NoClobber`), and `.env` values win over the safe defaults in `appsettings.json`.

3. **Run the API** (launchSettings publishes host port **5080**):

   ```powershell
   dotnet run --project src/TodoService.Api
   ```

   EF Core migrations apply automatically at startup (`Database__MigrateOnStartup=true`).

4. **Keycloak** (optional — for real-token flows):

   ```powershell
   docker compose up -d keycloak
   ```

   The realm `todo` is imported automatically from `deploy/keycloak/todo-realm.json`.

## Workflow B — full stack with Docker Compose

```powershell
docker compose up -d --build
```

Brings up SQL Server, Keycloak (realm import) and the API, each gated by health checks (`depends_on: service_healthy`). The API container uses `Server=sqlserver` (compose overrides any host `.env` connection string) and accepts tokens from both the container-network issuer and the host-published issuer (`Keycloak__Issuers`).

**Verify:**

```powershell
# Liveness / readiness / aggregate health
curl http://localhost:5080/health/live
curl http://localhost:5080/health/ready

# OpenAPI document (Development only)
curl http://localhost:5080/openapi/v1.json

# Acquire a token (password grant; dev users from the realm import)
$token = (curl -s -X POST http://localhost:18080/realms/todo/protocol/openid-connect/token `
  -d "grant_type=password&client_id=todo-api&username=todo-user&password=todo-user-password" `
  | ConvertFrom-Json).access_token

# Create + read a todo
curl -X POST http://localhost:5080/api/todos `
  -H "Authorization: Bearer $token" -H "Content-Type: application/json" `
  -d '{"title":"first todo"}'
curl http://localhost:5080/api/todos -H "Authorization: Bearer $token"
```

> Port notes: the compose defaults are API **5080**, Keycloak **8080**, SQL Server **1433** — all overridable via `.env` (`API_HOST_PORT`, `KEYCLOAK_HOST_PORT`, `MSSQL_HOST_PORT`). The examples above assume `KEYCLOAK_HOST_PORT=18080`.
## Testing

```powershell
dotnet test TodoService.sln
```

| Suite | Covers | Infrastructure |
|---|---|---|
| `TodoService.UnitTests` | Domain rules, use cases, validators | none (fast, deterministic) |
| `TodoService.ArchitectureTests` | Dependency rule via NetArchTest | none |
| `TodoService.IntegrationTests` | Full API over HTTP: CRUD, pagination, validation problems, ProblemDetails, 401/403, real Keycloak token flows | Testcontainers: SQL Server + Keycloak (per-test databases, realm import) |

Integration tests require a running Docker daemon. Each test class gets its own database, so tests never observe each other's rows.

## Configuration

Everything is environment-driven (full list in `.env.example`; in Development the API loads `.env` via DotNetEnv — real environment variables take precedence over `.env`, and `.env` over `appsettings.json` defaults):

| Variable | Purpose | Notes |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | SQL Server connection | Workflow A: `Server=localhost,1433;...`. Compose overrides it for the API container with `Server=sqlserver,...` |
| `Database__MigrateOnStartup` | Apply EF Core migrations at startup | `true` for dev/Compose; keep `false` in production and run migrations as a separate step (e.g. a one-off migration Job) |
| `Keycloak__Authority` | OIDC authority (metadata/JWKS + primary accepted issuer) | e.g. `http://localhost:8080/realms/todo` |
| `Keycloak__Issuers` | Additional accepted issuers (indexed: `Keycloak__Issuers__0`, `__1`, ...) | e.g. container-network and host URLs for the same realm |
| `Keycloak__Audience` | Expected `azp` claim value | `todo-api` |
| `Keycloak__RequireHttpsMetadata` | Require HTTPS for metadata discovery | secure default; `false` only for local dev |
| `ASPNETCORE_ENVIRONMENT` | Enables the dev `.env` loader and the OpenAPI endpoint | `Development` locally |

Startup validation fails fast when required settings are missing — no silent defaults for secrets.

## Authentication (Keycloak)

- Realm **`todo`** is imported from `deploy/keycloak/todo-realm.json` (Docker Compose and integration tests share this file).
- Public client **`todo-api`** with direct access grants enabled (password grant for dev/tests).
- Dev users: `todo-user` (realm role `user`) and `todo-admin` (realm roles `user`, `admin` + client role `todo-manager`).
- The API validates tokens with the framework JwtBearer handler: issuer allowlist (authority + `Keycloak__Issuers`), audience via **`azp`** (Keycloak does not emit `aud` for API clients), `typ=Bearer`, signature and lifetime.
- `realm_access.roles` and `resource_access.<client>.roles` are flattened into `role` claims used by policies:
  - **`Todos.Read`** — authenticated user with `typ=Bearer`
  - **`Todos.Write`** — role `user` or `admin`
  - **`Todos.Admin`** — role `admin` (e.g. delete)

> The realm's dev passwords exist only for local testing. Point `Keycloak__Authority` at your real identity provider and remove the seeded users for anything beyond local development.
## API

Minimal API endpoints under `/api/todos` (bearer-token protected; OpenAPI document at `/openapi/v1.json` in Development):

| Method | Route | Policy | Notes |
|---|---|---|---|
| `GET` | `/api/todos?page=1&pageSize=20` | `Todos.Read` | Paged list (`Page`, `PageSize` bound from the query string) |
| `GET` | `/api/todos/{id}` | `Todos.Read` | 404 ProblemDetails when the id is unknown |
| `POST` | `/api/todos` | `Todos.Write` | 201 + `Location` header |
| `PUT` | `/api/todos/{id}` | `Todos.Write` | Update title/description |
| `PATCH` | `/api/todos/{id}/complete` | `Todos.Write` | Idempotent completion |
| `DELETE` | `/api/todos/{id}` | `Todos.Admin` | 204; admin role required |

Errors are RFC 9457 `application/problem+json`; validation failures return `400` with an `errors` dictionary (camelCase keys).

Health: `/health/live` (liveness), `/health/ready` (readiness, includes database connectivity), `/health` (aggregate).
## Deployment

### Kubernetes manifests (kustomize)

`deploy/kubernetes` — plain manifests, no templating. `base/` holds the ServiceAccount, Deployment (probes on `/health/live` + `/health/ready`, non-root `runAsUser: 1654`, read-only root filesystem, `/tmp` emptyDir) and ClusterIP Service; the overlays under `overlays/` patch per environment: `dev` (Docker Desktop), `staging`, `prod`.

The manifests **never create secrets** — the SQL connection string must already exist as Secret `todo-db` (key `connection-string`). Supply it with External Secrets Operator, Sealed Secrets, or the Key Vault CSI driver.

Local verification on Docker Desktop (verified working):

```powershell
docker build -t todoservice:dev .
docker compose up -d sqlserver keycloak

# Repoint the .env connection string at the host for cluster access
$cs = (Get-Content .env | Select-String '^ConnectionStrings__DefaultConnection=').ToString().Split('=',2)[1].Trim('"').Replace('localhost','host.docker.internal')
kubectl create secret generic todo-db --from-literal="connection-string=$cs"

kubectl apply -k deploy/kubernetes/overlays/dev
kubectl rollout status deployment/todoservice
kubectl port-forward svc/todoservice 15080:80
curl http://localhost:15080/health/live
```

Issuer gotchas (verified empirically):

- Keycloak stamps `iss` from the hostname it *sees* — with default settings behind a mapped port, tokens fetched via `localhost:18080` carry `iss=http://localhost:18080/realms/todo`. List every URL tokens can carry as `Keycloak__Issuers__N` env entries in the overlay.
- `Keycloak__Authority` is where the API fetches OIDC metadata/JWKS **from inside the cluster** — use a pod-reachable URL (`host.docker.internal` on Docker Desktop, in-cluster service DNS in production).
- Plain-HTTP local Keycloak requires `Keycloak__RequireHttpsMetadata: "false"` (already set in the dev overlay).

### AKS

The prod overlay is the production shape: 3 replicas, `environment: Production`, `migrateOnStartup: "false"`, nginx ingress, and `azure.workload.identity/use: "true"` on the service account.

- **Registry** — push the image and set the overlay's `images:` transformer (`newName`/`newTag`). Never ship `:dev`.
- **Secrets** — sync the connection string from Azure Key Vault into Secret `todo-db` (Key Vault CSI driver or External Secrets Operator). No credentials in Git.
- **Workload identity** — enable on the cluster:

  ```azurecli
  az aks update --resource-group <rg> --name <aks> --enable-oidc-issuer --enable-workload-identity
  ```

  Then federate the workload's service account (namespace + name) to a managed identity / app registration via a federated identity credential, and grant it least-privilege access to the Key Vault. The prod overlay annotates the service account so the workload-identity webhook injects projected tokens.
- **Migrations** — keep `migrateOnStartup: "false"`; run `dotnet ef database update` (or an equivalent migration step) as a CI-CD step or a one-off Job before applying the overlay, so replicas never race.
- **TLS & issuers** — terminate TLS at the ingress; keep `requireHttpsMetadata: "true"` with an HTTPS authority; every hostname tokens are acquired under must appear in `Keycloak__Issuers__N`.
- **Scaling** — add an HPA (CPU/memory) on top of the overlay's replica count; tune resource requests/limits per environment.

Apply:

```powershell
kubectl apply -k deploy/kubernetes/overlays/prod
```
## Security notes

- **Non-root everywhere** — the container runs as `app` (uid 1654); the pod security context sets `runAsNonRoot`, drops all capabilities, and uses a read-only root filesystem (writable `/tmp` via emptyDir).
- **No secrets in the repo** — `.env`/`.env.*` are git- and docker-ignored; the manifests consume an existing Secret; production credentials come from Key Vault / External Secrets Operator.
- **Fail-fast configuration** — missing required settings abort startup; there are no silent default passwords.
- **Token validation** — signature, issuer allowlist, `azp` audience, `typ=Bearer`, and lifetime are all enforced; HTTPS metadata is required outside local development.
- **Dependency vulnerabilities** — `dotnet list package --vulnerable --include-transitive` is part of the final validation (CVE-2026-128145 mitigated by pinning `Microsoft.Bcl.Cryptography` 10.0.16).

## Adapting this template

1. Copy the repository and rename the `TodoService.*` projects/namespaces (the solution file is hand-written — update it accordingly).
2. Replace the todo feature with your domain, keeping the dependency rule: Domain ← Application ← Infrastructure ← Api.
3. Point `Keycloak__Authority` / `Keycloak__Issuers` at your realm and ship your own realm export (or manage it in Keycloak).
4. Remove the seeded dev users and disable direct access grants (password grant) outside development.
5. Set `Database__MigrateOnStartup=false` and run migrations as an explicit deployment step.

## Known limitations

- The `todo-api` client has direct access grants enabled for local dev/tests — disable in real environments and use the authorization-code flow.
- No refresh-token flow is wired up (public client; pair with a backend-for-frontend in production if needed).
- Single EF Core context; no outbox/eventing yet — add as the service grows.