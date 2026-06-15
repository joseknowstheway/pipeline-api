# PipelineAPI — Concept Walkthrough

Interview-prep companion to the codebase. One section per build chunk. Each
section answers: *what did I build, why did I build it that way, and what is the
question an interviewer would ask about it?*

---

## Chunk 1 — Entities, DbContext, and Migrations

**What I built:** three EF Core entities (`User`, `Contact`, `Note`), a
`PipelineStage` enum, and the `AppDbContext` that maps them to SQLite tables via
a code-first migration.

**Key concepts:**

- **Code-first migrations.** I describe the schema as C# classes; `dotnet ef
  migrations add` diffs the model against the last snapshot and generates the SQL
  to get from one to the other. The database is a build artifact of the code, not
  a hand-maintained thing the code has to match.

- **The enum stored as a string** (`HasConversion<string>()`). The column holds
  `"Lead"`, `"Won"`, etc. instead of `0`, `3`. I trade a few bytes for a database
  that's readable without a lookup table, and the enum still enforces the valid
  set at compile time — a client can't persist `"Leed"`.

- **Composite unique index on `(Email, OwnerId)`**, not a global unique `Email`.
  Email is unique *per user*, because this is a multi-tenant model: two
  salespeople can each have `john@acme.com` in their own pipeline. A global
  constraint would wrongly forbid that.

- **Cascade deletes** configured in `OnModelCreating`. Deleting a contact deletes
  its notes; deleting a user deletes their contacts (which cascade to notes). One
  DB operation, no orphan rows, no app-level cleanup code.

**Interview question to expect:** *"Why store the enum as a string instead of an
int?"* — Answer: readability of the raw data at the cost of a little storage,
with compile-time validity preserved by the enum. At this scale the storage cost
is irrelevant; the debugging convenience of reading the DB directly is not.

---

## Chunk 2 — Repository Layer

**What I built:** an interface + implementation per aggregate
(`IUserRepository`, `IContactRepository`, `INoteRepository`), registered in DI as
`Scoped`. Every EF Core query in the whole app lives in these three files.

**Key concepts:**

- **The repository pattern as a seam.** Services depend on the *interface*, never
  on `AppDbContext`. That seam is what lets the service layer be unit-tested with
  a mocked repository and no database (Chunk 7 cashes this in). It also means
  swapping SQLite for SQL Server touches only this layer.

- **Deferred execution.** In `GetPagedAsync`, every `.Where(...)`, `.OrderBy(...)`,
  `.Skip/.Take` builds an **expression tree** — no SQL runs. SQL only fires on
  `await ...CountAsync()` and `await ...ToListAsync()`, and each fires exactly
  one query. So the filter, the stage filter, the sort, and the page are composed
  in C# and translated into a *single* SQL statement that does the work in the
  database, not in app memory.

- **The owner filter is the security boundary.** `GetPagedAsync` and
  `GetByIdAsync` both start every query with `Where(c => c.OwnerId == ownerId)`.
  A user physically cannot load another user's rows — the isolation is in the
  query, not bolted on afterward.

- **Server-side pagination.** `Skip((page-1)*pageSize).Take(pageSize)` becomes
  `LIMIT/OFFSET` in SQL. We never load the full table into memory and slice it —
  the database returns just the page.

- **`Scoped` lifetime.** One repository instance per HTTP request, sharing that
  request's `DbContext`. Not `Singleton` (the `DbContext` isn't thread-safe and
  tracks per-request state) and not `Transient` (we want all repos in a request
  to share one unit of work so `SaveChangesAsync` commits them together).

**Interview question to expect:** *"Walk me through what SQL runs when you fetch
page 2 of a filtered, sorted contact list."* — Answer: two queries total — one
`COUNT(*)` with the WHERE clause for the total, one `SELECT ... WHERE ... ORDER
BY ... LIMIT 10 OFFSET 10`. Everything before the awaits is expression-tree
composition; nothing hits the DB until the awaited call.
