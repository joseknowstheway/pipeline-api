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

---

## Chunk 3 — JWT Authentication (Register / Login)

**What I built:** `/api/auth/register` and `/api/auth/login`. Register hashes
the password with bcrypt and persists the user; both endpoints return a signed
JWT plus its expiry. A `TokenService` builds tokens; an `AuthService` holds the
register/login logic; `JwtOptions` carries config via the options pattern.

**Key concepts:**

- **bcrypt for password storage.** Passwords are never stored or compared in
  plaintext — `BCrypt.HashPassword` produces a salted, deliberately *slow* hash,
  and `BCrypt.Verify` checks a candidate against it. Slowness is the point: it
  makes brute-forcing a leaked hash table expensive. The salt is embedded in the
  hash string, so identical passwords still produce different hashes.

- **What a JWT actually is.** Three base64 parts: header, claims (`sub` = user
  id, `email`, `jti`, `exp`), and an HMAC-SHA256 signature over the first two,
  keyed by our secret. It is **signed, not encrypted** — anyone can read the
  claims, but nobody can forge or tamper with them without the key. That's why
  the `sub` claim is a user id, never a password.

- **Stateless auth.** The server stores no session. Each request carries its own
  proof of identity in the token; the API just validates the signature and
  expiry. That's what makes the design horizontally scalable — any instance can
  serve any request with no shared session store.

- **The options pattern.** `JwtOptions` is bound from the `Jwt` config section
  and injected as `IOptions<JwtOptions>`. Services get a typed object instead of
  reaching into `IConfiguration` with magic-string keys.

- **Token generation is separated from auth logic.** `TokenService` knows how to
  mint a JWT; `AuthService` knows the rules of registering and logging in. Either
  can change without touching the other, and `AuthService` is trivially testable
  with a fake `ITokenService`.

- **Account-enumeration defense.** Login throws the *same* "Invalid email or
  password" whether the email is unknown or the password is wrong. Revealing
  "no such email" would let an attacker discover which addresses have accounts.

- **Middleware order.** `UseAuthentication()` (establish *who you are* from the
  token) must run before `UseAuthorization()` (decide *what you may do*). Reversed,
  every `[Authorize]` endpoint returns 401 because identity isn't set yet.

**Verified live:** register → 200 + JWT; login → 200 + JWT; wrong password and
duplicate email currently throw (surfacing as raw 500s) — Chunk 6 maps those to
401/400 with clean bodies.

**Interview question to expect:** *"Is a JWT encrypted? Can the client read it?"*
— Answer: not encrypted, only signed. The client can decode and read every claim;
what it can't do is change a claim or forge a new token without the signing key.
So put identifiers in it, never secrets.

---

## Chunk 4 — Contacts CRUD

**What I built:** the six contact endpoints (list, get-one, create, update,
change-stage, delete), all behind `[Authorize]`, all scoped to the caller. A
`ContactService` holds the logic; the controller stays thin; DTOs define the
wire shape.

**Key concepts:**

- **The owner id comes from the token, not the request.** `GetUserId()` reads
  the `sub` claim off the validated JWT. The client never sends its own id, so it
  can't ask for someone else's data by changing a field. Every service call takes
  `ownerId` and every query filters on it — defense in depth, enforced at the
  data layer.

