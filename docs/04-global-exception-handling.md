# 04 — Global Exception Handling & RFC 9110 ProblemDetails

- **Commit:** `e012dbc` — `feat: add global exception handler with ProblemDetails responses`
- **Date:** 2026-12-29
- **Key Files:** `Api/Middleware/GlobalExceptionHandler.cs`, `Program.cs`

---

## 1. Why Global Exception Handling?

Without a global handler:
1. Every controller action ends up wrapped in repetitive `try { ... } catch (DomainException) ... catch (InsufficientFundsException) ...` boilerplate.
2. Unhandled exceptions either return an ugly HTML developer error page (in Development) or an empty `500` with no consistent JSON shape (in Production).
3. Worse, naive catch blocks accidentally leak SQL errors, stack traces, or internal file paths to attackers.

With a centralized handler, **Domain entities and Services simply throw meaningful exceptions** (`InsufficientFundsException`, `InvalidAccountStateException`, `DomainException`, `KeyNotFoundException`), and one place translates them into standardized **RFC 9110 `application/problem+json`** responses.

---

## 2. How It Works (`GlobalExceptionHandler.cs`)

In `Program.cs`:
```csharp
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
// ...
app.UseExceptionHandler(); // Registered FIRST in the HTTP pipeline
```

When an exception bubbles out of any controller, service, or downstream middleware:
1. `UseExceptionHandler()` catches it at the top of the pipeline.
2. It invokes `GlobalExceptionHandler.TryHandleAsync(httpContext, exception, ct)`.
3. Pattern matching (`MapException`) translates the exception type to an HTTP status code, title, detail, and optional structured extensions.
4. `IProblemDetailsService.TryWriteAsync(...)` writes a standardized RFC 9110 JSON payload (`Content-Type: application/problem+json`) including `type`, `title`, `status`, `detail`, `instance`, and `traceId`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.21",
  "title": "Insufficient Funds",
  "status": 422,
  "detail": "Account '...' has insufficient funds. Requested: 500 Usd, Available: 130 Usd.",
  "instance": "/api/v1/transactions/withdraw",
  "traceId": "00-bbde03e661a44b43318afb333132d8e7-0850288268e0fb69-00",
  "accountId": "...",
  "requestedAmount": 500,
  "availableBalance": 130,
  "currency": "Usd"
}
```

### Why `traceId` Matters
When a customer reports *"My transfer failed!"*, support asks for the `traceId` from the error response and searches logs/OpenTelemetry traces to find the exact server-side log entry in seconds — without ever exposing stack traces to the client.

---

## 3. HTTP Status Code Mapping Explained

| Exception | HTTP Status | Why This Status Code? |
| :--- | :--- | :--- |
| `InsufficientFundsException` | **422 Unprocessable Entity** | The JSON request is syntactically valid, but violates a business rule (not enough balance). Structured extensions let frontend apps display exact available vs. requested amounts. |
| `InvalidAccountStateException` | **409 Conflict** | The action conflicts with the current state of the resource (e.g., withdrawing from a `Frozen` or `Closed` account). |
| `DomainException` | **400 Bad Request** | Invalid domain input or business rule violation (e.g., currency mismatch, invalid format, same source & destination account). |
| `KeyNotFoundException` | **404 Not Found** | Referenced entity (e.g., `CustomerId`, `SourceAccountId`) does not exist. |
| `DbUpdateConcurrencyException` | **409 Conflict** | Optimistic concurrency token (`ConcurrencyStamp`) mismatched — another request modified the account simultaneously. Client should retry with fresh data. |
| `DbUpdateException` (`PostgresErrorCodes.UniqueViolation` = `23505`) | **409 Conflict** | Database unique index caught a race condition duplicate (e.g., two concurrent signups with the same email or duplicate `IdempotencyKey`). |
| `OperationCanceledException` (when `RequestAborted` is set) | **499 Client Closed Request** | Client disconnected mid-request — not a server bug! Logged as `Information` to prevent false `500` alerts. |
| `NotImplementedException` | **501 Not Implemented** | Clean signal for stubbed endpoints still under development. |
| Any other `Exception` | **500 Internal Server Error** | Shows `exception.Message` only in `Development`; returns generic `"An unexpected error occurred."` in Production so internal details never leak. |

### Log Level Separation
- **5xx errors** → `logger.LogError(exception, ...)` (triggers on-call alerts / monitoring).
- **4xx errors** → `logger.LogWarning(...)` (expected client or business-rule rejections shouldn't page engineers at 3 AM!).

---

## 4. Approaches Compared (4 Approaches)

| Approach | How It Works | Pros | Cons |
| :--- | :--- | :--- | :--- |
| **1. `IExceptionHandler` + `IProblemDetailsService` (Chosen — .NET 8/9/10)** | Native ASP.NET Core interface plugged into `UseExceptionHandler()`. Supports chaining multiple handlers. | Modern .NET standard, catches exceptions from both Controllers AND Minimal APIs AND middleware, built-in RFC 9110 `ProblemDetails`, clean DI. | Only available in .NET 8+. |
| **2. Custom Middleware (`try { await _next(ctx); } catch (Exception ex)`)** | Write a custom class with `InvokeAsync(HttpContext)`. | Works in all .NET versions; full manual control over response writing. | Must manually handle `Response.HasStarted`, diagnostic events, and `ProblemDetails` serialization (reinventing what `ExceptionHandlerMiddleware` already does). |
| **3. MVC `IExceptionFilter` / `ExceptionFilterAttribute`** | Runs inside the MVC action filter pipeline. | Has access to `ActionContext` / `ModelState`. | **Misses** exceptions thrown outside MVC (middleware, routing, Minimal APIs, auth). |
| **4. Result Pattern (`Result<T, Error>`) instead of Exceptions** | Services return `Result.Failure(Error)` instead of throwing exceptions for expected business errors; global handler only catches true unexpected `500`s. | Zero exception stack-unwinding overhead; makes failure modes explicit in method signatures. | More boilerplate across every service/controller method; requires discipline so domain methods don't mix throwing and returning `Result`. |

**Why we chose Approach 1:** Idiomatic .NET 10, zero boilerplate in controllers, handles all pipeline layers (not just MVC), and pairs seamlessly with our Domain entities that already throw typed `DomainException` subclasses.

### Benefits & Trade-offs
- **Benefits:** Consistent RFC 9110 error contract across all 30 endpoints, zero `try/catch` clutter in controllers, safe production error masking, clean observability via `traceId` and separated log levels.
- **Trade-offs:** Using exceptions for expected business failures (`InsufficientFundsException`) has minor CPU cost from stack unwinding compared to a `Result<T>` pattern — negligible for typical banking throughput, though high-frequency trading/matching engines prefer `Result<T>`.
