# Architecture

Municipality Issue Management System — one solution, two web applications, one shared backend.

Status: **Phase 1 (solution foundation) complete.** No domain entities, application services or use
case screens exist yet; see [implementation-context.md](implementation-context.md) for what the next
phase must add.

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

- `MunicipalityCitizen` — `Issues.Create`, `Issues.View`, `Notifications.View`,
  `Notifications.MarkAsRead`.
- `MunicipalityAdmin` — Issues (View, SetPriority, AssignTeam, SubmitResolution, Verify,
  RejectResolution, RequestSupport), Teams (View, Create, Update, ManageMembers, AssignSupervisor),
  Organizations (View, Create, Update), Categories (View, Manage), SupportRequests (View, Create,
  Accept, Reject, Fulfill), Reports (View), Notifications (View, Manage).

The intended grant matrix, asserted by `RoleAndPermissionSeedTests`:

| Role | MunicipalityAdmin grants | MunicipalityCitizen grants |
| --- | --- | --- |
| SuperAdmin | all 25 | all 4 |
| Ministry | Issues.View, Organizations.View, SupportRequests.{View,Accept,Reject,Fulfill}, Reports.View — 7 | — |
| Governorate | Issues.View, Organizations.View, Teams.View, Categories.View, SupportRequests.{View,Create,Accept,Reject,Fulfill}, Reports.View, Notifications.View — 11 | — |
| Municipality | Issues.{View,SetPriority,AssignTeam,Verify,RejectResolution,RequestSupport}, Teams.{View,Create,Update,ManageMembers,AssignSupervisor}, Organizations.View, Categories.View, SupportRequests.{View,Create}, Reports.View, Notifications.{View,Manage} — 18 | — |
| Supervisor | Issues.{View,SubmitResolution}, Teams.View, Categories.View, Notifications.View — 5 | — |
| Employee | Issues.View, Teams.View, Notifications.View — 3 | — |
| Citizen | — | all 4 |

Workflow rules encoded in that matrix: only `Municipality` sets priority, assigns teams, verifies or
rejects resolutions; only `Supervisor` submits a resolution; only `Ministry`/`Governorate` accept or
fulfil support requests; organization-tree and category maintenance is held by SuperAdmin alone in
Phase 1 (Phase 3 decides whether `Ministry` receives it).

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

## 6. Persistence

One `MunicipalityDbContext` in `Common/Municipality.EntityFrameworkCore` maps ABP framework
aggregates (Identity, Permission Management, Setting Management, Feature Management, auditing) plus
the application's own aggregates as they arrive. SQL Server (LocalDB instance `CityIMS`) holds the
single central database `Municipality`. `dotnet-ef` generated the `Initial` migration; schema and
seed data are applied only through `Municipality.DbMigrator`.

Tests run against in-memory SQLite (`AbpUnitTestSqliteDatabase`), so a test never touches LocalDB.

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
