# Implementation context

Read this before writing Phase 2. It records the decisions that were made with the requirements
owner, the places where the implementation deliberately differs from the original brief, and what
Phase 1 did **not** build.

Source of business truth: `../Municipality_Issue_Management_AI_Handoff.md`. Do not redesign what it
fixes; the list in §3 restates the load-bearing parts.

## 1. Decisions taken with the user, not by the implementer

| Question | Decision | Effect |
| --- | --- | --- |
| Frontend | **Vue, hand-built.** No official ABP Vue startup template exists, so the two `Web` projects are Vite/Vue 3 apps written from scratch and the auth, permission and theme wiring is ours. | `src/Citizen/Web`, `src/Admin/Web`; the brief's own escape clause ("unless … the selected compatible ABP template establishes a different agreed frontend choice") was exercised in favour of Vue. |
| API hosting | **One shared host.** `Municipality.HttpApi.Host` composes both application modules, routes split by `/api/citizen` and `/api/admin`. | Fewer projects, one auth setup; isolation comes from assemblies + permission groups instead of processes. See architecture.md §2. |
| Database | **A fresh LocalDB instance `CityIMS`.** The pre-existing `(localdb)\MSSQLLocalDB` may hold other data, so it was left alone after its Windows-auth logins failed. | Connection strings reference `(localdb)\CityIMS`; nothing was deleted. |
| Phase 1 scope | Approved to implement: solution, projects, module wiring, seeding, docs. | Domains entities/aggregates are still out of scope. |

## 2. Deviations from the brief's literal tree

The brief allowed adapting names and layout to the official template. What changed and why:

- `src/Host/Municipality.HttpApi.Host` and `Municipality.HttpApi.Client` sit at `src/` rather than
  `src/Host/`, because the host also carries the framework's own pages, health checks and `wwwroot`
  from the template. The solution folders in `Municipality.slnx` present `/src/Common`,
  `/src/Citizen`, `/src/Admin`, `/src/Host` regardless.
- The brief listed a `Municipality.Web` per application; instead each application has `Web`
  (`src/Citizen/Web`, `src/Admin/Web`) with no C# project behind it — they are static SPA builds
  served by Vite, not Razor hosts.
- `Municipality.HttpApi.Client` is shared (one assembly with proxies for both contract assemblies),
  since nothing in Phase 1 needs separate client assemblies.
- ABP Studio metadata (`Municipality.abpmdl`, `.abpsln`, per-project `.abppkg`) was rewritten for the
  moved projects; 17 package paths verified to resolve.

## 3. Fixed business rules that constrain Phase 2+

Restated from the requirements so they are not accidentally "improved":

- No ABP multi-tenancy, no `TenantId` on any entity; one central application and database.
- Seven roles only: SuperAdmin, Ministry, Governorate, Municipality, Supervisor, Employee, Citizen.
- Hierarchy Ministry → Governorate → Municipality → Teams; employees belong to teams, and the
  **Municipality assigns a team, never an individual employee**.
- `Issue` is the core aggregate root and owns `IssueImage`, `ResolutionAttempt` and
  `ResolutionAttachment`. `SupportRequest` is an independent aggregate.
- Status machines are as documented (Issue: Pending → InProgress → AwaitingVerification → Completed;
  ResolutionAttempt: Submitted → Rejected → Approved; SupportRequest: Pending → Accepted → Fulfilled
  / Rejected). Transitions are methods on the aggregate, never booleans set from a DTO.
- A **Supervisor submits** a resolution and the **Municipality approves or rejects** it — reflected
  in the permission matrix and asserted by tests.
- Notifications are in-app only.
- Repositories exist at aggregate boundaries; application services expose use cases, not
  unrestricted CRUD.
- The current citizen is taken from ABP's `ICurrentUser`, never from a `citizenId` sent by the
  browser. Data scope (which rows a Municipality/Governorate user may see) is enforced server-side;
  the Vue apps never enforce authorization, they only hide things.

## 4. What exists today

**Common**

- Domain.Shared: `IssueStatus`, `IssuePriority`, `ResolutionAttemptStatus`, `OrganizationType`,
  `SupportRequestStatus`, `SupportRequestPriority`, `MunicipalityRoleNames`; localized display names
  for every permission in `Localization/Municipality/en.json`.
- Domain: template scaffolding only (`MunicipalityDbMigrationService`, settings, OpenIddict seeding).
  **No aggregates yet.**
