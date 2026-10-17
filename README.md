# Municipality Issue Management System

A city issue reporting and resolution platform: citizens report municipal issues, the responsible
municipality routes each issue to a team, supervisors submit resolutions, and the workflow is
verified and closed by the municipality.

One solution, two web applications, one shared backend — built on ABP Framework 10.7.0 / .NET 10.

| Document | Contents |
| --- | --- |
| [docs/architecture.md](docs/architecture.md) | Project layout, hosting decision, dependency rules, roles and the permission matrix, authentication, persistence, frontends |
| [docs/local-development.md](docs/local-development.md) | Prerequisites, LocalDB, secrets, certificates, build/test/migrate/run commands, verification queries, known noise |
| [docs/implementation-context.md](docs/implementation-context.md) | Decisions made with the requirements owner, deviations from the brief, fixed business rules, what exists, what Phase 2 must add |

Business requirements live in `../Municipality_Issue_Management_AI_Handoff.md` and remain the source
of truth.

## Current state

**Phase 1 — solution foundation — is complete and verified.** The layered ABP solution exists in the
`Common` / `Citizen` / `Admin` shape, multi-tenancy is off, the seven application roles and the
two-group permission matrix are seeded and covered by 16 passing tests, one shared API host exposes
`/api/citizen` and `/api/admin`, both Vue SPAs sign in through OpenIddict (authorization code +
PKCE) and display the server's authorization decisions, and the database is created and migrated by
`Municipality.DbMigrator`.

No domain entities, use cases or feature screens exist yet. Phase 2 is Organizations and Teams.

## Layout

```
src/Common/{Domain.Shared, Domain, EntityFrameworkCore, DbMigrator}   shared, used once
src/Citizen/{Application.Contracts, Application, HttpApi, Web}
src/Admin/{Application.Contracts, Application, HttpApi, Web}
src/Municipality.HttpApi.Host      composition root for both applications
test/{TestBase, Domain.Tests, Application.Tests, EntityFrameworkCore.Tests, ...}
```

## Quick start

```bash
sqllocaldb create CityIMS 17.0 -s                       # or point at your own SQL Server
dotnet restore Municipality.slnx
dotnet build Municipality.slnx
dotnet run --project src/Common/Municipality.DbMigrator # create + seed the database
dotnet run --project src/Municipality.HttpApi.Host      # API + login page
(cd src/Citizen/Web && npm install && npm run dev)      # http://localhost:5173
(cd src/Admin/Web   && npm install && npm run dev)      # http://localhost:5174
```

Before the first run, create `src/Municipality.HttpApi.Host/appsettings.secrets.json` from
`appsettings.example.json` (certificate and encryption passphrases) and make sure
`openiddict.pfx` is present — see [docs/local-development.md](docs/local-development.md) §§3–4.

```bash
dotnet test Municipality.slnx                           # 16 tests
```

If the shared login page renders without styling after a fresh clone, run `abp install-libs` in the
solution root; `wwwroot/libs` is gitignored.
