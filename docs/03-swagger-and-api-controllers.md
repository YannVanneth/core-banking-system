# 03 — Swagger UI, API Controllers, DTOs & Model Binding

- **Commit:** `66cbaea` — `feat: add Swagger UI and core banking API controllers with service stubs`
- **Date:** 2026-12-29
- **Key Files:**
  - `CoreBankingSystem.csproj`, `Program.cs`, `README.md`
  - `Api/Endpoints/`: `CustomerController.cs`, `BankAccountController.cs`, `TransactionController.cs`, `LedgerController.cs`, `AuditLogController.cs`
  - `Application/Common/PagedResult.cs`, `Application/Common/Dtos/*.cs`
  - `Application/Interfaces/I*Service.cs`, `Application/Features/*Service.cs`, `Application/DependencyInjection.cs`

---

## 1. Swagger UI in .NET 10 (`Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore.SwaggerUI`)

### Why?
In .NET 9 and .NET 10, Microsoft removed `Swashbuckle.AspNetCore` from the default Web API template and introduced first-party `Microsoft.AspNetCore.OpenApi`, which serves raw OpenAPI 3.1 JSON at `/openapi/v1.json` — **without** a visual UI. Developers still need an interactive UI to explore schemas and test requests in the browser.

### How It Works
In `Program.cs`:
```csharp
builder.Services.AddOpenApi(); // Generates OpenAPI 3.1 spec at /openapi/v1.json

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "CoreBankingSystem API v1");
    });
}
```
- `Swashbuckle.AspNetCore.SwaggerUI` (UI-only package) serves static Swagger UI assets at `/swagger` and configures `/swagger/index.js` to load `/openapi/v1.json`.
- Gated inside `if (app.Environment.IsDevelopment())` so internal API documentation is never exposed in production.

### Approaches Compared (4 Approaches)