- EntityFrameworkCore: shared `MunicipalityDbContext` with framework mappings and one `Initial`
  migration. No application tables yet.
- DbMigrator: migrates and seeds roles, the permission matrix and the OIDC clients.

**Citizen / Admin contracts**: permission groups and definitions, `MunicipalityCitizen`/
`MunicipalityAdmin` app-service base classes. **No DTOs or use cases yet.**

**Admin.Application**: `MunicipalityRoleDataSeedContributor` (creates the seven static roles via
`RoleManager<IdentityRole>`, because `IdentityRole.Name`/`NormalizedName` have
`protected internal set` and repository-level creation cannot normalize them correctly), and the two
permission-granting seed contributors holding the explicit matrix.

**Frontends**: session/auth/API plumbing described in architecture.md §7 and nothing else — one
status screen per app. No issue forms, no lists, no workflow UI.

**Tests**: 16 passing. 13 of them are the authorization baseline
(`RoleAndPermissionSeedTests` + the EF Core subclass), which assert seeded roles, the exact per-role
grant sets, and the workflow splits (verify/reject only for Municipality, submit only for
Supervisor, support-request decisions only for Ministry/Governorate, organization and category
maintenance only for SuperAdmin).

## 5. Verification actually performed

| Check | Result |
| --- | --- |
| `dotnet build Municipality.slnx` | succeeded, 0 errors |
| `dotnet test Municipality.slnx` | 16 passed, 0 failed, 0 skipped |
| `Municipality.DbMigrator` | "Successfully completed host database migrations." |
| `AbpRoles`, `AbpPermissionGrants`, `OpenIddictApplications` in SQL | 7 roles; grant counts 29/18/11/7/5/4/3; 2 public SPA clients with correct redirect URIs |
| Host startup on `http://localhost:5000` | `/api/abp/application-configuration` → 200 |
| Citizen SPA at 5173 | page load → API reachable → sign in → PKCE authorize → ABP login page → callback → signed-in view with role-filtered permissions |
| Admin SPA at 5174 | same flow, plus a working sign-out round trip |
| `npm run build` in both web folders | type-check clean, bundles emitted |

Two failures were found and fixed during that verification, both worth remembering:

1. `dotnet dev-certs https --check` reports an unusable certificate store, and `/connect/authorize`
   threw `CryptographicException: Keyset does not exist` while signing the identity token. Fixed by
   signing with the project `openiddict.pfx` in Development too (architecture.md §5).
2. The template placed `CertificatePassPhrase` and `StringEncryption:DefaultPassPhrase` directly in
   a committable `appsettings.json`. Moved to the gitignored `appsettings.secrets.json`, with
   `appsettings.example.json` added, `**/appsettings.secrets.json` added to `.gitignore`, and
   `CopyToPublishDirectory=Never` on the secrets file.

## 6. Open items handed to Phase 2

1. No domain entities, so there are no domain-invariant tests yet; the brief asked for both. They
   belong with the aggregates (`Issue` status transitions, `ResolutionAttempt` ownership,
   `Organization` hierarchy depth, `SupportRequest` independence).
2. `Citizen` accounts are ABP Identity users; the requirements' "citizen" concept has no profile
   aggregate yet. Decide in Phase 2 whether a citizen needs one.
3. GIS: the requirements call for spatial queries. `MunicipalityDbContext` has no geography
   properties and the SQL Server spatial types are not exercised yet — needs a design decision on
   `dotnet-ef` + `Microsoft.SqlServer.Types` handling before the first location field is added.
4. File storage: the cloud-storage abstraction is not implemented; `IssueImage` and
   `ResolutionAttachment` depend on it.
5. Auditing and the notification infrastructure are the framework defaults; nothing application
   specific exists yet.
6. The two `Web` projects are not referenced by any C# project and are not published by any
   pipeline. Decide later whether they are served by the host's `wwwroot`, by static hosting, or by
   containers.

## 7. Next phase

**Phase 2 — Organizations and Teams**: `Organization` aggregate (Ministry/Governorate/Municipality
self-reference, type from `OrganizationType`), `Team` and team membership under a Municipality, the
EF Core mappings and migration, application services for the Municipality's team management use
cases, and the scope checks that follow from the hierarchy — with tests at each layer, then the
Admin screens that consume them.
