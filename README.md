# Smart AI Dashboard

Smart AI Dashboard is a full-stack learning and engineering project that brings AI capabilities into one application. The current implementation combines an Angular frontend, an ASP.NET Core API using Clean Architecture and MediatR, PostgreSQL persistence, Redis caching, background AI jobs, and local document storage.

The immediate goal is to stabilize and verify the local application end-to-end. AWS deployment follows after that baseline is understood and tested.

## Current capabilities

- User registration and JWT-based login
- Asynchronous text generation with persisted job status and frontend polling
- Synchronous plain-text summarization
- PDF upload, preview, text extraction, and document summarization
- User-scoped job history and document operations
- Admin user operations and health endpoints

## Architecture at a glance

- **Frontend:** Angular 21, standalone components, Angular Material, Tailwind CSS, RxJS
- **Backend:** ASP.NET Core / .NET 8, Clean Architecture, MediatR, CQRS-style handlers
- **Database:** PostgreSQL with EF Core migrations
- **Cache:** Redis
- **AI provider:** Google Gemini through the provider abstraction
- **Background processing:** hosted `AIWorker` with a process-local in-memory queue
- **Document storage:** local filesystem through the document storage abstraction

The current queue and local storage are development-stage implementation choices. They are not equivalent to a durable distributed queue or object storage service.

## Documentation

- [Architecture Blueprint](docs/ARCHITECTURE_BLUEPRINT.md)
- [AWS Deployment Blueprint](docs/AWS_DEPLOYMENT_BLUEPRINT.md)
- [Workflow UML Handbook](docs/WORKFLOW_UML_HANDBOOK.md)
- [Stabilization Backlog](docs/STABILIZATION_BACKLOG.md)
- [Diagram Maintenance Strategy](docs/DIAGRAM_MAINTENANCE.md)
- [Generated Repository Source Inventory](docs/generated/SOURCE_INVENTORY.md)
- [Generated .NET Project Dependency Map](docs/generated/DOTNET_PROJECT_DEPENDENCIES.md)

Read the architecture blueprint first for the overall system map, then use the workflow handbook to follow each request through the frontend, API, application handlers, infrastructure and persistence.

## Architecture documentation maintenance

The repository includes a lightweight Python-standard-library checker and a GitHub Actions workflow. The generated source inventory and .NET project dependency diagram are derived from repository files. Manual generation and CI validation use the working tree, while pre-commit generation uses staged Git content to ensure generated documentation matches the commit being created.

After adding/removing source files or changing .NET project references, run:

```powershell
python scripts/check_architecture_docs.py --write
python scripts/check_architecture_docs.py --check
```

Review the generated-file diff before committing. Sequence diagrams in the UML handbook remain human-reviewed because business semantics, retries, ownership checks and failure branches cannot be inferred reliably from project references alone.

### Enable the pre-commit hook

The repository includes a pre-commit hook that regenerates architecture documentation from staged files before a commit.

After cloning the repository, enable the repository-managed hooks once:

```powershell
git config --local core.hooksPath .githooks

```

## Prerequisites

Install and prepare:

- .NET SDK **8.0.419**, as pinned in `global.json`
- Node.js compatible with the Angular 21 toolchain and npm **11.5.2** (the package manager version recorded in `frontend/package.json`)
- PostgreSQL
- Redis
- A Google Gemini API key for AI provider requests
- Python 3.12

Create a local PostgreSQL database and ensure PostgreSQL and Redis are running before starting the API.

## Local configuration

The API reads configuration from standard ASP.NET Core configuration sources. Do not commit real credentials or production secrets.

From the repository root, initialize User Secrets for the API project:

```powershell
dotnet user-secrets init --project backend/API/API.csproj
```

Set your local values (replace the example connection string and secret with values for your machine):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SmartAIDashboardDb;Username=YOUR_DB_USER;Password=YOUR_DB_PASSWORD" --project backend/API/API.csproj
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379" --project backend/API/API.csproj
dotnet user-secrets set "JwtSettings:Secret" "REPLACE_WITH_A_LONG_RANDOM_LOCAL_SECRET" --project backend/API/API.csproj
dotnet user-secrets set "Gemini:ApiKey" "YOUR_GEMINI_API_KEY" --project backend/API/API.csproj
```

Use a sufficiently long, randomly generated JWT signing secret. User Secrets are for local development only; use an appropriate managed secret mechanism in deployment. The API startup checks that PostgreSQL and Redis connection-string settings are present.

The configured CORS origin for local Angular development is `http://localhost:4200`. If you use another frontend origin, update the local configuration accordingly.

## Apply database migrations

From the repository root:

```powershell
dotnet tool install --global dotnet-ef
dotnet ef database update --project backend/Infrastructure/Infrastructure.csproj --startup-project backend/API/API.csproj
```

If `dotnet-ef` is already installed, skip the install command. Review the current migrations and target database before applying changes. Use a disposable database when validating migrations.

## Run the backend

From the repository root:

```powershell
dotnet restore backend/BackendSmartAIDashboard.sln
dotnet build backend/BackendSmartAIDashboard.sln
dotnet run --project backend/API/API.csproj
```

Swagger is configured for the Development environment. Use the actual URL printed by ASP.NET Core at startup rather than assuming a fixed port.

## Run the frontend

In a second terminal:

```powershell
cd frontend
npm ci
npm start
```

Open the local URL printed by Angular CLI (normally `http://localhost:4200`).

## Tests and verification

The repository now includes automated unit-test suites for both application layers.

**Backend (.NET 8 / xUnit)**

From the repository root:

```powershell
dotnet test backend/BackendSmartAIDashboard.sln --configuration Release
```

The `backend/Tests/Application.Tests` project covers request validation, authentication and user creation, AI job generation and summarization, job queries, document upload/storage rollback, document extraction, ownership checks, and document retrieval.

**Frontend (Angular 21 / Vitest)**

From the repository root:

```powershell
cd frontend
npm ci
npm test -- --watch=false
npm run build
```

Frontend tests cover HTTP service requests and failures, authentication state and guards, request interceptors, loading and snackbar services, Markdown sanitization, AI generation/summarization flows, document workflows, and shared UI components.

The `Application Quality Gates` GitHub Actions workflow runs the backend tests, frontend unit tests, and frontend production build for relevant pushes and pull requests. A green workflow confirms these automated checks only; it does not replace integration tests against PostgreSQL/Redis, browser-level end-to-end tests, or manual verification of external AI provider behavior.

## Current implementation limitations to keep in mind

- AI jobs are persisted in PostgreSQL, but dispatch currently uses an in-memory queue. Startup recovery mitigates some interruptions; it does not guarantee exactly-once processing.
- Uploaded documents are stored on the local filesystem, so deployment must account for writable persistent storage until the storage adapter is moved to object storage.
- PDF text extraction does not provide OCR for image-only/scanned pages.
- Runtime verification is still required for authentication, cross-user access boundaries, AI failure/retry behavior, document edge cases and UI update paths.

See [Stabilization Backlog](docs/STABILIZATION_BACKLOG.md) for the prioritized work list. Do not treat this project as production-ready until the security, reliability and end-to-end verification gates are completed.
