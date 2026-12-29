# 02 — Core Banking Domain Model & EF Core Persistence

- **Commit:** `6d388c7` — `feat: add core banking domain entities, EF Core persistence, and initial migration`
- **Date:** 2026-12-28
- **Key Files:**
  - `Domain/Entities/`: `BaseEntity.cs`, `Customer.cs`, `BankAccount.cs`, `Transaction.cs`, `LedgerEntry.cs`, `AuditLog.cs`
  - `Domain/ValueObjects/Money.cs`, `Domain/Enums/*.cs`, `Domain/Exceptions/*.cs`
  - `Application/Interfaces/IAppDbContext.cs`
  - `Infrastructure/Persistence/AppDbContext.cs`, `Configurations/*.cs`, `Migrations/20261228053218_InitialCreate.cs`, `Infrastructure/DependencyInjection.cs`

---

## 1. Rich Domain Model vs. Anemic Domain Model

### Why?
In banking, **invalid state must be impossible** — e.g., negative balances, withdrawing from a frozen account, closing an account with money left in it, or transferring from an account to itself. If entities are just plain bags of `{ get; set; }` properties, any service or developer can accidentally write `account.Balance = -500;` and bypass business rules.

### How It Works
Every entity in `Domain/Entities/` encapsulates its own state and invariants:
- **`private set` on all properties:** External code cannot mutate `Balance`, `Status`, or `Email` directly.
- **Controlled behavior methods:** `account.Deposit(amount)`, `account.Withdraw(amount)`, `account.Freeze()`, `account.Close()`, `customer.Activate()`, `transaction.MarkCompleted()`.
- **Static factory methods on `Transaction`:** `CreateDeposit`, `CreateWithdrawal`, `CreateTransfer` enforce that a deposit always has a `DestinationAccountId` (and `null` source), a withdrawal always has a `SourceAccountId`, and a transfer never has `source == destination`.
- **Private parameterless constructors (`private BankAccount() {}`):** Exists solely so EF Core can materialize rows via reflection without letting application code instantiate half-initialized entities.
- **`[GeneratedRegex]` source generators (`Customer.cs`, `BankAccount.cs`):** Compiles validation regexes at **build time** instead of runtime — zero regex compilation overhead and AOT-friendly.
- **Read-only backing fields (`private readonly List<BankAccount> _accounts = []`):** Exposed as `IReadOnlyCollection<BankAccount>` so callers cannot do `customer.Accounts.Add(...)` behind the entity's back.

### Approaches Compared (2 Approaches)

| Approach | How It Works | Pros | Cons |
| :--- | :--- | :--- | :--- |
| **1. Rich Domain Model / DDD (Chosen)** | Entities own validation, state transitions, and invariants (`private set`, domain methods). | Impossible to put an entity into an invalid state; rules live in one place; trivially unit-testable without a database. | Needs separate DTOs for JSON/API binding; requires EF Core backing-field config (`PropertyAccessMode.Field`). |
| **2. Anemic Domain Model** | Entities are plain POCOs with `public get; set;`; all rules live inside service classes. | Simple to start; maps directly to serializers. | Business rules scatter and duplicate across services; easy to forget a check in a new endpoint and corrupt financial state. |

**Why we chose Approach 1:** Core banking invariants (balances, account states, transaction lifecycles) are too critical to leave scattered across services.

---

## 2. Time-Ordered UUIDv7 Primary Keys (`BaseEntity.cs`)

### Why?
Every table needs a primary key that is globally unique, unguessable in URLs (preventing ID enumeration like `/customers/1`, `/customers/2`), and still fast for database B-Tree indexes.

### How It Works
`BaseEntity` sets `public Guid Id { get; protected set; } = Guid.CreateVersion7();` (introduced in .NET 9 / .NET 10) and EF Core configures `.ValueGeneratedNever()` so the application generates IDs before hitting the database.

### Approaches Compared (3 Approaches)

