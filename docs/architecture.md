# Architecture

Municipality Issue Management System — one solution, two web applications, one shared backend.

Status: **backend complete** — the ten delivery phases plus the 2026-11-21 CQRS read-model and
`Issue.Description` pass (§6.1, and implementation-context.md §1). Domain aggregates, application
services and 61 project routes exist and are probe-verified. The two Vue frontends are still the Phase-1
scaffold; see [frontend-implementation-context.md](frontend-implementation-context.md) for what they must
add.

## 1. Shape of the solution

```
Municipality.slnx
├── src/
│   ├── Common/
│   │   ├── Municipality.Domain.Shared        enums, role names, localization, error codes
│   │   ├── Municipality.Domain               aggregate roots, domain services, data seeders, DB migration service
│   │   ├── Municipality.EntityFrameworkCore  the single DbContext, configurations, migrations
│   │   └── Municipality.DbMigrator           console host: migrates + seeds the central database
│   ├── Citizen/
│   │   ├── Municipality.Citizen.Application.Contracts   citizen DTOs + citizen permission definitions
│   │   ├── Municipality.Citizen.Application             citizen use cases
│   │   ├── Municipality.Citizen.HttpApi                 citizen controllers / module
│   │   └── Web                                          Vue 3 + Vite single page application
│   ├── Admin/
│   │   ├── Municipality.Admin.Application.Contracts     staff DTOs + staff permission definitions
│   │   ├── Municipality.Admin.Application               staff use cases, role and permission seeding
│   │   ├── Municipality.Admin.HttpApi                   admin controllers / module
│   │   └── Web                                          Vue 3 + Vite single page application
│   ├── Municipality.HttpApi.Host             composition root: both applications in one process
│   └── Municipality.HttpApi.Client           HTTP client proxies for both contract assemblies
└── test/
    ├── Municipality.TestBase                 ABP integrated-test harness
    ├── Municipality.Domain.Tests
    ├── Municipality.Application.Tests        authorization matrix tests live here
    ├── Municipality.EntityFrameworkCore.Tests
    └── Municipality.HttpApi.Client.ConsoleTestApp
```

Domain, Domain.Shared and EntityFrameworkCore exist **once**. There is no per-application copy, and
`Citizen.Application` and `Admin.Application` are separate assemblies that never reference each other.

## 2. Hosting arrangement

The brief allowed either two API hosts or one documented shared host. **One shared host is used**:
`Municipality.HttpApi.Host` depends on both application modules and registers each assembly's
conventional controllers under its own route prefix:

| Concern | Value |
| --- | --- |
| Citizen use cases | `/api/citizen/...` |
| Admin use cases | `/api/admin/...` |
| Framework endpoints | `/api/abp/...`, `/connect/...`, `/Account/...`, `/swagger` |

```csharp
options.ConventionalControllers.Create(typeof(MunicipalityCitizenApplicationModule).Assembly, o => o.RootPath = "citizen");
options.ConventionalControllers.Create(typeof(MunicipalityAdminApplicationModule).Assembly,   o => o.RootPath = "admin");
```

Why this shape: the two frontends stay independent applications with their own builds and their own
OIDC clients, while authorization, the login page, OpenIddict, auditing and the database are
configured once. A second host would duplicate all of that without buying isolation — isolation
already comes from the separate assemblies and separate permission groups.

Consequences to respect in later phases:

- A citizen use case must be implemented in `Citizen.Application`, never in `Admin.Application`.
  The route prefix is a naming convention, not a security boundary; permissions are.
- `Municipality.HttpApi.Host` is the only process that references both application layers.
- The DbMigrator also references both application layers, because the permission-granting seed
  contributors are defined there and `IPermissionManager.SetAsync` needs the definitions to exist.

## 3. Allowed dependency directions

```
Domain.Shared  <-  Domain  <-  EntityFrameworkCore
Domain.Shared  <-  Citizen.Application.Contracts  <-  Citizen.Application  <-  Citizen.HttpApi
Domain.Shared  <-  Admin.Application.Contracts    <-  Admin.Application    <-  Admin.HttpApi
Citizen.Application  /  Admin.Application  <-  HttpApi.Host  ,  DbMigrator
```

Forbidden, and enforced only by review at the moment:

- `Citizen.Application` → `Admin.Application` (or the reverse).
- Any `Application.Contracts` → `Application`, `Domain` → `Application`, `Domain` → EF Core.
- `Web` projects referencing C# projects. They talk to the API over HTTP only.
- Both application layers referencing an aggregate's repository that belongs to the *other* layer's
  use case; repositories are injected at aggregate boundaries only.

## 4. Identity, roles and permissions

Multi-tenancy is **off** (`MultiTenancyConsts.IsEnabled = false`); there is no `TenantId` anywhere.
Every tenant-related package the template would have wired is absent.

Seven roles, defined once in `MunicipalityRoleNames` (Domain.Shared) and created as static roles by
`MunicipalityRoleDataSeedContributor` (Admin.Application) through `RoleManager<IdentityRole>`:

`SuperAdmin`, `Ministry`, `Governorate`, `Municipality`, `Supervisor`, `Employee`, `Citizen`.

Two permission groups, one per audience, each with a parent permission per area and leaf
permissions per operation:

- `MunicipalityCitizen` — 5 leaves: Issues (Create, View), Categories (View),
  Notifications (View, MarkAsRead).
- `MunicipalityAdmin` — 26 leaves: Issues (View, SetPriority, AssignTeam, SubmitResolution,
  MarkWorkReady, Verify, RejectResolution, RequestSupport), Teams (View, Create, Update,
  ManageMembers, AssignSupervisor), Organizations (View, Create, Update), Categories (View, Manage),
  SupportRequests (View, Create, Accept, Reject, Fulfill), Reports (View),
  Notifications (View, Manage).

The intended grant matrix, asserted by `RoleAndPermissionSeedTests`:

| Role | MunicipalityAdmin grants | MunicipalityCitizen grants |
| --- | --- | --- |
| SuperAdmin | all 26 | all 5 |
| Ministry | Issues.View, Organizations.View, SupportRequests.{View,Accept,Reject,Fulfill}, Reports.View, Notifications.View — 8 | — |
| Governorate | Issues.View, Organizations.View, Teams.View, Categories.View, SupportRequests.{View,Create,Accept,Reject,Fulfill}, Reports.View, Notifications.View — 11 | — |
| Municipality | Issues.{View,SetPriority,AssignTeam,Verify,RejectResolution,RequestSupport}, Teams.{View,Create,Update,ManageMembers,AssignSupervisor}, Organizations.View, Categories.View, SupportRequests.{View,Create}, Reports.View, Notifications.{View,Manage} — 18 | — |
| Supervisor | Issues.{View,SubmitResolution}, Teams.View, Categories.View, Notifications.View — 5 | — |
| Employee | Issues.{View,MarkWorkReady}, Teams.View, Notifications.View — 4 | — |
| Citizen | — | all 5 |

Workflow rules encoded in that matrix: only `Municipality` sets priority, assigns teams, verifies or
rejects resolutions; only `Supervisor` submits a resolution; `Employee` may report that the field
work is ready for review (`Issues.MarkWorkReady`) and nothing else about an issue — that report is a
notification to the supervisor, never a status change; only `Ministry`/`Governorate` accept or
fulfil support requests; organization-tree and category maintenance is held by SuperAdmin alone.

`Notifications.Manage` is granted (Municipality, SuperAdmin) but no endpoint reads it today: the
notification surface only ever touches the caller's own rows. It stays defined as the hook for an
future administrative notification task; nothing is allowed by it yet.

`MunicipalityAdminPermissionDataSeedContributor` and
`MunicipalityCitizenPermissionDataSeedContributor` write the matrix explicitly. No role receives a
permission by inheritance or by a "grant everything" shortcut.

> Framework behaviour worth knowing: ABP's own `PermissionDataSeedContributor` grants **every**
> defined permission to the template's built-in `admin` role. That role is separate from the seven
> application roles and is not part of the design; do not assign business users to it.

## 5. Authentication

OpenIddict runs inside the host (non-tiered template). Both frontends are **public** OIDC clients
using authorization code + PKCE and refresh tokens, registered by
`OpenIddictDataSeedContributor` from the DbMigrator's `OpenIddict:Applications` section:

| Client | Redirect | Post-logout |
| --- | --- | --- |
| `Municipality_Citizen_Web` | `http://localhost:5173/authentication/callback` | `http://localhost:5173/` |
| `Municipality_Admin_Web` | `http://localhost:5174/authentication/callback` | `http://localhost:5174/` |

