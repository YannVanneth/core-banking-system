# CoreBankingSystem — Commit-by-Commit Engineering & Learning Guide

This folder documents **every commit** in `CoreBankingSystem` as a deep engineering study guide. For each commit, you'll find:

- **What was built** (exact files and concepts introduced)
- **Why it matters** (the real-world problem it solves in banking/backend engineering)
- **How it works** (internals and request/data flow)
- **Alternative approaches** (how many ways exist to solve the same problem, compared side by side, and why we picked ours)
- **Benefits & Trade-offs** (honest pros and cons so you know when to choose differently)

---

## Learning Roadmap by Commit

| # | Commit | File | Key Concepts Covered |
| :- | :--- | :--- | :--- |
| 01 | `d29da63` | [01-project-setup-and-architecture.md](./01-project-setup-and-architecture.md) | Clean Architecture (single-project vs multi-project), Feature Slices, Docker Compose + PostgreSQL 18, multi-stage Dockerfile, config & secrets layering |
| 02 | `6d388c7` | [02-domain-model-and-ef-core.md](./02-domain-model-and-ef-core.md) | Rich vs Anemic Domain Model, UUIDv7 keys, `Money` value object (`decimal`), Optimistic Concurrency (`ConcurrencyStamp`), Double-Entry Accounting, EF Core Fluent API vs Data Annotations, `IAppDbContext` vs Repository Pattern |
| 03 | `66cbaea` | [03-swagger-and-api-controllers.md](./03-swagger-and-api-controllers.md) | .NET 10 OpenAPI + Swagger UI options, Controllers vs Minimal APIs, DTOs vs Entities, `[Required]` vs `[property: Required]` on records, `[FromQuery]`/`[FromBody]` inference, `Idempotency-Key`, `PagedResult<T>`, Enum JSON conversion |
| 04 | `e012dbc` | [04-global-exception-handling.md](./04-global-exception-handling.md) | `IExceptionHandler` vs Custom Middleware vs Exception Filters, RFC 9110 `ProblemDetails`, HTTP status semantics (`400`/`404`/`409`/`422`/`499`/`501`/`500`), `traceId`, production error masking, log levels |
| 05 | *pending* | [05-security-authentication-and-hardening.md](./05-security-authentication-and-hardening.md) | Custom `User` + `RefreshToken` domain model, PBKDF2-SHA512 hashing & timing-attack mitigation, HS256 JWT + refresh token rotation & reuse detection, deny-by-default RBAC, `ICurrentUserService`, account lockout (`423`), sliding-window rate limiting (`429`), security headers, CORS, .NET 10 OpenAPI Bearer auth |

---

## How to Use These Docs

- Read them sequentially when reviewing how the system evolved from an empty scaffold to a working Core Banking API.
- Revisit the **Approaches Compared** tables before interviews or design reviews — knowing *why* an approach was chosen (and what you gave up) is what separates senior architecture decisions from boilerplate code.