| Approach | Sortable / Index-Friendly? | Security (Enumeration) | Client-Generated Before DB Insert? |
| :--- | :--- | :--- | :--- |
| **1. UUIDv7 (Chosen)** | **Yes** — leading 48 bits are a Unix timestamp, so inserts append sequentially to PostgreSQL B-Tree indexes. | High (random lower bits; unguessable). | Yes — lets you link `Transaction.Id` and `LedgerEntry.TransactionId` in memory before `SaveChangesAsync()`. |
| **2. Random UUIDv4 (`Guid.NewGuid()`)** | **No** — random values cause B-Tree page splits, fragmentation, and extra disk I/O at scale. | High. | Yes. |
| **3. Auto-increment `int` / `bigint` (`IDENTITY`)** | **Yes** — smallest storage (4–8 bytes) and fastest joins. | Low — exposes total customer/transaction counts and enables ID guessing. | No — must round-trip to DB before knowing the parent ID. |

**Why we chose Approach 1:** UUIDv7 gives us the security and pre-insert ID generation of GUIDs *without* the B-Tree index fragmentation penalty of UUIDv4.

### Trade-offs
- **Trade-off:** 16 bytes vs 8 bytes for `bigint` (slightly larger indexes), and the leading timestamp reveals approximate creation time (acceptable for internal IDs; `CreatedAt` is already stored).

---

## 3. Monetary Representation: `decimal` + `Money` Value Object (`Money.cs`)

### Why?
Binary floating-point types (`float`, `double`) cannot accurately represent base-10 fractions like `0.1` (`0.1 + 0.2 == 0.30000000000000004`). In banking, floating-point rounding drift literally loses or invents money.

### How It Works
- All balances and amounts use C# `decimal` (base-10, 128-bit exact precision) mapped to PostgreSQL `numeric(18, 2)`.
- `Money` is a `readonly record struct` (stack-allocated, zero heap allocation, value equality) pairing `Amount` + `Currency`.
- Currency-aware rounding:
  - `Currency.Riel` (KHR) rounds to **0 decimal places** (`MidpointRounding.AwayFromZero`).
  - `Currency.Usd` (USD) rounds to **2 decimal places**.
- `Money.Add` / `Money.Subtract` explicitly reject mixing currencies (`Currency mismatch`).

### Approaches Compared (3 Approaches)

| Approach | How It Works | Pros | Cons |
| :--- | :--- | :--- | :--- |
| **1. `decimal` + `Money` Value Object (Chosen)** | Exact base-10 `decimal` (`numeric(18,2)` in Postgres) with currency-aware rounding. | Human-readable, exact arithmetic, native EF Core / PostgreSQL support. | Must apply currency rounding rules consistently. |
| **2. Minor Units as `long` (Cents)** | Store `$10.50` as `1050L`. | Fast integer math; impossible to have fractional cents. | Awkward when mixing 0-decimal currencies (KHR, JPY) with 2-decimal (USD) or 3-decimal (KWD) currencies. |
| **3. `double` / `float`** | IEEE 754 binary floating-point. | Fast hardware math. | **Never use for money** — silent precision corruption. |

---

## 4. Double-Entry Ledger (`LedgerEntry.cs`) & Immutability

### Why?
Updating a single `Balance` column on `bank_accounts` is not enough for a bank. If an auditor asks *"why is this account's balance $130?"*, you need an immutable, tamper-evident history of every debit and credit that explains every single cent.

### How It Works
- Every financial event creates a `Transaction` **and** corresponding `LedgerEntry` rows (`Debit` reduces customer liability balance; `Credit` increases it) storing `Amount`, `Currency`, and running `BalanceAfter`.
- A transfer between Account A and Account B writes **two balanced entries** (1 `Debit` on A + 1 `Credit` on B) linked to the same `TransactionId`.
- `LedgerEntry` and `AuditLog` have **no mutating methods** — they are append-only by design.

### Benefits & Trade-offs
- **Benefits:** Full auditability, instant account statements, ability to reconcile `SUM(Credits) - SUM(Debits) == Balance` to detect bugs or tampering.
- **Trade-offs:** More rows written per transaction (2× writes on transfers) and extra index storage (`ix_ledger_entries_account_created_at`).

---

## 5. Optimistic Concurrency Control (`ConcurrencyStamp`)

### Why?
Imagine Account A has `$100`. Two withdrawal requests of `$80` arrive at the exact same millisecond:
1. Request 1 reads `Balance = 100`.
2. Request 2 reads `Balance = 100`.
3. Request 1 writes `Balance = 20`.
4. Request 2 writes `Balance = 20` — **Lost Update! The customer just withdrew `$160` from a `$100` account!**

