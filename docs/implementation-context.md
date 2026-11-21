# Implementation context

Read this before writing Phase 3. It records the decisions that were made with the requirements
owner, the places where the implementation deliberately differs from the original brief, and what
the phases built so far did **not** build.

Source of business truth: `../Municipality_Issue_Management_AI_Handoff.md`. Do not redesign what it
fixes; the list in §3 restates the load-bearing parts.

## 1. Decisions taken with the user, not by the implementer

| Question | Decision | Effect |
| --- | --- | --- |
| Frontend | **Vue, hand-built.** No official ABP Vue startup template exists, so the two `Web` projects are Vite/Vue 3 apps written from scratch and the auth, permission and theme wiring is ours. | `src/Citizen/Web`, `src/Admin/Web`; the brief's own escape clause ("unless … the selected compatible ABP template establishes a different agreed frontend choice") was exercised in favour of Vue. |
| API hosting | **One shared host.** `Municipality.HttpApi.Host` composes both application modules, routes split by `/api/citizen` and `/api/admin`. | Fewer projects, one auth setup; isolation comes from assemblies + permission groups instead of processes. See architecture.md §2. |
| Database | **A fresh LocalDB instance `CityIMS`.** The pre-existing `(localdb)\MSSQLLocalDB` may hold other data, so it was left alone after its Windows-auth logins failed. | Connection strings reference `(localdb)\CityIMS`; nothing was deleted. |
| Phase 1 scope | Approved to implement: solution, projects, module wiring, seeding, docs. | Domains entities/aggregates were out of scope. |
| Scope when unbound (C7) | **Fail closed.** `MunicipalityScopeOptions.GlobalScopeRoleNames` defaults to `["SuperAdmin"]`. A caller in one of those roles is unscoped; any other caller with no organization binding **and** no team binding gets an empty scope. "Unbound" is never read as "unscoped". | The template's built-in `admin` account holds none of the seven roles, so the Development seed adds it to `SuperAdmin` to keep local smoke tests working. The permission-grant matrix was not touched. |
| Hidden versus missing (§4.1, C1) | One answer for both: `UserFriendlyException` with code `Municipality:RecordNotFound`, mapped to HTTP 404. Applies to out-of-scope write targets too, including a target user id in `AddEmployeeToTeam`, `AssignSupervisorToTeam` and `TransferEmployee`. | A denial never confirms that the hidden row exists. |
| Scope versus `IsActive` | Visibility must **not** depend on `IsActive`: a Governorate or Ministry keeps seeing the municipalities it deactivates, and every descendant is returned, not only the active ones. | Deactivation stops new work; it does not erase history from a manager's view. |
| Phase 2 scope | Approved to implement: §3.1–§3.7 — scope foundation, organizations, teams, one migration. | Categories, issues, resolutions, support requests, notifications, GIS, file storage and every Vue screen stayed out. |
| MarkWorkReady actor (Phase 9) | **Employee, with its own leaf permission `MunicipalityAdminPermissions.Issues.MarkWorkReady`.** "Work is ready for review" is the field worker saying the job is done; the supervisor still owns the official resolution. | The first implementation required the supervisor and had them notify themselves. The endpoint now answers 204 for a current Employee of the assigned team and 403 (`EmployeeNotInTeam`) for anyone else, including that team's own supervisor. |
| Two upload endpoints are multipart-only | Explicit `HttpApi` controllers own `POST /api/citizen/citizen-issues` and `POST /api/admin/issues/submit-resolution`; the conventional JSON variants of those two methods are `[RemoteService(IsEnabled = false)]`. | ABP's conventional controllers bind from the body and answer an empty-body 415 to `multipart/form-data`, and leaving both variants published makes Swagger fail to start. A report with no photos posts the same route with an empty `images` part. |
| Anonymous API calls answer 401 | The identity-cookie challenge redirect is suppressed for `/api` paths in `MunicipalityHttpApiHostModule.ConfigureAuthentication`. | The Account module's default was a 302 to `/Account/Login` — a browser page answer that an SPA cannot distinguish from a network error, and that hides "your token expired" behind a 200 HTML page. |
| Status mappings nobody asked to change | The 28 existing code→status mappings are untouched. Twenty codes are still unmapped and therefore answer 403; §5 lists them with the proposed remap, and none was applied. | Changing a mapping silently would move the contract the requirements owner approved. |
| `Issue.Description` shape (CQRS pass) | **Nullable in the contract, required in the form** — "nullable في العقد + مطلوب في النموذج". `CreateIssueDto.Description` has no `[Required]`, the citizen UI must not send an empty one, and blank text is stored as `NULL`. | One representation for "no description", so a report filed before the field existed and one filed without text read identically. `IssueConsts.DescriptionMaxLength = 4000`, `nvarchar(4000)`, no separate description entity or table. |
| How the migration gets made | Generated by `dotnet ef migrations add` rather than hand-written, then applied through `Municipality.DbMigrator`. | The standing rule that the host is never migrated directly still holds; the designer file is what keeps the snapshot honest. |
| Verification for this pass | **Probe scripts against the live host, no new test files** — "probe scripts على الـ host الحيّ". | Same arrangement as Phases 3–10 (§7.5). The pre-existing 92 tests still had to go green, and they are what caught the unit-of-work defect (cqrs-read-model-audit.md §11). |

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

Deliberate Phase-2 differences from the brief's wording:

- **`SetIsActiveAsync` instead of a standalone `DisableTeam`.** Activation and deactivation of a team
  share one endpoint, the same one organizations use. Re-enabling a team is not a different use case
  from creating one, and a `Disable`-only verb would have needed a second, undocumented way back.
- **The 404 mapping lives in `Municipality.HttpApi.Host`, not in an Application module.**
  `AbpExceptionHttpStatusCodeOptions` is an ASP.NET Core exception-handling option; the composition
  root is the only place that has it, and both application modules would have had to reference the
  web stack to say the same thing.
- **Scope narrowing is decided by role, not by whether an assignment row exists.** A Supervisor whose
  team assignment has ended is still a Supervisor and keeps seeing only teams, not the whole
  municipality. Reading the narrowing off the rows would have escalated a departed supervisor to the
  municipal view.
- **A null `ParentOrganizationId` on update keeps the current parent.** The brief's DTO allows a
  partial update, and "detached from the governorate because the form omitted the field" is a data
  loss, not an edit. Only an unscoped caller may name no parent at all, and only on create.
