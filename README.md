# CoreBankingSystem

A Core Banking System REST API built with **ASP.NET Core (.NET 10)** and **PostgreSQL 18**.

## Tech Stack

- **Runtime & Framework:** .NET 10 (`Microsoft.NET.Sdk.Web`) with OpenAPI (`Microsoft.AspNetCore.OpenApi`)
- **Database:** PostgreSQL 18 (`postgres:18-alpine`)
- **Containerization:** Docker & Docker Compose 

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://docs.docker.com/get-docker/)

## Getting Started

### 1. Configure Environment Variables

Copy the example environment file and update the credentials for your local setup:

```bash
cp .env.example .env
```
> **Note:** `.env` is ignored by Git (`.gitignore`) and Docker builds (`.dockerignore`) so local credentials are not committed or baked into images.

### 2. Start the Database

Launch PostgreSQL using Docker Compose:

```bash
docker compose up -d
```

Verify the container is healthy:

```bash
docker compose ps
```

### 3. Run the Application

Restore dependencies and start the API locally:

```bash
dotnet run
```

By default (configured in `Properties/launchSettings.json`), the API listens on:

- **HTTP:** `http://localhost:5197`
- **HTTPS:** `https://localhost:7051` (when running with the `https` profile: `dotnet run --launch-profile https`)
- **OpenAPI document (Development only):** `http://localhost:5197/openapi/v1.json`
- **Swagger UI (Development only):** `http://localhost:5197/swagger`

You can also test endpoints using `CoreBankingSystem.http` directly in JetBrains Rider or VS Code.

## Database Connection String

The connection string key `ConnectionStrings:DefaultConnection` is declared in `appsettings.json` (empty by default) and preconfigured for local development in `appsettings.Development.json`:

```text
Host=localhost;Port=5432;Database=core_banking;Username=cbs_user;Password=<your_password>
```

When running the API inside Docker Compose (by uncommenting the `corebankingsystem` service in `compose.yaml`), `ConnectionStrings__DefaultConnection` overrides it automatically using the `db` service hostname:

```text
Host=db;Port=5432;Database=core_banking;Username=cbs_user;Password=<your_password>
```

## Project Structure

The project uses a single-project Clean Architecture + Feature Slices layout with clear dependency direction (`Api` → `Application` → `Domain` ← `Infrastructure`):

```text
CoreBankingSystem/
├── Api/                                    # HTTP layer (Minimal APIs, filters, error handling)
│   ├── Endpoints/                          # Route groups (Customers, Accounts, Transfers, Ledger)
│   └── Middleware/                         # Global exception handling, correlation IDs, idempotency
├── Application/                            # Use cases, orchestration, validation, and contracts
│   ├── Common/                             # Shared DTOs, Result types, pagination
│   ├── Features/                           # Feature slices (OpenAccount, Deposit, Withdraw, Transfer)
│   └── Interfaces/                         # Abstractions (IAppDbContext, IUnitOfWork, repositories)
├── Domain/                                 # Core banking rules and invariants (zero external deps)
│   ├── Entities/                           # Customer, Account, Transaction, LedgerEntry
│   ├── Enums/                              # AccountStatus, TransactionType, LedgerEntryType
│   ├── Exceptions/                         # InsufficientFundsException, AccountFrozenException
│   └── ValueObjects/                       # Money, Currency, AccountNumber
├── Infrastructure/                         # Persistence and external system integrations
│   ├── Persistence/
│   │   ├── Configurations/                 # EF Core Fluent API entity configurations & constraints
│   │   └── Migrations/                     # EF Core database migrations
│   └── Services/                           # Audit logging, clock, outbox/messaging
├── Properties/
│   └── launchSettings.json                 # Local run profiles and ports
├── Program.cs                              # Application entry point, DI, and HTTP pipeline
├── CoreBankingSystem.csproj                # .NET 10 project definition and NuGet packages
├── CoreBankingSystem.slnx                  # Solution file
├── CoreBankingSystem.http                  # HTTP request file for local endpoint testing
├── appsettings.json                        # Base configuration and empty connection string key
├── appsettings.Development.json            # Local development overrides and DB connection string
├── compose.yaml                            # Docker Compose stack (PostgreSQL 18 + API template)
├── Dockerfile                              # Multi-stage Docker build for the ASP.NET Core API
├── .env                                    # Local environment variables (git-ignored)
├── .env.example                            # Environment variable template (committed)
├── .dockerignore                           # Files excluded from the Docker build context
├── .gitignore                              # Files excluded from Git tracking
└── README.md                               # Project documentation
```

> **Note:** Empty scaffolded directories include `.gitkeep` files so Git tracks the structure until code files are added. Separate test projects (e.g., `UnitTests` / `IntegrationTests`) can be added under a `Tests/` folder as features are implemented.

## Useful Commands

### Docker Compose

```bash
# Start services in the background
docker compose up -d

# Follow database logs
docker compose logs -f db

# Open a psql shell inside the running PostgreSQL container
docker compose exec db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'

# Stop and remove containers (preserves database volume)
docker compose down

# Stop and remove containers AND delete database data (destructive)
docker compose down -v
```

### .NET CLI

```bash
# Build the project
dotnet build

# Run with hot reload
dotnet watch run
```