### How It Works
- `BankAccount` has `public Guid ConcurrencyStamp { get; private set; }` marked with `.IsConcurrencyToken()` in `BankAccountConfiguration`.
- Every balance or status change calls `MarkMutated()`, rotating `ConcurrencyStamp = Guid.NewGuid()`.
- EF Core generates:
  ```sql
  UPDATE bank_accounts
  SET "Balance" = @newBalance, "ConcurrencyStamp" = @newStamp
  WHERE "Id" = @id AND "ConcurrencyStamp" = @originalStamp;
  ```
- If another request updated the row first, `0 rows affected` → EF Core throws `DbUpdateConcurrencyException` → transaction rolls back safely!

### Approaches Compared (3 Approaches)

| Approach | How It Works | Pros | Cons |
| :--- | :--- | :--- | :--- |
| **1. Optimistic Concurrency Token (Chosen)** | Check version/stamp in `WHERE` clause on `UPDATE`; fail with `DbUpdateConcurrencyException` on conflict. | Zero DB row locks during reads; scales well under normal contention; DB-agnostic. | Under extreme contention on a single hot account (e.g., merchant settlement account), callers see `409 Conflict` and must retry. |
| **2. Pessimistic Locking (`SELECT ... FOR UPDATE`)** | Lock the row inside a DB transaction until `COMMIT`. | Guarantees serialized updates with no retries needed. | Holds DB locks longer; higher deadlock risk if multiple accounts are locked out of order. |
| **3. PostgreSQL `xmin` System Column** | Use Postgres's built-in transaction ID column as concurrency token (`UseXminAsConcurrencyToken`). | No extra `ConcurrencyStamp` column in schema. | PostgreSQL-specific (leaks DB concern into concurrency design). |

**Why we chose Approach 1:** Clean, explicit in the domain model, works across any relational DB, and pairs naturally with PostgreSQL's `CHECK ("Balance" >= 0)` constraint as a second line of defense.

---

## 6. EF Core Fluent API, DB Constraints & `IAppDbContext`

### Why?
Database constraints are your **last line of defense** even if a bug or manual SQL script bypasses application code.

### Key Choices in `Infrastructure/Persistence/Configurations/`
- **Fluent API (`IEntityTypeConfiguration<T>`) vs. Data Annotations:** Keeps `Domain/` 100% free of EF Core attributes (`[Table]`, `[Column]`, `[Index]`). `AppDbContext` auto-discovers all configurations via `ApplyConfigurationsFromAssembly(...)`.
- **Database `CHECK` constraints:** `ck_bank_accounts_balance_non_negative` (`"Balance" >= 0`), `ck_transactions_amount_positive` (`"Amount" > 0`), `ck_ledger_entries_balance_after_non_negative`.
- **Partial unique index:** `ux_customers_national_id` with `.HasFilter("\"NationalId\" IS NOT NULL")` allows multiple customers with `NULL` national ID while still enforcing uniqueness whenever a national ID *is* provided.
- **String-stored enums (`.HasConversion<string>()`):** Database rows show `'Active'`, `'Savings'`, `'Usd'` instead of opaque `1`, `2`, `3` — much safer for SQL debugging, BI queries, and enum reordering. *(Trade-off: slightly more bytes per row than `int`.)*
- **`DeleteBehavior.Restrict`:** Prevents accidental cascading deletes of customers/accounts that have financial history.
- **`IAppDbContext` vs. Generic Repository Pattern:**

| Approach | Pros | Cons |
| :--- | :--- | :--- |
| **1. `IAppDbContext` directly (Chosen)** | Full power of EF Core (`IQueryable`, `.Include()`, projections, `AsNoTracking()`, transactions) without leaky wrapper abstractions. | Application layer references `Microsoft.EntityFrameworkCore` abstractions. |
| **2. Generic Repository + Unit of Work (`IRepository<T>`)** | Completely hides EF Core from Application layer. | EF Core `DbSet<T>` + `DbContext` *already* implement Repository + Unit of Work; wrapping them often causes N+1 queries, bloated interfaces, or leaky `IQueryable` returns. |

**Why we chose Approach 1:** Avoids redundant boilerplate while keeping `AppDbContext` concrete implementation isolated in `Infrastructure`.