- **`Municipality.Application.Tests` holds abstract test classes** and
  `Municipality.EntityFrameworkCore.Tests` holds the concrete `[Collection]` subclasses. That is the
  template's own layering: the same tests run against the real provider, so the filtered indexes are
  genuinely exercised.

## 3. Fixed business rules that constrain Phase 3+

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

Rules Phase 2 added, each with a test behind it:

- **Branch shape.** Ministry has no parent; a Governorate's parent is a Ministry; a Municipality's
  parent is a Governorate. A new child never attaches to a deactivated parent, and no node may be
  placed under its own descendant.
- **Type changes are for leaves with no teams**, because reclassifying a node would orphan the
  branch below it.
- **Deactivation is bottom-up and never cascades.** An organization with active children, or a
  municipality with active teams, refuses to deactivate until those are switched off first; switching
  a parent back on does not re-activate anything below it.
- **One binding, one team.** A user is bound to at most one current organization, an employee holds
  at most one current team, a team has at most one current supervisor and a supervisor one current
  team. Rebinding ends the previous row instead of deleting it — history stays queryable.
- **A role decides the level it can bind to** (`OrganizationAssignmentRules`): Ministry/Governorate/
  Municipality roles bind to the matching level, Supervisor and Employee bind to a Municipality, and
  Citizen never binds to a branch at all.
- **A transfer stays inside the municipality**, and both teams in a transfer have to be visible to
  the caller.
- **Membership is recorded as added by the authenticated caller**, never by a client-supplied id.

Rules Phase 2.1 added, on the same evidence basis:

- **A supervisor never moves implicitly.** Assigning a supervisor who already holds a current team
  is refused with `Municipality:SupervisorAlreadyAssignedToTeam` → **409** (the mapping the host owns;
  without it ABP would answer 403). The one who moves is a named action, `AssignSupervisorToTeam` on
  the *new* team after `RemoveSupervisorFromTeam` — never a side effect.
- **Replacing a supervisor on the same team stays a team-side action**: assigning a second
  supervisor to a team that already has one ends the incumbent's assignment. That is deliberate, and
  the Admin UI is expected to ask for confirmation before it sends the request — the server refuses
  nothing here because "the municipality swaps the person in charge of this team" is a real use case.
- **A team deactivates with its members still on it.** `IsActive` governs whether the team may
  receive *new* work; it does not expel employees or its supervisor, and their current assignments
  stay current. Deactivating an organization that still has active children or teams is the case that
  refuses (§3, bottom-up deactivation).
- **Ending an organization binding does not end team membership.** `RemoveUserFromOrganization` ends
  the binding row only, so a Supervisor or Employee whose binding was ended still has a current team
  row and therefore still resolves to that team's issues. This is a known gap, not an oversight:
  closing it means either cascading team termination from the organization side (which contradicts
  "one aggregate, one decision") or having the scope resolver ignore team rows whose owner has no
  current binding. It is listed in §7 as a decision for the next round.
- **A user must be bound to a municipality before a team can use them** —
  `Municipality:UserNotAssignedToOrganization`, currently unmapped, so 403.

Rules Phases 3–10 added:

- **Priority before team.** A team cannot be assigned to an issue that has no priority
  (`IssuePriorityNotSet`, 400) — triage decides urgency, then decides who works it.
- **`AwaitingVerification` freezes the team.** Neither `AssignTeam` nor `ReassignTeam` moves a team
  while a resolution is being verified (409). Reassignment is only legal in `InProgress`.
- **One open resolution attempt per issue**, enforced by the database as well as the aggregate
  (`UX_AppResolutionAttempts_IssueId_Open` on `[Status] = 1`). A rejected attempt is closed, so the
  supervisor may submit again; the second open attempt is refused with
  `IssueResolutionAttemptOpen` (409) *before* the "not in progress" check, because naming the open
  attempt is the actionable reason.
- **A completed issue is frozen.** `Issue.EnsureNotCompleted()` is the one guard for that rule and it
  sits on `SetPriority` and `AssignTeam`; `ReassignTeam` refuses every status that is not
  `InProgress`, and `IssueManager.MarkWorkReadyAsync` calls the same guard. The answers are 409
  (`IssueCompleted`, or `IssueNotInProgressForReassignment` on the reassign path).
- **The citizen never chooses the municipality.** The point is resolved against the stored boundaries
  (`LocationOutsideAnyMunicipality`, 400 when no polygon contains it) and the tracking number is
  generated server-side (`yyMMdd-XXXXXX`, unique index as the arbiter).
- **Every uploaded byte is inspected before it is stored** (`ImageInspector`): declared content type
  and extension are ignored, the magic bytes decide; oversize or non-image files are
  `IssueFileNotAccepted` (400) and the count limit is `IssueImageLimitExceeded` (400). The storage
  key is built by the server, and a refused transition deletes the bytes it already wrote.
- **The support ladder goes to the sender's own parent only**, one open request per issue per sender
  (`SupportRequestAlreadyOpen`, 409). Accept, reject and fulfil are legal only from the state machine
  (`SupportRequestNotPending` / `SupportRequestNotAccepted`, 409), and a completed issue raises
  nothing (`SupportRequestCompletedIssue`, 400).
- **Notification recipients come from bindings, never from the request.** The Domain-layer
  `NotificationRecipientResolver` reads the organization's current users, a team's current employees
  and its current supervisor, and `NotificationWriter` is the only place that inserts a row; a caller
  cannot address a notification to somebody.
- **Reports answer for the caller's scope only** and keep zero rows: a category with no issues and a
  team with no issues still appear, so a dashboard cannot hide a quiet area by omitting it.

## 4. What exists today

**Common — Domain** (`src/Common/Municipality.Domain`)

- `Organizations/`: `Organization` aggregate (self-referencing branch, `OrganizationType`,
  `ChangeName`/`ChangeTypeAndParent`/`Activate`/`Deactivate` as the only mutators, plus
  `SetBoundary`/`ClearBoundary`/`EnsureCanHoldBoundary`), `OrganizationManager` (hierarchy, cycle and
  deactivation rules), `UserOrganizationAssignment` (current-or-ended binding of an ABP Identity user
  to one organization), `OrganizationAssignmentRules`, `IOrganizationRepository`,
  `IUserOrganizationAssignmentRepository`, and `IOrganizationQueryStore` with
  `OrganizationListRow`/`OrganizationScopeRow`/`OrganizationBoundaryRow` — the projections the scope
  resolver, the organizations list and the boundary locator read instead of loading aggregates.
