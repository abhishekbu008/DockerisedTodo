## Objective

Act as a senior .NET architect and backend developer.

Build a modern, production-ready .NET Web API starter application that can be reused as a foundation for creating future microservices.

Use the latest stable, supported .NET version and follow current ASP.NET Core best practices.

The application must demonstrate its architecture and functionality through a fully working Todo application.

Use installed OpenCode skills, MCP servers and official documentation wherever relevant.

Keep the solution simple, maintainable, secure and practical. Avoid unnecessary complexity.

## 1. Technology Stack

Use the following technologies:

- Latest stable supported .NET version.
- Modern C#.
- ASP.NET Core Minimal APIs.
- Clean Architecture.
- Vertical Slice Architecture where appropriate.
- Microsoft SQL Server.
- Entity Framework Core.
- Keycloak for authentication and authorization.
- Docker.
- Docker Compose.
- Docker Hub.
- Kubernetes.
- Helm.
- Azure Kubernetes Service (AKS).
- `.env` for local environment configuration and secrets.
- xUnit for automated testing.
- Testcontainers for integration testing.

Use centrally managed NuGet package versions through `Directory.Packages.props`.

Prefer built-in .NET capabilities and avoid unnecessary dependencies.

## 2. Solution Architecture

Implement modern Clean Architecture with clear dependency boundaries.

Use this project structure:

```text
TodoService/
├── src/
│   ├── TodoService.Api/
│   ├── TodoService.Application/
│   ├── TodoService.Domain/
│   └── TodoService.Infrastructure/
│
├── tests/
│   ├── TodoService.UnitTests/
│   ├── TodoService.IntegrationTests/
│   └── TodoService.ArchitectureTests/
│
├── deploy/
│   └── kubernetes/
│       └── helm/
│
├── .env.example
├── .gitignore
├── .dockerignore
├── Dockerfile
├── docker-compose.yml
├── Directory.Build.props
├── Directory.Packages.props
├── README.md
└── TodoService.sln
```

### Domain Layer

Responsible for:

- Entities.
- Value objects.
- Business rules.
- Domain exceptions.
- Domain events where appropriate.

The Domain layer must remain independent of infrastructure and API frameworks.

### Application Layer

Responsible for:

- Use cases.
- Commands and queries.
- Application interfaces.
- Validation.
- Business workflow orchestration.

Organize features using Vertical Slice Architecture where appropriate.

### Infrastructure Layer

Responsible for:

- Entity Framework Core.
- SQL Server persistence.
- Database configurations.
- Repository implementations where justified.
- External infrastructure integrations.

### API Layer

Responsible for:

- ASP.NET Core Minimal APIs.
- Endpoint registration.
- Authentication and authorization configuration.
- Middleware.
- Dependency injection.
- OpenAPI.
- Health checks.
- HTTP request and response handling.

Enforce dependency inversion. Infrastructure implements abstractions defined by the inner layers.

Avoid unnecessary generic repositories and abstractions.

## 3. ASP.NET Core Minimal API

Use Minimal APIs instead of MVC controllers.

Implement:

- RESTful endpoint conventions.
- Endpoint groups.
- OpenAPI documentation.
- API versioning strategy.
- Global exception handling.
- RFC 9457 Problem Details.
- Request validation.
- Structured logging.
- CancellationToken propagation.
- Health checks.
- Dependency injection.
- Secure HTTP headers.
- Appropriate HTTP status codes.
- Asynchronous operations.
- Configuration validation.

Keep endpoint definitions thin. Delegate business operations to Application use cases.

## 4. Sample Todo Application

Implement a fully functional Todo application to demonstrate the architecture.

### Todo entity

Include:

- Id
- Title
- Description
- IsCompleted
- CreatedAt
- UpdatedAt
- DueDate (optional)

Implement appropriate business rules and validation.

### Required API endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| GET | /api/todos | Get all todos |
| GET | /api/todos/{id} | Get todo by ID |
| POST | /api/todos | Create todo |
| PUT | /api/todos/{id} | Update todo |
| PATCH | /api/todos/{id}/complete | Mark todo completed |
| DELETE | /api/todos/{id} | Delete todo |