| Approach | How It Works | Pros | Cons |
| :--- | :--- | :--- | :--- |
| **1. `Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore.SwaggerUI` (Chosen)** | First-party .NET 10 spec generator + Swashbuckle's UI middleware only. | Zero duplicate OpenAPI generator; supports OpenAPI 3.1 natively; minimal package footprint; official Microsoft .NET 10 recommendation. | Fewer legacy Swashbuckle-specific schema filter plugins (uses .NET's `IOpenApiDocumentTransformer` instead). |
| **2. Full `Swashbuckle.AspNetCore` (`AddSwaggerGen` + `UseSwagger` + `UseSwaggerUI`)** | Swashbuckle generates `/swagger/v1/swagger.json` and serves UI. | Familiar to .NET 6/8 developers; huge ecosystem of Swashbuckle plugins/annotations. | Redundant with `Microsoft.AspNetCore.OpenApi`; historically lagged behind .NET 9/10 `Microsoft.OpenApi` upgrades. |
| **3. `Scalar.AspNetCore`** | Modern interactive API docs UI pointing at `/openapi/v1.json`. | Sleek modern UI, code snippet generation (curl, C#, JS), great OpenAPI 3.1 support. | Less universally recognized than classic Swagger UI if team specifically wants `/swagger`. |
| **4. `NSwag.AspNetCore`** | Generates OpenAPI spec + Swagger/ReDoc UI + C#/TypeScript client codegen. | Strong built-in typed client generation. | Heavier dependency footprint than needed for simple interactive docs. |

**Why we chose Approach 1:** Cleanest fit with .NET 10's built-in `AddOpenApi()` without throwing away or duplicating the native OpenAPI generator.

---

## 2. Controllers vs. Minimal APIs

### Why?
Every HTTP request needs routing, parameter binding, validation, and OpenAPI metadata. We built 5 REST controllers aligned with the 5 domain aggregates (`/api/v1/customers`, `/api/v1/accounts`, `/api/v1/transactions`, `/api/v1/ledger`, `/api/v1/audit-logs`), keeping `Ledger` and `AuditLogs` strictly **read-only (`GET` only)**.

### Approaches Compared (3 Approaches)

| Approach | Pros | Cons |
| :--- | :--- | :--- |
| **1. Attribute-Routed `[ApiController]` (Chosen)** | Automatic `ModelState` 400 validation, familiar OOP structure, clean grouping per resource, rich `[ProducesResponseType]` OpenAPI metadata. | Slightly more per-request framework overhead than Minimal APIs; controllers can grow large if logic leaks into them. |
| **2. Minimal APIs (`app.MapGroup` + `MapGet`/`MapPost`)** | Fastest startup & throughput, AOT-friendly, concise vertical slices. | Built-in DataAnnotations validation is more recent/less automatic; requires careful organization so `Program.cs` doesn't become a mess. |
| **3. FastEndpoints / REPR Pattern** | One class per endpoint (strict Single Responsibility), high performance, built-in FluentValidation. | Third-party framework lock-in and extra learning curve. |

**Why we chose Approach 1:** You already started with `CustomerController`, and `[ApiController]` provides automatic `400 Bad Request` validation (`ProblemDetails`) out of the box.

---

## 3. Request/Response DTOs vs. Exposing Domain Entities Directly

### Why?
Earlier, `CustomerController.Create(Customer customer)` tried to bind the `Customer` domain entity directly. That breaks for **three** big reasons:
1. **Deserialization failure:** `Customer` has `private set` on all properties and a `private Customer()` constructor — `System.Text.Json` cannot populate it from JSON.
2. **Over-posting / Mass Assignment vulnerability:** Exposing an entity lets attackers send `"status": "Active"` or `"balance": 999999` in a `POST` body!
3. **API Coupling & Circular References:** `Customer.Accounts` → `BankAccount.Customer` creates a reference cycle in JSON serialization, and changing an internal DB column breaks API clients.

### How It Works
- Separate immutable `sealed record` DTOs in `Application/Common/Dtos/`:
  - **Inputs:** `CreateCustomerRequest`, `UpdateCustomerProfileRequest`, `OpenBankAccountRequest`, `DepositRequest`, `TransferRequest`, etc.
  - **Outputs:** `CustomerResponse`, `BankAccountResponse`, `TransactionResponse`, `LedgerEntryResponse`, `AuditLogResponse`, plus generic `PagedResult<T>`.
- Notice we separated `PUT /{id}/profile` and `PUT /{id}/contact` + explicit state endpoints (`POST /activate`, `/suspend`, `/close`, `/freeze`, `/unfreeze`, `/block`) rather than one generic `PUT /customers/{id}` — this mirrors the real banking domain state machine and prevents accidental overwrites.

### Benefits & Trade-offs
- **Benefits:** Eliminates over-posting attacks, decouples external API contract from internal DB schema, prevents circular JSON errors, produces clean Swagger schemas.
- **Trade-offs:** More files and manual mapping (`ToResponse(...)`) between entities and DTOs. *(Worth it — explicit static mapping is faster, compile-time checked, and easier to debug than reflection-based AutoMapper.)*

---

## 4. Model Binding Rules (`[FromQuery]`, `[FromBody]`, `[FromRoute]`, `[FromHeader]`)

### How `[ApiController]` Infers Binding Sources
When you decorate a controller with `[ApiController]`, ASP.NET Core uses strict inference rules if you omit binding attributes:

| Parameter Type | Default Inferred Source | Gotcha |
| :--- | :--- | :--- |
| **Simple type** (`int`, `string`, `Guid`, `enum`, `DateTimeOffset`) in route template `{id}` | `[FromRoute]` | Route constraints like `{id:guid}` return `404` automatically for invalid GUIDs. |
| **Simple type** NOT in route template | `[FromQuery]` | Adding `[FromQuery]` explicitly still improves readability. |
| **Complex type** (`class`, `record`, `struct`) | **`[FromBody]`** | **Major gotcha on `GET`!** If you pass a filter object to `[HttpGet]` *without* `[FromQuery]`, ASP.NET Core looks in the JSON body and fails with `415 Unsupported Media Type`! |
| **Headers** | Never inferred automatically | Must explicitly use `[FromHeader(Name = "Idempotency-Key")]`. |

---

## 5. Positional `record` Validation Gotcha: `[Required]` vs `[property: Required]`

### What We Learned the Hard Way (Caught During Live E2E Testing!)
In C#, a positional record parameter generates **both** a constructor parameter and a public init-only property:
```csharp
public sealed record CreateCustomerRequest(
    [Required] string FullName           // targets constructor parameter
);
```
- When we initially wrote `[property: Required]` on positional record parameters, **ASP.NET Core MVC threw a `500 InvalidOperationException` at runtime**:
  > *"Record type 'CreateCustomerRequest' has validation metadata defined on property 'NationalId' that will be ignored. 'NationalId' is a parameter in the record primary constructor and validation metadata must be associated with the constructor parameter."*
- **Why?** ASP.NET Core MVC's `DefaultModelMetadataProvider` validates **primary constructor parameters** of positional records and intentionally throws if you put validation attributes on `[property: ...]` so they aren't silently ignored during model binding!
- **Rule to remember:**
  - On a **positional `record`** used in ASP.NET Core controllers → put `[Required]`, `[StringLength]`, `[Range]` directly on the parameter (NO `property:` prefix).
  - On a **class or non-positional record** with explicit properties → put `[Required]` on the property as usual.

---

## 6. Key API Design Decisions

### `Idempotency-Key` Header on Financial Writes
- `POST /api/v1/transactions/deposit`, `/withdraw`, `/transfer`, and `/{id}/reverse` require `[FromHeader(Name = "Idempotency-Key"), Required]`.
- **Why?** Mobile apps and networks drop connections after the server already committed a payment. Without an idempotency key, retrying a `$500` transfer charges the customer **twice**. With an idempotency key, retries safely return the original result.

### `JsonStringEnumConverter` (`Program.cs`)
- Added `options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())`.
- **Why?** Sending/receiving `"Usd"`, `"Riel"`, `"Savings"`, `"Active"` is self-documenting in JSON and Swagger UI, unlike opaque numbers `1`, `2`, `3`.
- **Trade-off:** Renaming a C# enum member becomes a breaking API change (which actually forces good API versioning discipline!).

### `PagedResult<T>` & Query Clamping
- Every list endpoint (`GET /api/v1/customers`, `/accounts`, `/transactions`, `/ledger`, `/audit-logs`) enforces `[Range(1, int.MaxValue)] int page = 1` and `[Range(1, 100)] int pageSize = 20`.
- **Why?** Unbounded `SELECT *` endpoints can crash your API and PostgreSQL memory (DoS vector) once tables reach millions of ledger rows.

### `AddApplication()` DI Extension (`Application/DependencyInjection.cs`)
- Mirrors `Infrastructure/DependencyInjection.cs` (`AddInfrastructure()`), keeping `Program.cs` clean and modular.
- Services are registered as **`Scoped`** (one instance per HTTP request) because they depend on `IAppDbContext` (`AppDbContext` is also `Scoped` — never inject a `Scoped` `DbContext` into a `Singleton` service, which causes captive dependency bugs and thread-safety crashes!).