- `Teams/`: `Team` aggregate (name unique per municipality, owns its current members), `TeamManager`
  (membership, transfer and supervisor rules, inactive-team refusals),
  `EmployeeTeamAssignment`, `SupervisorTeamAssignment` and their repositories. Both assignment
  entities are **children of `Team`** — the team is the aggregate root that adds, removes and
  transfers, and they are never reached through their own application service.
- `Categories/`: `Category` and `SubCategory`, each an aggregate root with its own repository
  (`ISubCategoryRepository.DeleteByCategoryIdAsync` is what lets `CategoryManager` remove a category
  and its children in one atomic operation, `ISubCategoryRepository.GetByCategoryIdsAsync` is the one
  `WHERE CategoryId IN (…)` both category endpoints now use); only SuperAdmin maintains them, and a
  deactivated category or sub-category can no longer receive a report.
- `Issues/`: the `Issue` aggregate root owning `IssueImage`, `ResolutionAttempt` (which owns
  `ResolutionAttachment`), `IssueTeamAssignment`, `IssueStatusHistory` and `IssuePriorityHistory`;
  `IssueManager` as the only writer of a transition and the only publisher of the workflow events
  (create, set priority, assign/reassign team, submit, approve, reject, work-ready),
  `IIssueRepository.FindWithDetailsAsync` as the load that every manager path must use, and the
  date-prefixed tracking number generator. `Issue.Description` (the citizen's own words about the
  report) is a nullable `string` on the root with `IssueConsts.DescriptionMaxLength = 4000`: the
  constructor normalises blank to `null` so "no description" has one representation, and a separate
  entity/table was deliberately not created. `IIssueQueryStore` and its twelve row records are the
  read side of the same folder — see "Read path" below.
- `SupportRequests/`: the independent `SupportRequest` aggregate and `SupportRequestManager`
  (ladder, accept, reject, fulfil).
- `Notifications/`: `InAppNotification` (recipient user id, kind, message, issue/support-request/team
  references) and the Domain-layer local-event consumers — `IssueNotificationHandler`,
  `ResolutionNotificationHandler` and `SupportRequestNotificationHandler`, sharing
  `NotificationRecipientResolver`, `NotificationWriter` and the `NotificationReferences` value. Living
  in the Domain is the one place the layering document allows a shared consumer of events, so both
  application layers produce identical notifications without referencing each other; keeping them as
  three handlers means the resolution workflow never has to know about issue creation and vice versa.
- `Files/`: `FileAcceptor` (the only multipart path), `ImageInspector` (magic-byte check),
  `IFileStorage` + `BlobStoringFileStorage` behind the `municipality-files` container, and
  `StoredFile` as the value the acceptor hands the aggregates.
- `Events/` (`Municipality.Domain`, namespace `Municipality.Events`): ten event records, one per file,
  that the `IssueManager`/`SupportRequestManager` publish and the notification handlers and reports
  read.
- `MunicipalityDomainErrorCodes` (48 codes) + `MunicipalityExceptions.NotFound()`: the single
  hidden-equals-missing answer. The Domain project references neither EF Core nor the application
  layer.

**Common — EntityFrameworkCore**

- Sixteen `App*` tables (architecture.md §6 lists them), the aggregate-root-only default repository
  set, and the per-aggregate repositories for `Issue`, `Organization`, `SupportRequest`,
  `Notification` and the three assignment tables.
- The mapping itself is split per aggregate: `OrganizationModelConfiguration`,
  `TeamModelConfiguration`, `CategoryModelConfiguration`, `IssueModelConfiguration`,
  `SupportRequestModelConfiguration` and `NotificationModelConfiguration`, each holding only its own
  entity's columns, indexes and referential behaviour.
  `MunicipalityDbContextModelCreatingExtensions.ConfigureMunicipality` is the composition root that
  calls them in order, and `ModelFilterSql` is the single place the four index filter strings appear.
  Splitting the file moved no SQL: the generated model is byte-identical (verified in §6).
- **Filtered unique indexes** rather than check-then-insert races: the current-slot indexes on
  `[EndedAt] IS NULL`, the name and tracking-number indexes on `[IsDeleted] = 0`,
  `UX_AppResolutionAttempts_IssueId_Open` on `[Status] = 1` and
  `UX_AppSupportRequests_IssueId_FromId_Open` on `([IsDeleted] = 0 AND [IsOpen] = 1)`.
- Three read-model files: `EfCoreIssueQueryStore` and `EfCoreOrganizationQueryStore` (the
  implementations of the two Domain store interfaces — every method `AsNoTracking()` and terminated by a
  `Select`, both classes marked `IUnitOfWorkEnabled` so a caller outside an application service still
  gets a `DbContext`), plus `IssueQueryFilter`/`OrganizationQueryFilter`: the one place each list
  predicate and each fixed order are written, shared by the count, page and report reads of the store
  above them so a total can never be computed over a different set than the page.
- Boundaries: `BoundaryWkt` plus the four envelope columns on `AppOrganizations`, queried as a
  rectangle first and `geography::STGeomFromText(...).STContains(...)` second. The projection
  `GetBoundaryCandidatesAsync` is now the only read that selects `BoundaryWkt` at all; the overlap check
  `GetOverlappingBoundaryRowsAsync` runs its rectangle test in SQL.
- Four migrations: `20261017134952_Initial`, `20261023185107_Phase2_OrganizationsAndTeams`,
  `20261119160920_Phase3_Backend`, `20261121124621_Phase4_IssueDescription` (one `AddColumn`:
  `AppIssues.Description nvarchar(4000) NULL`, no backfill, no default). Generated with
  `dotnet ef migrations add`, **applied only** through `Municipality.DbMigrator`; `database update` was
  never run against the host.

**Application layers**

- `Authorization/`: `ICurrentUserScope`, `CurrentUserScope` (lazy, resolved once per request,
  memoized per instance), `UserScope`, `MunicipalityScopeOptions`. The scope answers two questions:
  which organizations and which teams a caller reaches, and — through
  `EnsureOrganizationInScopeAsync`/`EnsureTeamInScopeAsync` — whether a write may name a target at
  all. Every Phase 3–10 query filters through it; none of them re-derives visibility.