- **DTOs in, DTOs out — never the entity.** `CreateContactDto`/`UpdateContactDto`
  control what a client may *send* (no `OwnerId`, no `Stage`, no `Id` — so a
  client can't over-post and hijack ownership). `ContactResponseDto` controls
  what goes *out* (no `OwnerId`, no internal fields). The entity stays internal.

- **The controller stays thin.** Each action reads the user id, calls one service
  method, and returns a status code. No business logic, no EF. That's what keeps
  the service unit-testable without spinning up HTTP.

- **Correct REST semantics.** `POST` returns `201 Created` with a `Location`
  header via `CreatedAtAction`. `PUT`/`PATCH`/`DELETE` return `204 No Content`.
  `PATCH .../stage` is a partial update of a single field, distinct from a full
  `PUT` replacement.

- **Route constraints.** `{id:int}` rejects non-numeric ids at routing time with
  a 404 before the action ever runs — the action body never sees garbage input.

- **PageSize is clamped** in `ContactsQueryParams` (max 50). A client can't ask
  for a million rows in one page and exhaust the server.

- **Same exception for "missing" and "not mine."** `GetByIdAsync` throws
  `KeyNotFoundException` whether the contact doesn't exist or belongs to another
  user — because the owner-scoped query returns null in both cases. The caller
  can't tell the difference, which is the point (see Chunk 6: this becomes a 404,
  never a 403, so IDs can't be enumerated).

**Interview question to expect:** *"How do you stop user A from reading user B's
contacts by guessing an id?"* — Answer: the id of the owner is taken from the
signed token, and every repository query filters `WHERE OwnerId = @me`. A guessed
id for someone else's contact simply returns no row, surfaced as a 404. There is
no code path where the owner id comes from client input.

---

## Chunk 5 — Notes Endpoints

**What I built:** notes nested under a contact —
`GET/POST /api/contacts/{id}/notes` and `DELETE .../notes/{noteId}` — in a
separate `NotesController`, with a `NoteService` that gates every operation on
contact ownership.

**Key concepts:**

- **Ownership verified at the service layer, not just the route.** Every note
  operation first calls `EnsureOwnedContactAsync(contactId, ownerId)`. The route
  being `[Authorize]` only proves you're *some* logged-in user; it does not prove
  the contact in the URL is *yours*. Knowing another user's contact id must not
  let you read or attach notes to it — so the check lives in the service where the
  business rule belongs.

- **Nested resource routing.** Notes have no independent existence — a note is
  always "a note *of a contact*." The URL `contacts/{id}/notes` models that
  containment, and the controller's route template carries `contactId` into every
  action.

- **Deliberate N+1 avoidance.** Fetching a contact *with* its notes uses
  `GetByIdWithNotesAsync`, which does `Include(c => c.Notes)` — one SQL query with
  a join brings the contact and all its notes together. The naive alternative
  (load the contact, then query notes; or worse, loop a list of contacts querying
  notes each time) is the classic **N+1 problem**: 1 query for the list + N more,
  one per row. `Include` collapses that to a single round trip.

- **Cascade delete pays off here.** Deleting a contact removes its notes
  automatically (configured in Chunk 1) — the notes endpoints never have to
  clean up after a contact deletion.

**Interview question to expect:** *"What's the N+1 problem and where could it have
bitten you?"* — Answer: it's firing one query per row of a result set instead of
one query for the whole set. It would bite when returning a contact with its
notes: without `Include`, EF would lazily (or manually) fetch notes per contact.
I used eager loading with `Include` so the contact-with-notes read is a single
query.

---

## Chunk 6 — Global Error Handling and Validation

**What I built:** a `GlobalExceptionHandler` (implementing `IExceptionHandler`)
that turns every unhandled exception into one consistent JSON shape, registered
via `AddExceptionHandler` + `UseExceptionHandler`. Plus the validation attributes
on the DTOs that `[ApiController]` turns into automatic 400s.

**Key concepts:**

- **Exception-to-status mapping in one place.** The services throw *meaningful*
  exceptions (`KeyNotFoundException`, `UnauthorizedAccessException`,
  `ArgumentException`) and stay ignorant of HTTP. The handler is the single seam
  that maps those to 404 / 401 / 400. Services don't return `IActionResult`; they
  speak in domain terms, and the edge translates.

- **A 500 never leaks internals.** Any *unmapped* exception becomes a generic
  `"An unexpected error occurred."` with status 500. The real exception — message,
  stack trace — goes to the logs, never the response body. Leaking internal error
  detail is an information-disclosure vulnerability.

- **The handler is authoritative in every environment.** I call
  `app.UseExceptionHandler()` instead of relying on the HTML developer exception
  page, so API consumers get the same JSON shape in dev and prod. Verified live:
  a wrong password returns `{"status":401,...}` in Development, not a stack trace.

- **Validation is declarative and automatic.** `[Required]`, `[EmailAddress]`,
  `[StringLength]`, `[Phone]` on the DTOs are enforced by `[ApiController]` before
  the action body runs. An invalid payload returns a 400 with a field-by-field
  `errors` map — no manual `ModelState` checks anywhere.

- **Two different 400 shapes, by design.** Model-validation failures use the
  framework's RFC-9110 `ProblemDetails` (`errors` keyed by field). Business-rule
  failures I raise myself (`ArgumentException`, e.g. an invalid stage) use my
  handler's `{status,error,path}` shape. Both are 400; they come from different
  layers.

**Interview question to expect:** *"What does your API return when something
unexpected throws, and why?"* — Answer: a generic 500 with no internal detail in
the body, while the full exception is logged server-side. Mapped domain
exceptions get specific codes (404/401/400); everything else is a deliberately
opaque 500 so we never disclose internals to a caller.

---

## Chunk 7 — Unit Tests

**What I built:** 16 xUnit tests over `ContactService` and `AuthService`, using
Moq for the dependencies and FluentAssertions for readable assertions. They run
in ~1 second with no database and no HTTP server.

**Key concepts:**

- **Why the repository pattern pays off here.** Because services depend on
  interfaces, each test injects a `Mock<IContactRepository>` / `Mock<IUserRepository>`.
  There is zero infrastructure — no SQLite file, no migrations, no fixtures. A
  failing test points unambiguously at the service logic, never at the database.

- **Why mock instead of the EF in-memory provider.** The in-memory provider
  silently behaves differently from real SQL (some LINQ that translates fine to
  SQL throws in-memory, and vice-versa). Mocking the interface tests *my* logic,
  not EF's query translation — which is what unit tests should isolate.

- **Arrange / Act / Assert** structure in every test, with `_sut` ("system under
  test") naming so it's obvious which object is exercised vs. which are stand-ins.

- **Verifying interaction, not just return value.** The most important assertion
  is often the `Verify(... Times.Never)`: e.g. `CreateAsync` with a duplicate
  email must throw *and* never call `AddAsync`/`SaveChangesAsync`. That proves the
  guard short-circuits before any write. Asserting the throw alone wouldn't catch
  a bug that throws *after* persisting.

- **Both happy and failure paths.** Every method has a success test and a test for
  each meaningful failure (not owned, missing, duplicate, invalid stage, wrong
  password, unknown email). Failure behavior is behavior too.

- **The password test asserts the security property directly:** the persisted
  `User.PasswordHash` is *not* the raw password and is non-empty — proving bcrypt
  ran. Login tests use a real bcrypt hash so `Verify` actually exercises.

**Interview question to expect:** *"How do you test a service that talks to a
database without a database?"* — Answer: the service depends on a repository
*interface*, so the test injects a mock with `Setup`/`ReturnsAsync` for the reads
and `Verify` for the writes. No DB, no HTTP — the whole suite runs in about a
second, which is what keeps it run-on-every-save fast.

---

## Chunk 8 — Docker, Swagger, CI, and Polish

**What I built:** a multi-stage `Dockerfile`, a `docker-compose.yml`, the Swagger
"Authorize" button for JWTs, a GitHub Actions CI pipeline, startup auto-migration,
and the README.

**Key concepts:**

- **Multi-stage Docker build.** The `build` stage uses the full SDK image to
  compile and `dotnet publish`; the final stage copies only the published output
  into the slim ASP.NET *runtime* image. The shipped image carries no compiler or
  source — smaller and a smaller attack surface.

- **Startup migration.** On boot the app runs `Database.Migrate()`, so a fresh
  clone or a brand-new container comes up with a ready schema and zero manual
  `dotnet ef` steps. That's what makes `docker-compose up` truly one-command.

- **Config via environment variables.** `docker-compose.yml` injects `Jwt__Key`,
  `ConnectionStrings__Default`, etc. as env vars (the `__` maps to nested config
  keys). This is the production pattern — secrets come from the platform, never
  from committed files.

- **Swagger Authorize button.** The `AddSecurityDefinition`/`AddSecurityRequirement`
  pair makes Swagger UI prompt for a JWT and attach it as a Bearer header on every
  call — so the whole protected API is demoable from the browser in seconds.
  (Swashbuckle is pinned to 6.x; the 10.x line moved to OpenAPI v2 with breaking
  namespace changes.)

- **CI on every push/PR.** GitHub Actions restores, builds in Release, and runs
  the tests on `ubuntu-latest`. A red check on a PR blocks a broken merge; the
  green badge in the README is a credibility signal to anyone browsing the repo.

**Interview question to expect:** *"Why a multi-stage Dockerfile?"* — Answer: to
keep the runtime image free of the SDK and source. You build with the SDK image,
then copy just the publish output into the runtime-only image. Smaller image,
faster pulls, less to attack.

---

## The 60-Second Pitch

> "It's a contact-and-pipeline REST API in ASP.NET Core 8 — JWT auth, EF Core, a
> three-layer architecture (controllers → services → repositories), and a unit
> suite with xUnit and Moq. The service layer depends on repository *interfaces*,
> so the tests mock them and run in a second with no database. Data is scoped to
> the authenticated user off the JWT, and cross-user access returns a 404 rather
> than a 403 so ids can't be enumerated. One `docker-compose up` brings it up with
> Swagger and a ready database."

**Lead design decision:** repository pattern → testable services with no DB.
**Trade-off to volunteer:** enum stored as a string (readability over a few bytes).
**Three-minute demo:** register → login → Authorize in Swagger → create contact →
PATCH stage → add note → list with `?search=&stage=&page=`.