No client secret exists for either — a browser bundle cannot keep one. PKCE is mandatory for public
clients, enforced by OpenIddict itself.

Signing and encryption use the project certificate `src/Municipality.HttpApi.Host/openiddict.pfx`
in Development as well as Production (see local-development.md §4 for why).

CORS: the host allows the origins listed in `App:CorsOrigins` with credentials, which is what lets
the two SPAs call `/api/...` cross-origin.

An unauthenticated request to `/api/...` answers **401**, never a redirect. The Account module
registers the identity cookie as the default challenge scheme, whose built-in behaviour is a 302 to
`/Account/Login` — correct for browser pages, useless to an SPA that expects to see "your token
expired". `MunicipalityHttpApiHostModule.ConfigureAuthentication` post-configures that cookie
handler so the redirect is suppressed for `/api` paths and replaced by a bare 401. Pages outside
`/api` keep the login redirect.

## 6. Persistence

One `MunicipalityDbContext` in `Common/Municipality.EntityFrameworkCore` maps ABP framework
aggregates (Identity, Permission Management, Setting Management, Feature Management, auditing) plus
the application's own aggregates as they arrive. SQL Server (LocalDB instance `CityIMS`) holds the
single central database `Municipality`. `dotnet-ef` generated the `Initial` migration; schema and
seed data are applied only through `Municipality.DbMigrator`.

Tests run against in-memory SQLite (`AbpUnitTestSqliteDatabase`), so a test never touches LocalDB.

Sixteen `App*` tables exist today: the five Phase-2 organization/team tables plus
`AppCategories`, `AppSubCategories`, `AppIssues`, `AppIssueImages`, `AppIssueTeamAssignments`,
`AppIssueStatusHistories`, `AppIssuePriorityHistories`, `AppResolutionAttempts`,
`AppResolutionAttachments`, `AppSupportRequests`, `AppNotifications`.

Three things the schema does that a reader should not have to rediscover:

- **Geography lives on the organization.** `AppOrganizations` carries `BoundaryWkt` plus the four
  envelope columns. The envelope is what the citizen locator filters on — a `geography` column is
  only compared after the cheap rectangle test, because LocalDB evaluates the spatial function per
  row. A point resolves to at most one municipality; overlapping boundaries are refused at write time.
- **Filtered unique indexes carry the invariants the database must enforce**, so an ended
  assignment or a verified attempt never blocks a live one: one current organization binding per
  user and one current team per employee (`[EndedAt] IS NULL`), one current supervisor per team and
  one current team per supervisor, a unique category name and a unique sub-category name per category
  (`[IsDeleted] = 0`), a unique team name per municipality, a unique tracking number, at most one
  open resolution attempt per issue (`[Status] = 1`, i.e. Submitted) and at most one open support
  request per issue per sending organization. Any DML against these tables needs
  `SET QUOTED_IDENTIFIER ON`, which is not sqlcmd's default.
- **Uploads are stored in the database through ABP BlobStoring** (`container.UseDatabase()`), in
  `AbpBlobs` under the container `municipality-files`, with keys the server chooses:
  `issues/{issueId}/{images|resolutions}/{fileId}`. Nothing outside `IFileStorage` touches them, and
  the caller-supplied file name is only ever metadata on the row, never part of the key.

### 6.1 Read models: projected reads, aggregate writes

Added with the CQRS pass (2026-11-21), recorded in [cqrs-read-model-audit.md](cqrs-read-model-audit.md).
The rule the whole backend now follows:

- **A write loads the aggregate.** `*Manager` → `FindWithDetailsAsync` → aggregate method → save. No
  projection is ever used to mutate, and no business rule moved out of the aggregate.
- **A read projects the columns its endpoint answers with.** Two query stores exist, one per table that
  was paying for whole aggregates on reads: `IIssueQueryStore` and `IOrganizationQueryStore`. The
  interfaces and their row types (`IssueListRow`, `IssueDetailRow`, `OrganizationScopeRow`, … — plain
  `sealed record`s with init-only properties, no behaviour, no workflow rules) live in
  `Municipality.Domain`, **not** in the EntityFrameworkCore project, because the application assemblies
  reference Domain and Contracts only. The implementations (`EfCoreIssueQueryStore`,
  `EfCoreOrganizationQueryStore`) live with the other EF Core classes.
