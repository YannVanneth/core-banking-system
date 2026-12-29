# 01 — Project Setup, Docker Compose & Clean Architecture Scaffold

- **Commit:** `d29da63` — `chore: initial project setup with Docker Compose, PostgreSQL 18, and Clean Architecture scaffold`
- **Date:** 2026-12-27
- **Key Files:** `CoreBankingSystem.csproj`, `CoreBankingSystem.slnx`, `Program.cs`, `Dockerfile`, `compose.yaml`, `appsettings.json`, `appsettings.Development.json`, `.env.example`, `.gitignore`, `.dockerignore`, `README.md`

---

## 1. Clean Architecture + Feature Slices (Single-Project Layout)

### Why?
Banking applications grow quickly in business complexity. Without clear boundaries, controllers end up executing raw SQL queries, validation gets duplicated, and changing a database or HTTP framework breaks business rules. Clean Architecture enforces a strict **dependency direction**:

```text
Api  ──▶  Application  ──▶  Domain  ◀──  Infrastructure
```

- **Domain** has zero external dependencies (pure C# business rules).
- **Application** orchestrates use cases using interfaces (like `IAppDbContext`).
- **Infrastructure** implements persistence/external integrations.
- **Api** handles HTTP transport, routing, and serialization.

### How It Works
Instead of creating 4 separate `.csproj` assemblies right away, we organized `Api/`, `Application/`, `Domain/`, and `Infrastructure/` as top-level folders inside one `.NET 10` project (`CoreBankingSystem.csproj`), using `.gitkeep` files to track empty directories until code is added.

### Approaches Compared (3 Common Ways)

| Approach | How It Works | When to Use |
| :--- | :--- | :--- |
| **1. Single-Project Clean Architecture (Chosen)** | One `.csproj` with `Api/`, `Application/`, `Domain/`, `Infrastructure/` folders and clear namespace discipline. | Solo/small teams, MVPs, fast iteration without project-reference boilerplate. |
| **2. Multi-Project Clean Architecture** | Separate `.csproj` per layer (`CoreBankingSystem.Domain.csproj`, `.Application.csproj`, `.Infrastructure.csproj`, `.Api.csproj`). | Medium/large teams where the compiler must strictly forbid `Api` from referencing `Infrastructure` internals or `Domain` from referencing EF Core. |
| **3. Classic 3-Tier / Transaction Script** | `Controllers/`, `Services/`, `Models/` (database-first or entity-centric) with no separate Domain layer. | Simple CRUD apps with minimal business invariants. |

**Why we chose Approach 1:** Faster builds, simpler DI/migrations (`dotnet ef` works without `--project`/`--startup-project` flags), and trivial to split into separate `.csproj` files later if the team grows.

### Benefits & Trade-offs
- **Benefits:** Clean mental model, fast build & refactor loop, zero ceremony for EF Core tooling, easy onboarding.
- **Trade-offs:** Layer boundaries are enforced by convention/code review rather than compiler errors (e.g., nothing physically stops `Domain` from referencing an `Infrastructure` namespace unless you add architecture tests like NetArchTest).

---

## 2. Containerized PostgreSQL 18 via Docker Compose

### Why?
"Works on my machine" database issues happen when developers run different PostgreSQL versions or local configs. A `compose.yaml` guarantees every developer runs the exact same **PostgreSQL 18 (`postgres:18-alpine`)** with identical ports, health checks, and persistent volumes.

### How It Works
In `compose.yaml`:
- `image: postgres:18-alpine` — lightweight Linux image.
- `env_file: - .env` — loads `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT` without hardcoding secrets in `compose.yaml`.
- `ports: - "127.0.0.1:${POSTGRES_PORT:-5432}:5432"` — binds **only to localhost (`127.0.0.1`)**, preventing accidental exposure on your LAN/Wi-Fi.
- `volumes: - cbs_pgdata:/var/lib/postgresql` — persists database data across `docker compose down` / `up` restarts.
- `healthcheck: pg_isready ...` — lets dependent containers wait until Postgres is actually accepting connections (`condition: service_healthy`), not just started.

### Approaches Compared (3 Common Ways)

| Approach | Pros | Cons |
| :--- | :--- | :--- |
| **1. Docker Compose + Named Volume (Chosen)** | Identical DB version everywhere, isolated, easy reset (`down -v`), zero host OS pollution. | Requires Docker daemon running. |
| **2. Local Native PostgreSQL Install** | Slightly lower memory overhead; no Docker needed. | Version drift across machines, harder to reset cleanly, conflicts with other local projects. |
| **3. Cloud Dev DB (Supabase / Neon / RDS)** | Zero local setup. | Needs internet, higher latency, risk of shared state collisions, potential cost. |

**Why we chose Approach 1:** Best balance of reproducibility, speed, and offline local development.

---

## 3. Multi-Stage Dockerfile & Non-Root User

### Why?
The `.NET SDK` image (~900 MB) contains compilers, MSBuild, and build tools you **never** want in production (larger attack surface, slower deploys). The `aspnet` runtime image (~220 MB) only has what's needed to run compiled DLLs.

### How It Works
In `Dockerfile`:
1. `base` stage (`mcr.microsoft.com/dotnet/aspnet:10.0`): sets `USER $APP_UID` (non-root user for container security) and exposes `8080`/`8081`.
2. `build` stage (`mcr.microsoft.com/dotnet/sdk:10.0`): copies **only** `CoreBankingSystem.csproj` first and runs `dotnet restore` **before** `COPY . .`.
   - *Why copy `.csproj` first?* Docker layer caching! If you edit `.cs` files without changing NuGet packages, Docker reuses the cached `dotnet restore` layer instead of re-downloading packages every build.
3. `publish` stage: runs `dotnet publish -c Release /p:UseAppHost=false`.
4. `final` stage: copies only the published output from `publish` into `base`.

### Benefits & Trade-offs
- **Benefits:** ~4× smaller final image, no SDK/source code shipped to prod, non-root runtime user, fast incremental Docker builds.
- **Trade-offs:** Slightly longer Dockerfile to maintain; debugging inside the container has fewer CLI tools installed.

---

## 4. Configuration & Secrets Layering

### Why?
Hardcoding credentials in git is one of the most common security leaks. ASP.NET Core uses a layered configuration pipeline where later sources override earlier ones:

```text
appsettings.json  ──▶  appsettings.{Environment}.json  ──▶  User Secrets (Dev)  ──▶  Environment Variables
```

### How It Works
- `appsettings.json` declares `"DefaultConnection": ""` (empty schema placeholder).
- `.env.example` documents required variables and is committed; `.env` is listed in `.gitignore` and `.dockerignore` so local secrets never leak into Git or Docker images.
- In Docker Compose, `ConnectionStrings__DefaultConnection` (double underscore `__` = nested JSON `:`) overrides `appsettings.json` automatically to switch `Host=localhost` to `Host=db`.

### Trade-off Learned Later in This Repo
Keeping a default password in tracked `appsettings.Development.json` caused a mismatch once `.env` was customized (`1234` vs `cbs_dev_password`). Using `dotnet user-secrets` for local dev overrides avoids both secret commits and password drift.