Support basic pagination for listing todos.

Use appropriate HTTP status codes and consistent error responses.

The Todo application must be fully functional, not just contain placeholder endpoints.

## 5. Microsoft SQL Server and Entity Framework Core

Use Microsoft SQL Server as the only application database.

Use Entity Framework Core with the SQL Server provider.

Implement:

- DbContext.
- Entity configurations using Fluent API.
- Database migrations.
- Dependency injection.
- Connection string configuration.
- Database health checks.
- Transaction handling where appropriate.
- UTC date/time conventions.
- Appropriate database indexes.

Use SQL Server-specific EF Core configuration where required.

Use environment variables for database connection configuration.

Example:

```text
Server=sqlserver;Database=TodoDb;User Id=sa;Password=CHANGE_ME;TrustServerCertificate=True;
```

Do not hardcode connection strings or credentials.

Provide documented commands for creating and applying migrations.

Ensure the application waits for SQL Server readiness before attempting database-dependent operations.

Use Testcontainers for SQL Server integration tests where practical.

Unit tests must not require a running database.

## 6. Keycloak Authentication and Authorization

Use Keycloak as the identity provider.

Implement authentication using OAuth 2.0, OpenID Connect and ASP.NET Core JWT Bearer authentication.

Include:

- Keycloak authority configuration.
- OpenID Connect discovery.
- JWT signature validation.
- JWKS key discovery.
- Issuer validation.
- Audience validation.
- Token expiration validation.
- Claims mapping.
- Role-based authorization.
- Policy-based authorization.
- Claims-based authorization.

Support configurable mapping of Keycloak realm roles and client roles.

Provide reusable authorization policies.

Include a local Keycloak development environment using Docker Compose.

Document how to configure:

- Keycloak realm.
- API client.
- Client roles.
- Realm roles.
- Audience.
- Authorized users.
- Access tokens.

Provide an example protected Todo endpoint.

All Todo API endpoints should require authentication by default, except explicitly public health and operational endpoints.

Do not implement custom JWT validation when the ASP.NET Core framework already provides the required functionality.

Do not build a custom identity provider.

Never commit Keycloak production credentials or secrets.

## 7. Environment Configuration and .env

Use `.env` files for local development configuration and secrets.

Generate:

- `.env.example`
- `.gitignore`
- `.dockerignore`

Example `.env.example`:

```dotenv
ASPNETCORE_ENVIRONMENT=Development
ASPNETCORE_URLS=http://+:8080

# SQL Server
MSSQL_SA_PASSWORD=CHANGE_ME_StrongPassword123!
MSSQL_DATABASE=TodoDb
MSSQL_USER=sa

# Application database connection
ConnectionStrings__DefaultConnection=Server=sqlserver;Database=TodoDb;User Id=sa;Password=CHANGE_ME_StrongPassword123!;TrustServerCertificate=True;

# Keycloak
Keycloak__Authority=http://keycloak:8080/realms/todo
Keycloak__Audience=todo-api

# Docker image
DOCKERHUB_USERNAME=your-dockerhub-username
DOCKER_IMAGE_NAME=todoservice
```

Requirements:

- Never commit actual `.env` files.
- Commit `.env.example` with placeholders only.
- Exclude `.env` and secret-bearing environment files from Git.
- Explicitly allow `.env.example` in `.gitignore`.
- Exclude `.env` from Docker build context.
- Never copy `.env` into Docker images.
- Use environment variables for application configuration.
- Environment variables must override appsettings.json.
- Validate required configuration at startup.
- Never log secrets.
- Never use insecure fallback credentials.

Document copying `.env.example` to `.env`.

ASP.NET Core does not automatically load `.env` files. Configure a safe development-only loading approach if needed for direct .NET execution.

Docker Compose must load `.env` automatically.

For production, use Kubernetes Secret references or Azure Key Vault rather than deploying `.env` files.

## 8. Docker and Docker Compose

Containerize the entire application.

Create a production-ready multi-stage Dockerfile.

Requirements:

- Separate .NET SDK and runtime stages.
- Minimal supported runtime image.
- Non-root execution.
- Docker layer caching optimization.
- Correct permissions.
- Environment-based configuration.
- Graceful shutdown.
- No embedded secrets.
- Health-check strategy where appropriate.

Create Docker Compose configuration for:

1. TodoService API.
2. Microsoft SQL Server.
3. Keycloak.

Configure appropriate service dependencies, health checks and persistent volumes.

Use `.env` for local configuration.

Configure networking so that:

- The API can communicate with SQL Server.
- The API can communicate with Keycloak.
- SQL Server is accessible from the developer machine for local debugging.
- Keycloak is accessible from the developer machine for administration.

Use Docker service names for container-to-container communication.

Pay special attention to Keycloak URL configuration: the URL used by the API container must also be valid for JWT issuer validation and discovery. Provide a working local configuration rather than assuming `localhost` and container DNS are interchangeable.

Support two development workflows:

**Workflow A: Debug the API directly**

- Run SQL Server and Keycloak using Docker Compose.
- Run the API using `dotnet run`.
- Support attaching the debugger through Visual Studio or Visual Studio Code.

**Workflow B: Run everything in containers**

- Build the API image.
- Start API, SQL Server and Keycloak using Docker Compose.
- Debug using the documented container debugging workflow where supported.

Provide commands for starting, stopping, rebuilding and inspecting logs.

## 9. Docker Hub

Prepare the application for publishing Docker images to Docker Hub.

Document:

- Docker Hub repository creation.
- Image tagging conventions.
- Building the image.
- Logging into Docker Hub.
- Pushing the image.
- Pulling the image.

Example:

```bash
docker build -t <dockerhub-username>/todoservice:latest .

docker login

docker push <dockerhub-username>/todoservice:latest
```

Use immutable version tags for deployment releases instead of relying exclusively on `latest`.

Never store Docker Hub credentials in source code, Dockerfiles or committed configuration.

## 10. Kubernetes and AKS

Create Kubernetes deployment resources and a reusable Helm chart.

The application must be deployable to a local Kubernetes cluster and Azure Kubernetes Service.

Include:

- Deployment.
- Service.
- ConfigMap.
- Secret references.
- ServiceAccount.
- Readiness probe.
- Liveness probe.
- Startup probe.
- Resource requests and limits.
- Security context.
- Non-root execution.
- Graceful termination.
- Rolling update strategy.
- Horizontal Pod Autoscaler where appropriate.

Configure SQL Server and Keycloak as external dependencies from the microservice's perspective.

For local Kubernetes testing, provide instructions for supplying database and Keycloak connectivity. Do not assume that Docker Compose service names automatically resolve inside Kubernetes.

For AKS:

- Support pulling application images from Docker Hub or ACR.
- Configure application settings through Kubernetes configuration.
- Use Kubernetes Secrets for basic deployment examples.
- Document Azure Key Vault integration as the preferred production secret-management approach.
- Explain AKS Workload Identity where Azure resources are accessed.
- Do not deploy `.env` files into the cluster.

Provide environment-specific Helm values for development, staging and production.

Do not expose SQL Server publicly.

Document deployment, upgrade, rollout verification and rollback commands.

## 11. Testing

Use xUnit.

### Unit tests

Test:

- Todo domain rules.
- Todo creation.
- Todo updates.
- Completion behavior.
- Validation.
- Application use cases.

### Integration tests

Test:

- Minimal API endpoints.
- Authentication and authorization.
- HTTP status codes.
- SQL Server persistence.
- Todo creation and retrieval.
- Todo updates and completion.
- Todo deletion.

Use Testcontainers for SQL Server integration tests where practical.

Provide an approach for obtaining test access tokens from a test Keycloak environment, or use an isolated authentication test setup without weakening production authentication.

Tests must not depend on a manually configured developer database.

### Architecture tests

Verify:

- Domain independence.
- Application dependency boundaries.
- No circular project dependencies.
- Clean Architecture rules.

## 12. Documentation

Create a practical README.md covering:

- Project overview.
- Architecture and project structure.
- Prerequisites.
- Local development.
- `.env` setup.
- SQL Server configuration.
- Keycloak setup.
- Database migrations.
- Running and debugging directly with .NET.
- Running everything through Docker Compose.
- Docker image creation.
- Docker Hub publishing.
- Local Kubernetes deployment.
- AKS deployment.
- Helm commands.
- Authentication and authorization.
- Automated testing.

Include example commands and a Mermaid architecture diagram.

## 13. Code Quality

Follow modern .NET engineering practices:

- Nullable reference types.
- Async/await.
- CancellationToken propagation.
- Dependency injection.
- SOLID principles.
- Clean Architecture boundaries.
- Central package management.
- Consistent formatting.
- Secure configuration.
- Structured logging.
- Meaningful exception handling.
- Startup configuration validation.

Avoid unnecessary frameworks and overengineering.

## 14. Implementation Process

Work incrementally:

1. Inspect the repository, available skills, MCP servers and toolchain.
2. Present the proposed architecture and implementation plan.
3. Create the solution and project structure.
4. Implement the Todo application.
5. Integrate SQL Server and EF Core.
6. Integrate Keycloak authentication and authorization.
7. Implement `.env` configuration.
8. Create the Dockerfile and Docker Compose configuration.
9. Validate local debugging and containerized execution.
10. Prepare Docker Hub publishing instructions.
11. Create Kubernetes manifests and Helm chart.
12. Prepare AKS deployment instructions.
13. Implement unit, integration and architecture tests.
14. Write documentation.
15. Build and validate the complete solution.

Do not claim a feature works without testing it.

Fix compilation errors and failing tests before declaring completion.

## 15. Definition of Done

The solution is complete when:

- ASP.NET Core Minimal API works.
- Modern Clean Architecture is implemented and enforced.
- Todo CRUD operations work.
- Microsoft SQL Server persistence works.
- Keycloak authentication works.
- Protected endpoints enforce authorization.
- Local `.env` configuration works.
- Actual `.env` files are excluded from Git and Docker images.
- API can be debugged directly using the .NET CLI and IDE.
- Docker image builds successfully.
- Docker Compose starts the API, SQL Server and Keycloak.
- Containerized API communicates with both dependencies.
- Docker Hub publishing instructions are provided.
- Kubernetes manifests and Helm chart validate.
- Local Kubernetes deployment is documented.
- AKS deployment configuration is provided.
- Unit, integration and architecture tests are implemented.
- README contains complete setup and deployment instructions.

Do not claim cloud deployment has been verified unless it has actually been performed.

If cloud infrastructure is unavailable, validate the local implementation and document remaining cloud-side steps.

## Final instruction

Build a simple, reusable .NET microservice starter application using Minimal APIs and Clean Architecture.

The sample Todo application must demonstrate that the generated solution is functional and testable.

Docker and Kubernetes support are mandatory, not optional.

The same application must support direct local debugging, fully containerized local execution and deployment to AKS.

Start by inspecting the environment and presenting the implementation plan. Do not modify existing files until I approve the plan.


Before starting implementation:

Inspect all available OpenCode skills and MCP servers.

Identify and use relevant skills and MCP tools for .NET development, Clean Architecture, ASP.NET Core Minimal APIs, SQL Server, Keycloak, Docker, Kubernetes, Helm, and Azure AKS.

Follow the instructions and best practices provided by the relevant skills rather than reinventing established workflows.

Use MCP servers for tasks they support, such as documentation lookup, code analysis, container operations, Kubernetes configuration, and Azure-related workflows.

Prefer official and current Microsoft, .NET, Docker, Kubernetes, Keycloak, and Azure documentation when researching implementation details.

Do not assume a skill or MCP capability exists. Inspect what is actually available and use only relevant tools.

If a required capability is unavailable, explain the limitation and proceed with the best practical alternative.

Do not skip validation simply because an MCP tool is unavailable. Build, test, and verify the application using the available environment.

Important: Use the available skills and MCP servers proactively throughout planning, implementation, testing, containerisation, and deployment—not just during initial discovery.