- Every store method is `AsNoTracking()` and ends in a `Select`. The mappers in the application layer
  (`IssueDtoMapper`, `CitizenIssueDtoMapper`) now hold presentation logic only — no queries — and the
  DTOs in Contracts did not change.
- Both stores implement ABP's `IUnitOfWorkEnabled`, the marker ABP's own repositories carry. Without it a
  caller that is not an application service (e.g. `ICurrentUserScope` used directly) has no ambient unit
  of work and `IDbContextProvider` refuses to create a `DbContext`. This was found by the EF Core test
  suite, not by the HTTP probes.
- Small reads that a store would not improve stayed repository reads with `AsNoTracking()` added —
  notifications, teams, assignments, categories. No generic repository, no MediatR, no `IQueryHandler`
  abstraction, no `CQRS/` folder, no SQL view, no read table, no second database. Views and read tables
  have written re-entry criteria in the audit (§7, §8) and none of them is met yet.

## 7. Frontends
Vue 3 + Vite + TypeScript, hand-written: there is no official ABP Vue startup template, and the
brief specified Vue with the fallback decided in favour of building the wiring ourselves. Each app
contains:

- `src/config.ts` — API origin and OIDC client id from Vite env vars.
- `src/api/http.ts` — fetch wrapper that attaches the bearer token and converts ABP
  problem-details responses into `ApiError`.
- `src/auth/userManager.ts`, `src/auth/session.ts` — `oidc-client-ts` code+PKCE flow and the
  reactive session state (identity, roles, server-granted permissions for this application group).
- `src/router/index.ts`, `src/views/HomeView.vue`, `src/views/CallbackView.vue`.

The permission list rendered by `HomeView` comes from
`GET /api/abp/application-configuration` → `auth.grantedPolicies`, filtered to the application's own
group. It is display only: **authorization is decided by `[Authorize]` on the server**. No UI
element is a security control.

## 8. HTTP surface conventions (Phases 3–10)

61 project-owned method routes are published — 52 under `/api/admin`, 9 under `/api/citizen` —
generated from the application services by ABP's conventional controllers, plus ABP's own
`/api/identity`, `/api/account`, `/api/abp/*` endpoints.

**Multipart uploads are the one exception to the generated surface.** A conventional controller binds
its input DTO from the request body, so a `multipart/form-data` POST to one is refused with an
empty-body 415. Two explicit controllers exist for exactly that reason:

- `CitizenIssueUploadsController` — `POST /api/citizen/citizen-issues` (`CreateIssueWithFilesForm`)
- `ResolutionUploadsController` — `POST /api/admin/issues/submit-resolution`

Each builds the same DTO the application service validates and wraps every `IFormFile` in an
`IRemoteStreamContent` adapter. Because the generated route would then collide with the explicit one,
the two application-service methods they call — `CitizenIssuesAppService.CreateAsync` and
`IssuesAppService.SubmitResolutionAsync` — carry `[RemoteService(IsEnabled = false)]`; without it
Swagger refuses to start with a "Conflicting method/path combination" error. The consequence is that
**those two operations are multipart-only**: a report with no photos is the same POST with an empty
`images` part, which is what the probes do. Downloads stay on the generated surface as
`GET /api/admin/issues/image?issueId=&imageId=`,
`GET /api/admin/issues/resolution-attachment?issueId=&attemptId=&attachmentId=` and the citizen
`image` twin, and return `FileContentDto`.

**Error codes to statuses.** `ConfigureExceptionStatusCodes` in the host maps 28 of the 48 declared
`Municipality:*` codes: `RecordNotFound` → 404, the workflow refusals → 409, the request-shape
refusals → 400. Everything unmapped leaves as **403**, because ABP's default for
`UserFriendlyException` is 403. That is deliberate for the identity/permission refusals and an open
gap for the rest; see implementation-context.md §5 for the full audit and the proposed remaps.
Nothing was remapped without the requirements owner deciding it.

Two rules a probe verified rather than assumed:

- An out-of-scope id and a missing id answer byte-identically (same 404 body, same code) for issues
  and organizations, so a denial never confirms existence.
- `IssueTeamMismatch` is only reachable for an unscoped (SuperAdmin) caller: for a Municipality
  caller, `EnsureTeamInScopeAsync` answers 404 first, which is the intended behaviour.