- `Admin.Application`: `OrganizationsAppService`, `TeamsAppService`, `CategoriesAppService`,
  `IssuesAppService` (triage, verification, resolution submission, work-ready, downloads),
  `SupportRequestsAppService`, `AdminNotificationsAppService`, `ReportsAppService`, the two permission
  seeders and `ICurrentUserScope`. `Issues/IssueDtoMapper` is the read-model builder for the admin
  issue DTOs: since the CQRS pass it maps `IssueListRow`/`IssueDetailRow` and runs no query at all —
  the category and sub-category names arrive on the row, and the same projection serves the list, the
  detail and the reply to a create. `SupportRequestsAppService` no longer injects `IIssueRepository`;
  the tracking numbers it shows come from `IIssueQueryStore.GetTrackingNumberRowsAsync` (two columns).
- `Citizen.Application`: `CitizenIssuesAppService` (create with images and the optional description,
  own list, own detail, own images), `CitizenIssueDtoMapper` for its read model including the
  timeline, and `CitizenNotificationsAppService`. The two assemblies still never reference each other,
  and neither mapper is shared between them — the citizen DTOs deliberately show less than the admin
  ones, which now includes the internal workflow labels: the citizen sees the outcome, the timeline and
  the approved resolution text, never a status of an attempt or a team name.
- `Admin.HttpApi` / `Citizen.HttpApi`: the two explicit multipart upload controllers —
  `Admin/Municipality.Admin.HttpApi/Controllers/ResolutionUploadsController.cs` and
  `Citizen/Municipality.Citizen.HttpApi/Controllers/CitizenIssueUploadsController.cs`, each with its
  own form-binding class and `FormFileRemoteStreamContent` adapter (§8 of architecture.md).

**Tests**: 26 domain + 66 EF Core = 92, all passing, 0 failed, 0 skipped. They are the Phase-1 and
Phase-2 suites — the scope tests, the organization and team rules, the index tests, the role and
permission seed matrix, and the sample tests the template shipped with — and none of them was
weakened or rewritten while Phases 3–10 landed. `RoleAndPermissionSeedTests` and the app-service test
classes live in `Municipality.Application.Tests` and are **run** by the same-named subclasses in
`Municipality.EntityFrameworkCore.Tests`, which is why `dotnet test Municipality.slnx` prints "No
test is available" for `Application.Tests` and `TestBase`. That is expected, not a failure.

**Phases 3–10 added no test files.** The requirements owner asked for the backend at speed and for
verification by build plus live HTTP probes instead of new test authoring, so the category, issue,
resolution, support-ladder, GIS, file-acceptance, notification and report rules are covered by the
aggregate guards, the filtered indexes, `MunicipalityDbMigrator` seeding and the probe suites in §5
rather than by unit tests. This is a deliberate, recorded gap: if the project later needs regression
protection for the status machine, that is where the tests should be added first.

### Read path (CQRS pass, 2026-11-21)

The full audit, the measurements and the verification table are in
[cqrs-read-model-audit.md](cqrs-read-model-audit.md); this is the part a reader of this file needs.

