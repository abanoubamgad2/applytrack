# ApplyTrack

A small REST API for tracking job applications and the interviews that follow them.

I built it while job hunting. Applications, statuses and interview dates end up spread across
notes, bookmarks and a spreadsheet that gets awkward the moment you want to filter by status or
count what is still open. ApplyTrack is the tool I actually use for that, and it is small enough
to read in one sitting.

## What it does

- Register and log in with email and password. Passwords are hashed with PBKDF2-HMAC-SHA256
  (100,000 iterations, random salt per password), never stored as plain text. Login returns a
  JWT bearer token.
- Full CRUD for job applications: company, role title, job link, source, status, applied date,
  notes. Status is one of `Applied`, `Screening`, `Interview`, `Offer`, `Rejected`, `Withdrawn`.
- Interviews attached to an application: date and time, type (`Phone`, `Video`, `Onsite`), notes.
- Listing with filters: `status`, applied-date range (`from` / `to`), and paging.
- A stats endpoint that counts applications per status.
- Every signed-in user only ever sees their own data. Every query is scoped by the user id in
  the token.
- Validation errors and failures come back as ProblemDetails.
- Swagger UI in development.

## Stack

- .NET 9 / ASP.NET Core controllers
- EF Core 9 with SQLite (one `UseSqlite` call to swap the provider)
- JWT bearer authentication, PBKDF2 password hashing
- xUnit + `WebApplicationFactory` for integration tests
- Docker, docker compose, GitHub Actions

## Layout

Three projects, three jobs:

| Project | Holds |
| --- | --- |
| `src/ApplyTrack.Domain` | Entities, enums, and the two interfaces the API depends on (`IPasswordHasher`, `IJwtTokenGenerator`). No framework code. |
| `src/ApplyTrack.Infrastructure` | `AppDbContext`, EF configuration and migrations, the PBKDF2 hasher, the JWT generator. |
| `src/ApplyTrack.Api` | Controllers, request and response contracts, authentication setup, ProblemDetails, Swagger. |
| `tests/ApplyTrack.Api.Tests` | Integration tests that boot the real API through `WebApplicationFactory`. |

## Run it with dotnet

Needs the .NET 9 SDK.

```bash
dotnet restore
dotnet run --project src/ApplyTrack.Api
```

- API: http://localhost:5099
- Swagger UI: http://localhost:5099/swagger

The SQLite database (`applytrack.dev.db`) is created and migrated on startup.

## Run it with Docker

```bash
docker compose up --build
```

- API: http://localhost:8080
- The database file lives in the `applytrack-data` volume, so it survives restarts.

## Endpoints

| Method | Route | Auth | What it does |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | no | Create an account, returns a JWT |
| `POST` | `/api/auth/login` | no | Log in, returns a JWT |
| `GET` | `/api/applications` | yes | List your applications. Filters: `status`, `from`, `to`, `page`, `pageSize` |
| `POST` | `/api/applications` | yes | Create an application |
| `GET` | `/api/applications/{id}` | yes | Read one application |
| `PUT` | `/api/applications/{id}` | yes | Replace an application |
| `DELETE` | `/api/applications/{id}` | yes | Delete an application |
| `GET` | `/api/applications/stats` | yes | Counts per status |
| `GET` | `/api/applications/{id}/interviews` | yes | List the interviews of an application |
| `POST` | `/api/applications/{id}/interviews` | yes | Add an interview |
| `GET` | `/api/applications/{id}/interviews/{interviewId}` | yes | Read one interview |
| `PUT` | `/api/applications/{id}/interviews/{interviewId}` | yes | Replace an interview |
| `DELETE` | `/api/applications/{id}/interviews/{interviewId}` | yes | Delete an interview |
| `GET` | `/health` | no | Liveness check |

Dates are `yyyy-MM-dd`, timestamps are ISO 8601. Enums are sent and received as strings.

## Example

```bash
# register and keep the token
TOKEN=$(curl -s -X POST http://localhost:5099/api/auth/register \
  -H 'Content-Type: application/json' \
  -d '{"email":"me@example.com","password":"Password123"}' | jq -r .token)

# add an application
curl -s -X POST http://localhost:5099/api/applications \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"company":"Valeo","roleTitle":".NET Developer","source":"LinkedIn","status":"Applied","appliedDate":"2026-12-01","jobLink":"https://example.com/jobs/42"}'

# only the interviews, newest page size 10
curl -s "http://localhost:5099/api/applications?status=Interview&pageSize=10" \
  -H "Authorization: Bearer $TOKEN"

# counts per status
curl -s http://localhost:5099/api/applications/stats -H "Authorization: Bearer $TOKEN"
```

## Tests

```bash
dotnet test
```

34 integration tests run against the real API in memory, each test class on its own throwaway
SQLite database. They cover registration and login (including duplicate email, weak password,
wrong password, missing token), the application CRUD, filtering by status and date range,
paging, the stats endpoint, the interview CRUD, and the ownership rule: a second user can never
read, update, delete or count another user's data. Those requests return `404`, so the API does
not even confirm that someone else's record exists.

## Architecture decisions

The API layer owns HTTP only: binding, status codes, ProblemDetails, and pulling the user id out
of the token. The domain holds plain entities and enums plus the two interfaces it needs
(`IPasswordHasher`, `IJwtTokenGenerator`), so it has no dependency on EF Core or ASP.NET Core.
Infrastructure implements those interfaces and owns `AppDbContext`, the entity configuration and
the migrations. That split is what makes the tests cheap: `WebApplicationFactory` swaps the
connection string for a temporary database and nothing else has to change. Authorization is not a
filter or a policy, it is a `Where(application => application.UserId == userId)` on the single
query helper every endpoint starts from, which is easier to review than scattered checks. One
SQLite-specific detail: `DateTimeOffset` cannot be sorted in SQLite, so the model stores those
columns as UTC ticks on SQLite only (see `AppDbContext`), which keeps `ORDER BY` in the database.

## Development-only settings

`src/ApplyTrack.Api/appsettings.Development.json` holds the local connection string and a
throwaway JWT signing key, both marked development-only in the file. No secret is committed for
any other environment: set `Jwt__Key` and `ConnectionStrings__Default` as environment variables
or secrets. The API refuses to start when the key is missing or shorter than 32 characters, so a
misconfigured deployment fails at startup instead of on the first login.

## Known limits

- No refresh tokens, no roles, no email verification, no password reset.
- No rate limiting on login.
- SQLite suits a single instance; for anything bigger swap the provider and the connection string.