- **Reads project, writes load aggregates.** Two stores (`IIssueQueryStore`, `IOrganizationQueryStore`)
  carry every list, detail, file-reference, report-row and name-lookup read for the issue and
  organization tables. `EfCoreIssueRepository` and `EfCoreOrganizationRepository` are now only
  `FindWithDetailsAsync` (the manager's load) plus `TrackingNumberExistsAsync`. No route, permission,
  filter, paging or ordering rule moved.
- **What a caller sees differently:** `IssueDto.Images`, `IssueDto.OpenResolutionAttemptId` and
  `CitizenIssueDto.ResolutionSummary` are now populated in **list** responses, where they were always
  empty/null because the paged read never loaded children. That was defect §4.1 of the audit and it is
  the reason the pass exists; the verification queue no longer needs one detail call per row.
- **Description round trip:** `POST /api/citizen/citizen-issues` (multipart) binds a `description` form
  field; `CreateIssueDto.Description` is `[StringLength(4000)]` and optional in the contract while the
  citizen form requires it (the owner's decision, 2026-11-21); blank or whitespace is stored as `NULL`;
  `IssueDto.Description` and `CitizenIssueDto.Description` return it in list and detail. It appears in
  no other endpoint — not in notifications, support requests or report columns — and `Keyword` still
  matches the tracking number only.
- **Probes, not test files**, again for this pass: the 47-probe capture
  (`%TEMP%/ims-cqrs-capture.mjs` → `ims-capture-*.json`), the diff tool (`ims-diff.mjs`), the description
  probes (`ims-s4-desc.mjs`, `ims-s4-reads.mjs`) and the harvested SQL (`ims-s5-sql.mjs`,
  `ims-s5-extract.mjs` → `ims-sql-evidence.txt`). The pre-existing suites stayed as they were and are now
  green again: 26 + 66 = 92.

## 5. Verification actually performed

Everything below was re-measured on 2026-11-19 against the dev database and the running host
(`https://localhost:44387`), not carried over from an earlier phase.

| Check | Result |
| --- | --- |
| `dotnet build Municipality.slnx` | succeeded, 0 errors |
| `dotnet test Municipality.slnx --no-build` | 26 passed (`Municipality.Domain.Tests`) + 66 passed (`Municipality.EntityFrameworkCore.Tests`) = **92**, 0 failed, 0 skipped |
| `Municipality.DbMigrator` (Development, from its own project directory) | "Successfully completed host database migrations." |
| `dbo.__EFMigrationsHistory` | 3 rows — `20261017134952_Initial`, `20261023185107_Phase2_OrganizationsAndTeams`, `20261119160920_Phase3_Backend`; nothing else applied |
| `sys.tables` | the 16 `App*` tables of architecture.md §6 exist, notification table is `AppNotifications` |
| `sys.indexes` | the 12 filtered indexes printed below, each with the filter definition the migration declared |
| `AbpRoles` | 8 roles — the 7 application roles + the template's built-in `admin`; `admin → SuperAdmin` user role |
| Permission definitions | 41 names in the two application groups (10 parents + 31 leaves) |
| `AbpPermissionGrants` | 123 application rows: `SuperAdmin` 31 (26 admin + 5 citizen), `Municipality` 18, `Governorate` 11, `Ministry` 8, `Supervisor` 5, `Employee` 4, `Citizen` 5, and the built-in `admin` 41 granted by ABP's own contributor |
| `GET /swagger/v1/swagger.json` | 117 method routes over 94 paths; **61 are project-owned** — 52 under `/api/admin/`, 9 under `/api/citizen/` |
| `AppOrganizations` / `AppTeams` / `AppIssues` | 9 / 3 / 14 rows — **all of them probe fixtures** (`ims-*` names). The seeders contribute no organization, team, category or issue row; only roles, the `admin` user and the permission grants are seeded |
| Anonymous `GET /api/admin/issues` | 401, no `Location` header |

### The 12 filtered indexes, read back from `sys.indexes`

| Table | Index | Uniqueness | Filter |
| --- | --- | --- | --- |
| `AppCategories` | `IX_AppCategories_Name` | UNIQUE | `([IsDeleted]=(0))` |
| `AppSubCategories` | `IX_AppSubCategories_CategoryId_Name` | UNIQUE | `([IsDeleted]=(0))` |
| `AppTeams` | `UX_AppTeams_MunicipalityId_Name` | UNIQUE | `([IsDeleted]=(0))` |
| `AppIssues` | `UX_AppIssues_TrackingNumber` | UNIQUE | `([IsDeleted]=(0))` |
| `AppUserOrganizationAssignments` | `IX_AppUserOrganizationAssignments_UserId` | UNIQUE | `([EndedAt] IS NULL)` |
| `AppUserOrganizationAssignments` | `IX_AppUserOrganizationAssignments_OrganizationId` | non-unique | `([EndedAt] IS NULL)` |
| `AppEmployeeTeamAssignments` | `IX_AppEmployeeTeamAssignments_EmployeeId` | UNIQUE | `([EndedAt] IS NULL)` |
| `AppEmployeeTeamAssignments` | `IX_AppEmployeeTeamAssignments_TeamId` | non-unique | `([EndedAt] IS NULL)` |
| `AppSupervisorTeamAssignments` | `IX_AppSupervisorTeamAssignments_SupervisorId` | UNIQUE | `([EndedAt] IS NULL)` |
| `AppSupervisorTeamAssignments` | `IX_AppSupervisorTeamAssignments_TeamId` | UNIQUE | `([EndedAt] IS NULL)` |
| `AppResolutionAttempts` | `UX_AppResolutionAttempts_IssueId_Open` | UNIQUE | `([Status]=(1))` |
| `AppSupportRequests` | `UX_AppSupportRequests_IssueId_FromId_Open` | UNIQUE | `([IsDeleted]=(0) AND [IsOpen]=(1))` |

The two non-unique filtered indexes are lookups, not invariants — a municipality's current employees
and a team's current members are many rows by design. Anything that runs DML against these tables
needs `SET QUOTED_IDENTIFIER ON`; without it SQL Server refuses the statement with Msg 1934, which is
what the cleanup script sets at the top.

### HTTP probe suites

The probes are Node scripts kept in `%TEMP%` (they are dev tooling, not project source, so they are
deliberately outside the repository): `ims-lib.mjs` signs in with the password grant as
`Municipality_App` and reports every response as `{status, code, message}` parsed from ABP
problem-details, and each suite then asserts a table of `label → expected status + expected code`.

| Suite | Coverage | Result |
| --- | --- | --- |
| `ims-s1` … `ims-s5` | login/roles, organization + team CRUD, issue lifecycle, multipart upload and download, support ladder | fixtures built; every use case exercised end to end |
| `ims-s6-audit.mjs` | 64 probes over the whole status-code surface | 44 matched expectations; the other 20 were each resolved into either a wrong probe assumption or a real product defect (below) |
| `ims-s7.mjs` | 24 probes re-derived **from the code** after the fixes | **24/24 OK**, zero 500s |
| `ims-s8.mjs` | role/team cross-checks | `UserRoleTeamRoleMismatch` 403, `EmployeeAlreadyAssignedToTeam` 403, deactivated team 404 (hidden) |
| `ims-s9.mjs` | unscoped-caller paths | `IssueTeamMismatch` 400, `IssueNotPendingForAssignment` 409 on an `AwaitingVerification` issue |

Representative real answers, all observed on the running host: duplicate supervisor assignment →
409 `Municipality:SupervisorAlreadyAssignedToTeam`; boundary on a governorate → 400
`Municipality:BoundaryNotOnMunicipality` while a genuine overlap still answers 409
`Municipality:BoundaryOverlapsMunicipality`; approve with an attempt id belonging to another issue →
404 `Municipality:RecordNotFound`; submit a second resolution while one is open → 409
`Municipality:IssueResolutionAttemptOpen`; priority or team change after completion → 409
`Municipality:IssueCompleted`; support request on a completed issue → 400
`Municipality:SupportRequestCompletedIssue`; an out-of-scope id and a missing id answer byte-identical
404s.

### Defects the probes found in product code, all fixed

1. **500 on verify with a foreign attempt id.** `IssueManager.ApproveResolution`/`RejectResolution`
   read `issue.ResolutionAttempts.First(x => x.Id == attemptId)` **before** the aggregate transition,
   so an unknown id threw `InvalidOperationException`. The lookup now happens after
   `ApproveResolution`/`RejectResolution`, which have already refused an unknown or already-verified
   attempt. Now 404 / 409 `IssueNotAwaitingVerification`.
2. **Wrong refusal on a boundary attached to a governorate.** The overlap check ran first and answered
   409 about a polygon that was never allowed. `Organization.EnsureCanHoldBoundary()` is now a public
   guard called by `SetBoundaryAsync` before `BoundaryValidator.ValidateAsync`, and `SetBoundary` calls
   it too — 400 `BoundaryNotOnMunicipality`, with the genuine overlap path untouched.
3. **Anonymous API calls answered 302 to an HTML login page.** The Account module registers the cookie
   scheme as the default challenge. `MunicipalityHttpApiHostModule` now post-configures
   `CookieAuthenticationOptions` for `IdentityConstants.ApplicationScheme` so that an
   `OnRedirectToLogin` whose path starts with `/api` writes 401 and returns; browser pages keep the
   redirect (`/` and `/health-status` still answer 200).
4. **The resolution guard named the wrong obstacle.** `Issue.SubmitResolution` checked
   `Status != InProgress` before the open-attempt check, so a supervisor whose resolution was still
   awaiting verification was told the issue was "not in progress" — a status they cannot change. The
   open-attempt check now comes first: 409 `IssueResolutionAttemptOpen`.
5. **`MarkWorkReady` had the wrong actor.** It was reachable only through the municipality officer
   path; §12 of the requirements document says the *employee* tells the supervisor the work is ready.
   It is now `MunicipalityAdmin.Issues.MarkWorkReady`, granted to `Employee` and `SuperAdmin`, and the
   endpoint answers 204 with a notification to the team's current supervisor. It never changes the
   issue status.

### Status-code audit — reported, not changed

`MunicipalityDomainErrorCodes` declares 48 codes. `ConfigureExceptionStatusCodes` maps 28 of them:
1 → 404 (`RecordNotFound`, the hidden-equals-missing answer), 15 → 409 (concurrency and state-machine
refusals: `SupervisorAlreadyAssignedToTeam`, `SupervisorNotAssignedToTeam`,
`IssueNotAwaitingVerification`, `IssueResolutionAttemptOpen`, `IssueNotPendingForAssignment`,
`IssueNotInProgressForReassignment`, `IssueNotInProgressForResolution`, `IssueCompleted`,
`IssueTrackingNumberCollision`, `BoundaryOverlapsMunicipality`, `CategoryNameAlreadyTaken`,
`SubCategoryNameAlreadyTaken`, `SupportRequestAlreadyOpen`, `SupportRequestNotPending`,
`SupportRequestNotAccepted`), 12 → 400 (`BoundaryInvalid`, `BoundaryNotOnMunicipality`,
`IssueCategoryInactive`, `IssueFileNotAccepted`, `IssueImageLimitExceeded`, `IssueInactiveTeam`,
`IssuePriorityNotSet`, `IssueSubCategoryMismatch`, `IssueTeamMismatch`,
`LocationOutsideAnyMunicipality`, `SupportRequestCompletedIssue`, `SupportRequestParentMismatch`).

**No mapping was changed as part of the audit**, and no code was rewritten to move a status. The
remaining 20 codes are unmapped, so ABP answers them **403** because every one of them is thrown as a
`UserFriendlyException`. That is the open proposal below — it needs the requirements owner's decision,
not an unilateral edit:

| Unmapped code (answers 403 today) | Suggested | Note |
| --- | --- | --- |
| `OrganizationMinistryMustNotHaveParent`, `OrganizationParentTypeMismatch`, `OrganizationParentRequired`, `OrganizationParentCycle`, `OrganizationTypeChangeBlocked`, `TeamMunicipalityTypeMismatch`, `TeamNameAlreadyTaken` | 400 / 409 | input or naming refusals; `TeamNameAlreadyTaken` would be 409 |
| `OrganizationParentInactive`, `OrganizationHasActiveChildren`, `OrganizationHasActiveTeams`, `TeamMunicipalityInactive`, `TeamInactive` | 409 | state of another row blocks the write |
| `EmployeeAlreadyAssignedToTeam`, `EmployeeNotAssignedToAnyTeam`, `EmployeeNotInTeam`, `UserNotAssignedToOrganization` | 409 / 400 | membership conflicts vs. precondition |
| `UserRoleOrganizationTypeMismatch`, `UserRoleTeamRoleMismatch` | 400 | the request names a user whose role cannot hold that assignment — **not** an authorization failure |
| `AssignmentAlreadyEnded` | — | defensive; the current-slot index makes it unreachable over HTTP |

Four of the 20 are unreachable over HTTP and exist for unit tests or races: `AssignmentAlreadyEnded`,
`IssueInactiveTeam` (an inactive team is hidden first, so 404 wins),
`SupervisorNotAssignedToTeam` and `SupportRequestParentMismatch` (the only parentless organization is
a Ministry, and the matrix gives Ministry no `SupportRequests.Create` — verified in `ims-s9`).
`IssueTrackingNumberCollision` is race-only: the generator retries the next candidate.

## 6. Architecture review and clean-code pass (2026-11-19)

The backend was reviewed as a whole (Domain, Domain.Shared, both Contracts, both Application layers,
EFCore, both HttpApi projects, the Host, the event consumers, permissions, file storage, notifications
and the GIS service) against DDD layering, separation of responsibilities, SOLID, ABP conventions and
transaction/concurrency safety. The implementation, not the earlier documents, was the object of the
review; nothing was restarted or redesigned. Every change below was made to the design only — no
route, permission, error code, status mapping, entity, table, column or index was altered, and §3's
business rules still hold verbatim.

### What was wrong, and what replaced it

**File and type separation (the largest share of the diff).** 25 files held more than one top-level
type. The worst were `Issues/IssueEntities.cs` (7 entity classes in one file),
`Events/WorkflowEvents.cs` (10 event records), `Files/FileStorage.cs` (4 types: the container name, the
stream value, the abstraction and the BlobStoring adapter), the ten `*Dtos.cs` buckets in the two
contract assemblies (18 DTOs in `IssueDtos.cs`, 14 in `TeamDtos.cs`), the six per-aggregate EF mapping blocks inside the single
`MunicipalityDbContextModelCreatingExtensions.cs`, and the two multipart controllers, each of which
also declared its form-binding class and its own `FormFileRemoteStreamContent` adapter. A type that is
named after a folder (`IssueEntities`, `CategoryDtos`) cannot be found by search, reviewed in isolation
or deleted with confidence, and it makes every unrelated change to the same file a diff conflict. Each
type is now in its own file, at the path its namespace already implied: 14 multi-type files were
deleted outright (the ten DTO buckets, `WorkflowEvents.cs`, `FileStorage.cs`, `IssueEntities.cs` and
`NotificationDispatchHandler.cs`), the rest were reduced to one type each, `src` now holds 261 C# files,
and the scanner reports **zero files with more than one top-level type**. No body was rewritten during
the move; only `using` lists were adjusted.

**One responsibility per class, where the file split exposed it.** Splitting was not the goal and was
not done blindly: where a bucket file had been hiding a class with more than one responsibility, that
class was decomposed too.

- `NotificationDispatchHandler` implemented `ILocalEventHandler<T>` for ten events and mixed three
  responsibilities in one class: deciding the message, resolving recipients from the bindings, and
  writing rows. It is now three event handlers keyed to the workflow that owns them
  (`IssueNotificationHandler` for created/assigned/priority/status, `ResolutionNotificationHandler`
  for work-ready/submitted/rejected/approved, `SupportRequestNotificationHandler` for the ladder) plus
  two collaborators shared by all three (`NotificationRecipientResolver`, `NotificationWriter`) and a
  `NotificationReferences` value that replaces three interchangeable optional ids in the writer's
  signature. That is what §5 of the brief asked for — notification delivery is no longer one class
  welded to the whole Issue and SupportRequest vocabulary — and ABP resolves
  `ILocalEventHandler<TElasticsearchEventData>` per class, so the set of consumers is unchanged. Every
  `NotificationKind`, message string and recipient rule is byte-identical to before, and the output was
  re-measured (below).
- `MunicipalityDbContextModelCreatingExtensions` is now a composition root that calls
  `OrganizationModelConfiguration`, `TeamModelConfiguration`, `CategoryModelConfiguration`,
  `IssueModelConfiguration`, `SupportRequestModelConfiguration` and `NotificationModelConfiguration`,
  each of which knows only its own aggregate's mapping; `ModelFilterSql` holds the four index filter
  strings in one place instead of repeating them per entity. Database specifics stayed in EFCore — no
  mapping leaked upward.
- The admin `IssuesAppService` was 569 lines of orchestration plus read-model assembly. DTO mapping
  (the `Map` overloads, the two full-table name loaders, the child orderings) moved to
  `Issues/IssueDtoMapper`; the citizen service got the same treatment in
  `CitizenIssueDtoMapper`, which now also builds the timeline. The service is now 354 lines and its
  constructor holds `IssueManager`, `IIssueRepository`, `ICurrentUserScope`, the two team-assignment
  repositories, `FileAcceptor`, `IFileStorage` and the mapper — it lost `ILocalEventBus`, `IClock` and
  both category repositories. An application service that publishes workflow events directly is a
  second, unguarded path around `IssueManager`, which is exactly the invariant §3 fixes. The citizen
  service shrank from 262 to 159 lines for the same reason.
- `MarkWorkReadyAsync` moved where the rule belongs: the aggregate's "a completed issue is frozen"
  guard is now the public `Issue.EnsureNotCompleted()` (was the private `EnsureOpen`, whose name
  promised more than it checked), and publishing `WorkReadyForReviewEvent` is `IssueManager`'s job. The
  application service keeps only the visibility check, the team-membership check and the call.
  `TeamsAppService.MapDetail` likewise dropped six positional parameters in favour of passing the
  member DTO and the already-loaded user lookup.
- `ReportsAppService` and the two mappers stopped loading every category, sub-category, team and
  organization row to name a page of ids; the lookups are now scoped to the ids actually present. Same
  DTOs, same values, less work per request.

**Comments that had drifted from the code.** `SubmitResolutionWithFilesForm` claimed the resolution
accepts "photo or PDF proof"; `ImageInspector` accepts JPEG, PNG and WebP magic bytes only and refuses
anything else with `IssueFileNotAccepted` (400). The comment now states what the code does. The
**policy** question — should verification evidence be allowed to be a PDF? — is recorded as open item
§7.9 and needs the requirements owner's decision, not a silent change to an accepted file type.

### What was deliberately left alone

- The layer tree, the aggregate boundaries, the permission names and the 61 project routes.
- The 20 unmapped error codes that answer 403 (§5 status audit) — no mapping was moved to make the
  audit look cleaner.
- `FileContentDto` and `FormFileRemoteStreamContent`, duplicated once per bounded context on purpose.
  Unifying them would need a new shared contracts project that both `Application.Contracts` assemblies
  reference; that is more layering than two small types justify, and the citizen and admin read models
  are not the same document.
- The `Issue` aggregate's size, the `Team` aggregate's membership methods and `OrganizationManager`'s
  rules: cohesive, correctly placed, and splitting them would have added indirection without removing a
  responsibility.
- No interface, manager, factory or helper was introduced to shrink a file. The only new abstractions
  are `IssueDtoMapper`/`CitizenIssueDtoMapper` (a real second responsibility, now owned), the two
  notification collaborators and the `NotificationReferences` value (all shared by three handlers, so
  they are not premature).

### One finding left for approval instead of changed

**The file-storage provider is selected in the Domain layer.** `MunicipalityDomainModule` carries
`[DependsOn(typeof(BlobStoringDatabaseDomainModule))]` and calls `container.UseDatabase()` for the
`municipality-files` container, and `Files/BlobStoringFileStorage.cs` is the adapter over ABP's
`IBlobContainerFactory`. The abstraction itself is in the right place — nothing else in the Domain or in
either application layer references BlobStoring, so a provider swap touches no use-case code — but the
handoff puts "provider implementation … in infrastructure/composition layer", so the `DependsOn`, the
one `Configure<AbpBlobStoringOptions>` block and the `Volo.Abp.BlobStoring.Database.Domain` package
reference belong in `MunicipalityEntityFrameworkCoreModule`, which already depends on
`BlobStoringDatabaseEntityFrameworkCoreModule`. The review reports it instead of applying it: it is a
module-graph decision, it was not in the Stage-1 list the refactoring scope was drawn from, and no test
references `FileAcceptor`/`IFileStorage` at all, so nothing would have caught a mistake there. The change
is otherwise mechanical — container name, key format, DTOs and routes are untouched. Recorded as open
item §7.11.

### Behaviour differences the pass accepts

Two, both in refusal *ordering* or wording, neither in a status code or an error code:

1. **Work-ready on a completed issue by someone who is not a current employee of the assigned team
   now answers 403 `EmployeeNotInTeam` instead of 409 `IssueCompleted`.** The old check order was
   completed-then-membership inside the application service; the guard now lives in
   `IssueManager.MarkWorkReadyAsync`, which runs after the service's membership check. The team's own
   employee still gets 409, and the `MarkWorkReady` trio measured live is unchanged: 204 for that
   employee, 403 for the team's supervisor, 404 for an out-of-scope issue. No probe covered the
   completed-and-non-member combination, so this is reported rather than asserted as covered.
2. **One message instead of two.** The work-ready path used to say "This issue is already completed.";
   it now reaches the shared guard and says "A completed issue cannot be changed.", which is what the
   priority and team mutators have always said. `IssueCompleted` and 409 are unchanged, and so is every
   message on the paths the probes do cover.

### Verification of the pass

| Check | Result |
| --- | --- |
| `dotnet build Municipality.slnx` | succeeded, **0 warnings, 0 errors** |
| `dotnet test Municipality.slnx --no-build` | **92 passed** (26 `Domain.Tests` + 66 `EntityFrameworkCore.Tests`), 0 failed, 0 skipped |
| Multi-type scanner over `src` + `test` | **0** files with more than one top-level type (25 before) |
| `dotnet ef migrations add ModelDriftCheck` | body contained **0** `migrationBuilder` calls, i.e. the refactored model describes the same database; the attempt was removed and `MunicipalityDbContextModelSnapshot.cs` plus all seven migration files were confirmed **byte-identical** to the pre-pass backup |
| `GET /swagger/v1/swagger.json` against the pre-pass baseline | 117 method routes before and after; **0 removed, 0 added, 0 operationId differences, 0 parameter/requestBody/response differences** |
| `ims-s7.mjs` (24 probes re-derived from the code) | **24/24**, zero 500s |
| `ims-s5.mjs` (support ladder + work-ready) | 27 probes, zero 5xx; `MarkWorkReady` answers 204 for the team's Employee, 403 for its Supervisor, 404 for an out-of-scope issue |
| `ims-s3`, `ims-s4`, `ims-s8`, `ims-s9` | unchanged against the recorded expectations (multipart create, image download, role/team cross-checks, unscoped paths) |
| `AppNotifications` read-back after the handler split | a fresh `Kind=5` row, "Work on issue 261119-S72YYE is ready for your review.", written by `ResolutionNotificationHandler` through `NotificationWriter` |

The migration drift check and the swagger diff were run against files saved before the pass
(`%TEMP%\ims-backup`, `%TEMP%\ims-migrations-backup`, `%TEMP%\swagger-check.json`), and the schema,
the migrations and the API surface were confirmed unchanged rather than assumed.

## 7. Open items

1. **Frontend.** Both Vue apps are still the scaffolded skeleton: config, OIDC code+PKCE session,
   `HomeView` permission list and nothing else. Nothing in the UI consumes the 61 project routes yet.
2. **A Supervisor or Employee whose user has no organization binding** sees nothing, because the scope
   is derived from the organization assignment first and the team assignment second. In practice a
   team always implies a municipality, but the model does not enforce that — the binding is created by
   `AssignUserToOrganization`, and `RemoveUserFromOrganization` **does not** end team membership.
   Decide whether removing the binding should cascade; until then the officer who removes a binding
   leaves an orphaned team seat.
3. **`Notifications.Manage`** is granted (Municipality, SuperAdmin) but no endpoint reads it. It is the
   hook for a future administrative notification task, and today it authorises nothing.
4. **The Ministry scope id list** is materialised as a descendant list of organization ids, so it is
   unbounded in principle. Fine at the sizes this project targets; revisit with a closure table or a
   path column if a ministry ever holds thousands of municipalities.
5. **No tests for Phases 3–10** (§4). The status machine is covered by guards, indexes and live
   probes only.
6. **The probe fixtures are still in the dev database** (`ims-*` rows, plus the `ims-85aed5a1-*`
   fixture from the earlier audit). The cleanup script in `%TEMP%\ims-cleanup.sql` removes exactly
   them, guards against removing anything else, and has only been executed in forced-rollback dry-run
   mode so far.
7. **Auditing and notifications** are framework defaults plus `AppNotifications`; no external channel
   (e-mail, SMS, push) exists — by design, the handoff scoped notifications to in-app only.
8. The two `Web` projects are referenced by no C# project and published by no pipeline; decide later
   between the host's `wwwroot`, static hosting, or containers.
9. **Resolution evidence format (from the review).** The handoff restricts *issue images* to images
   ("Images only, with server-side content/type and size validation", §10) and says nothing about the
   format of `ResolutionAttachment`. The implementation runs resolution proof through the same
   `ImageInspector`, so only JPEG, PNG and WebP pass the magic-byte check and anything else — including a
   PDF — is refused with `IssueFileNotAccepted` (400); the count limit is
   `IssueConsts.MaxResolutionAttachmentCount`. That is an interpretation, not a stated rule. Either the
   interpretation stands (proof is a photograph of the finished work) or the acceptor gains a document
   branch with its own size limit and a download that never renders inline. A business decision about
   acceptable evidence, so the review corrected the comment that claimed PDF support and left the
   behaviour alone.
10. **Reports still scale with the scope, not the page.** The CQRS pass removed the aggregate loads:
    `ReportsAppService` now reads `GetIssueReportRowsAsync` (nine columns per issue) and
    `GetResolutionAttemptReportRowsAsync` (three per attempt) instead of `GetListWithAttemptsAsync`, and
    the organization/team/category names come from the shared projections. **Unchanged:** the row set is
    still unpaged — every issue in the caller's scope crosses the wire once per summary call — and the
    tallies, the zero-count buckets and the two average durations are still computed in C#. Pushing the
    grouping into SQL is what a municipality with hundreds of thousands of issues needs; it stays
    recorded rather than done, because a single `GroupBy` shape would have to give up the stable
    zero-count buckets the charts depend on.
11. **Where the file-storage provider is configured (§6).** Moving the `BlobStoringDatabaseDomainModule`
    dependency, the `municipality-files` `UseDatabase()` block and the matching `PackageReference` from
    `MunicipalityDomainModule` to `MunicipalityEntityFrameworkCoreModule` is the one remaining
    layering change the review identified and did not apply. It is mechanical and touches no key format,
    container name, DTO or route; it needs a green build, the 92 tests and `ims-s4` (the upload/download
    probe) to confirm.

## 8. Next phase

**The two Vue applications.** The backend is complete and verified against the handoff: 16 tables,
4 migrations, 61 project routes, 92 green tests, 48 error codes with a recorded status audit, one
architecture review and clean-code pass behind it (§6, plus the read-model pass in §4) whose two open
questions (§7.9, §7.11) do not block the frontends. The
next work is `Municipality_Citizen_Web` (report an issue with images, the map-derived municipality and
the free-text `description`, which the backend now accepts and returns, track own issues, read own
notifications) and `Municipality_Admin_Web` (organization tree and boundary
maintenance, teams and assignments, categories, triage queue, verification queue, support ladder,
notifications, reports). Two constraints carry over: the UI is never a security control — every screen
is only a rendering of what `[Authorize]` and `ICurrentUserScope` already decided — and the two
upload endpoints are **multipart-only**, so the forms must post `multipart/form-data` with the
`images`/`attachments` part names the controllers bind (architecture.md §8). The read-model pass also
gives the frontends something they could not get before: list rows carry `images`,
`openResolutionAttemptId` and — for citizens — `resolutionSummary`, so a table row can show a thumbnail
count and the verification queue can act on a row without opening it first.


