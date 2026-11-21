# CQRS read-model audit (2026-11-21)

Scope of this document: an audit of the **read side** of the backend as it exists today, what a
CQRS-style separation should change, whether database-level read models are justified, and the plan for
adding `Issue.Description`. It was written before any code change, from the code plus measurements taken
against the running host and the development database.

Everything here is labelled either **measured** (a probe or a query I ran and its output) or
**observed** (a property of the code that I read and can point at). Nothing is presented as a
performance problem unless it was measured as one.

Sections 1–10 are the pre-change audit and its measurements stay as written. **§11 records what was
actually implemented on 2026-11-21**, including the two places where the result differs from this plan;
the `Status:` lines added below point at it.

## 1. Current architecture

| Layer | Project | Read-side role today |
| --- | --- | --- |
| Contracts | `Municipality.{Admin,Citizen}.Application.Contracts` | Input/output DTOs, service interfaces |
| Application | `Municipality.{Admin,Citizen}.Application` | 12 app services; each GET filters through a repository then maps entities to DTOs, either inline or through `IssueDtoMapper` / `CitizenIssueDtoMapper` |
| Domain | `Municipality.Domain` | Aggregates + `*Manager` (the only writers) + repository **interfaces** |
| EntityFrameworkCore | `Municipality.EntityFrameworkCore` | 10 `EfCore*Repository` classes + 6 `*ModelConfiguration.cs` + `NtsMunicipalityBoundaryService` + `CurrentUserScope` (in Admin.Application) |
| HttpApi | `Municipality.{Admin,Citizen}.HttpApi` | Conventional ABP controllers + 2 explicit multipart controllers |

61 project-owned routes: 52 under `/api/admin`, 9 under `/api/citizen` (swagger baseline
`%TEMP%/swagger-check.json`, 117 method routes total including ABP's own).

There is **no** query layer, no read model, no view, no `FromSqlRaw`/`ExecuteSqlRaw` anywhere
(observed: `grep -rn "ToView|HasDbFunction|FromSqlRaw|ExecuteSqlRaw" src` → no hits outside migrations).

## 2. Existing read/write separation

Already present, and worth keeping:

- Writes go through `*Manager` → aggregate method → `UpdateAsync/InsertAsync(autoSave: true)` → local
  events. No app service mutates an entity directly (observed; `Issue` has only private setters and the
  workflow guards in `Issue.cs:113-289`).
- Reads never mutate; they project entity → DTO in the Application layer.
- Scope is resolved once per request and cached in `CurrentUserScope._scopeTask` (`CurrentUserScope.cs:64-68`).

Not present:

- **`AsNoTracking()` appears zero times in the whole `src` tree** (measured: `grep -rn "AsNoTracking" src`
  → 0 hits). Every read materialises tracked entities in the request's `DbContext`, including the
  heaviest ones (full `Issue` aggregates, `Organization` rows with an unbounded `nvarchar(max)` WKT).
- Reads and writes share one repository surface, so a caller that only needs six columns gets the whole
  aggregate and its concurrency stamp, extra-properties blob and audit columns.
- Projection logic is duplicated: the same "look up category/sub-category names for the ids in this
  page" block exists twice, in `IssueDtoMapper.GetNamesAsync` (`IssueDtoMapper.cs:83-98`) and
  `CitizenIssueDtoMapper.GetNamesAsync` (`CitizenIssueDtoMapper.cs:71-86`); a third variant of the
  id→name lookup is inlined in `ReportsAppService.cs:75-82` and a fourth in
  `SupportRequestsAppService.cs:180-186`.

## 3. Query inventory

Round trips are counted from the code path (one repository/`DbContext` await = one round trip on the
same connection). "Loads" is the widest thing that crosses the wire.

| Endpoint | Query path | Round trips | Loads |
| --- | --- | --- | --- |
| `GET /api/admin/issues` | scope + `GetCountAsync` + `GetPagedListAsync` + category names + sub-category names | 2 (+3–5 for a branch-scoped caller) | full `Issue` rows, **no children** |
| `GET /api/admin/issues/{id}` | scope + `FindWithDetailsAsync` + 2 name lookups | 4 | entire aggregate: images, attempts+attachments, team assignments, both histories |
| `GET /api/admin/issues/pending-resolutions` | scope + count + paged + 2 name lookups | 4 | full rows, no children |
| `GET /api/admin/issues/image`, `…/resolution-attachment` | scope + `FindWithDetailsAsync` + blob read | 2 + blob | entire aggregate to find one child row |
| `POST` on the 8 action routes | scope + `FindWithDetailsAsync` (in `IssueManager`) + update + name lookups | 3–4 | full aggregate — correct, this is the write path |
| `GET /api/citizen/citizen-issues` | count + paged + 2 name lookups | 4 | full rows, no children |
| `GET /api/citizen/citizen-issues/{id}` | `FindWithDetailsAsync` + 2 name lookups | 3 | entire aggregate |
| `POST /api/citizen/citizen-issues` | boundary candidates + tracking probe + category + sub-category + insert | 5 | `Organization` rows **including WKT** for every candidate municipality |
| `GET /api/citizen-categories` | categories (active) + **all** sub-categories | 2 | whole `SubCategory` table, filtered in memory (`CitizenCategoriesAppService.cs:33-40`) |
| `GET /api/admin/categories` | categories (filtered) + **all** sub-categories | 2 | whole `SubCategory` table, grouped in memory (`CategoriesAppService.cs:43-47`) |
| `GET /api/admin/organizations` | scope + count + paged + names | 2–6 | `Organization` rows incl. `BoundaryWkt` for rows the DTO never reads (it maps only `HasBoundary`) |
| `GET /api/admin/organizations/assigned-users` | scope + assignment count + assignment page + users | 4 | assignment entities + `IdentityUser` rows |
| `GET /api/admin/teams[/{id}]` | scope (up to 5) + team page/count | 2–6 | `Team` rows |
| `GET /api/admin/teams/{id}/members` | scope + `GetTeamInScopeAsync` + supervisor + employee count + employee page + users | 6–9 | assignment entities + users |
| `GET /api/admin/support-requests` | scope + count + paged + org names + issue tracking numbers | 5 | `SupportRequest` rows + orgs + issues |
| `GET /api/admin/reports/issue-summary` | scope + `GetListWithAttemptsAsync` + category + team + organization names | 4 | **every issue in scope with every resolution attempt**, no paging |
| `GET /api/admin/reports/support-request-summary` | scope + all requests in scope + org names | 3 | every request in scope |
| `GET /api/{citizen,admin}-notifications` | count + paged | 2 | notification rows (flat, no children) |
| `…/unread-count` | count | 1 | — |
| `POST …/mark-all-as-read` | load all unread + loop `MarkRead` + save | 2 | unread rows (write path; correct as-is) |

Current development data volume (measured, `SELECT COUNT(*)`): 20 issues, 12 images, 16 resolution
attempts, 7 attachments, 63 status-history rows, 19 priority-history rows, 16 team assignments,
219 notifications, 6 support requests, 19 blob rows totalling 1 330 bytes, 10 organizations (2 with a
boundary, 256 bytes of WKT in total), 3 teams, 2 categories, 2 sub-categories.

**This is the honest headline: there is no performance evidence at this volume.** Nothing in this
codebase is slow because of data size today, and I am not going to claim otherwise. The cases below rest
on correctness and on shape, not on invented milliseconds.

## 4. Identified inefficiencies

### 4.1 Measured — the list endpoints silently return no child data

`GetPagedListAsync` returns `Issue` aggregates without any `Include`, and the DTO mappers read the child
collections anyway (`IssueDtoMapper.cs:120-121`, `CitizenIssueDtoMapper.cs:91-94,110-118`). EF Core calls
the `protected Issue()` constructor, which initialises the collections to empty lists, so the reads
**succeed and yield empty** rather than throwing. Live probe against the running host:

```
ISSUE 261119-LLYJF3 | list: images 0 openAttempt null | detail: images 1 openAttempt cd9c6511-… attempts 1
ISSUE 261119-9UJZQN | list: images 0 openAttempt null | detail: images 1 openAttempt 4ccb9b51-… attempts 1
ISSUE 261119-976N6M | list: images 0 openAttempt null | detail: images 1 openAttempt 5a4f6774-… attempts 1
CIT LIST 261119-AAWUKS | images 0 summary null | detail: images 1 summary "ims fixed it properly"
11 of 20 issues have images or attempts in their detail response; every one of them reads as empty in
the list response. pending-resolutions: 4 rows, all with openResolutionAttemptId = null.
```

Consequences that matter:

- The admin verification queue cannot get the `attemptId` that `ApproveResolutionDto`/`RejectResolutionDto`
  require without a second detail call per row — an N+1 the frontend is forced into.
- `IssueDto.Images` and `CitizenIssueDto.Images` are always `[]` in lists, so a table row can never show
  a thumbnail count.
- `CitizenIssueDto.ResolutionSummary` is always `null` in "my reports", so a completed report looks
  unresolved in the list and the citizen must open it.

This is a **read-model defect**, not a data problem, and it is the primary justification for the change
in §5.

**Status (2026-11-21): fixed by Step 1.** The same probe, same host, same rows, is now the expected
output of the projected list. Re-running it after Step 4 (26 issues, the extra ones created by the
description probes):

```
admin list            14 of 26 rows carry images or an open attempt — in the list response, not only in
                      the detail: 261119-LLYJF3 images 1 openAttempt cd9c6511-…, 261119-9UJZQN images 1
                      openAttempt 4ccb9b51-…, 261119-976N6M images 1 openAttempt 5a4f6774-…
pending-resolutions   4 of 4 rows now return an openResolutionAttemptId (was: all null) — the
                      verification queue no longer needs a detail call per row to get the id it posts
citizen list          completed reports carry resolutionSummary (lengths 21/28 where the detail said
                      "ims fixed it properly"); rows without one are the open reports, correctly null
```

Nothing else in those three responses moved. Step 1's own before/after pair
(`%TEMP%/ims-capture-{before,after}.json`, 47 probes) has 136 differences and **135 of them are exactly
the two fields above** — `images: 0 → 1|2` and `openResolutionAttemptId: null → <guid>`, plus the matching
`resolutionSummary` lengths in the citizen list. The 136th is not a response change: the file-access block
was added to the probe script between the two runs, and its first result is the §9.2 scoping evidence —
`supImageOfOwnTeamIssue 200, supAttachmentOfOwnTeamIssue 200, supImageOfIssueOutsideTeam 404,
supAttachmentOfIssueOutsideTeam 404, adminImageOfAnyIssue 200, citizenImageOfOwnIssue 200,
citizenImageOfForeignImageId 404, adminImageOfForeignImageId 404`.
The same 47-probe capture re-run after Step 4 plus the unit-of-work fix (§11) diffs against its baseline
only by the four issues the description probes created — no existing row changed shape, order, scope
answer or status code.

### 4.2 Measured — every read is tracked

0 `AsNoTracking` occurrences. In practice: `GET /api/admin/issues` with `MaxResultCount=20` puts 20
`Issue` roots plus 2 category and 2 sub-category rows in the change tracker; a report call puts 20
issues + 16 attempts + 10 organizations + names in it. Nothing writes, so today it is only memory and
CPU. The risk is a future caller that mutates a read-loaded entity and gets an implicit `UPDATE` from the
unit of work's automatic save — a class of bug that is invisible in tests and visible in production.

**Status (2026-11-21): closed on the read side.** Measured now: `grep -rn "AsNoTracking" src` → 28 hits
across 9 files — the two query stores (every method projects untracked by construction) plus the read
methods of the team, employee-assignment, support-request, user-organization-assignment, notification,
sub-category and category repositories. Left tracked on purpose, each with a comment naming the mutation
that follows: `FindByNameAsync` (manager uniqueness check), `FindCurrentByUserIdAsync` (a manager ends the
returned assignment), `FindOpenAsync` / `FindWithDetailsAsync` (workflow writes).
`HasActiveTeamAsync` and `TrackingNumberExistsAsync` needed nothing — `AnyAsync` materialises no entity.
No write method was touched, and `EfCoreIssueRepository` / `EfCoreOrganizationRepository` still carry zero
`AsNoTracking()`: both exist to load aggregates for writes.

### 4.3 Observed — `Organization.BoundaryWkt` is `nvarchar(max)` and is loaded by every organization read

`MunicipalityDbContextModelSnapshot.cs:528` maps `BoundaryWkt` to `nvarchar(max)`; the domain allows
1 048 576 characters (`Organization.cs:101`). Three hot paths read that column without needing it:

- `CurrentUserScope.ResolveCoreAsync` (`CurrentUserScope.cs:212-243`) — the assigned organization plus
  `GetDescendantsAsync`, which is one query per hierarchy level (`EfCoreOrganizationRepository.cs:44-80`).
  It consumes only `Id`, `Type`, `ParentOrganizationId`.
- `GET /api/admin/organizations` — maps `HasBoundary = BoundaryWkt != null` (`OrganizationsAppService.cs:229`).
- `NtsMunicipalityBoundaryService.FindMunicipalityIdAtAsync` — this one genuinely needs the WKT (it is
  the point-in-polygon test), and it already narrows candidates in SQL with the envelope columns.

At 256 bytes of stored WKT this costs nothing today. It is a shape problem: the envelope-index design
exists precisely so candidate filtering happens in SQL, and the entity read defeats it for the paths that
never touch geometry. A real Jordanian boundary polygon is thousands of coordinates; a ministry-level
scope resolution would then pull every descendant municipality's full polygon per request.

**Status (2026-11-21): closed, and measured from the host's own log.** The three statements that actually
run now (`%TEMP%/ims-sql-evidence.txt`):

```
scope, own node      SELECT TOP(1) [a].[Id], [a].[Type]                    FROM [AppOrganizations]
scope, subtree       SELECT [a].[Id], [a].[ParentOrganizationId], [a].[Type] FROM [AppOrganizations]
organizations list   SELECT [a].[Id], [a].[Name], [a].[Type], [a].[ParentOrganizationId], [a].[IsActive],
                     CASE WHEN [a].[BoundaryWkt] IS NOT NULL THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END
                       AS [HasBoundary]
```

Across the whole probe pass, `BoundaryWkt` is referenced by four statements and only one of them selects
it: `SELECT [a].[Id], [a].[Name], [a].[BoundaryWkt]`, the point-in-polygon candidate query in
`NtsMunicipalityBoundaryService`, where the text *is* the answer. The other three mention it only inside
`CASE … IS NOT NULL` or the envelope predicates. The polygon is now on the wire in exactly one place.

### 4.4 Observed — the reports aggregate in memory over unbounded rows

`GetIssueSummaryAsync` calls `GetListWithAttemptsAsync` (no paging, no projection) and then counts,
averages and groups in C# (`ReportsAppService.cs:62-113`). The scope filter is in SQL, which is the
important part, and the in-memory tally is deliberate: it keeps zero-count buckets for every status and
priority so the charts stay stable. The two real problems are (a) unbounded row count for a dashboard
call, and (b) it loads whole aggregates to compute six scalar values and five tallies.

### 4.5 Observed — small read smells

- `GET /citizen-categories` and `GET /admin/categories` load the **entire** `SubCategory` table and
  filter/group in memory instead of `WHERE CategoryId IN (…)` (`CitizenCategoriesAppService.cs:33`,
  `CategoriesAppService.cs:43`). Correct, but scales with the table, not with the page.
- `GET /issues/image` and `/issues/resolution-attachment` load the **entire aggregate** (5 includes) to
  locate one child row by id (`IssuesAppService.cs:223-251`, `CitizenIssuesAppService.cs:115-139`).
- `SupportRequestsAppService.MapAsync` runs an extra `GetListAsync` over `IIssueRepository` for tracking
  numbers — a fourth id→name lookup variant.
- Both list inputs inherit `PagedAndSortedResultRequestDto`, so swagger publishes a `Sorting` query
  parameter, and **nothing reads it** (measured: `grep -rn "Sorting"` across `Admin.Application`,
  `Citizen.Application` and `Municipality.EntityFrameworkCore` → 0 hits). The order is fixed in
  `EfCoreIssueRepository.cs:52-58`. Either the parameter is implemented or it stops being advertised;
  implementing it is a behaviour change on a live route, so it is a decision, not part of Step 1–3.
  `Keyword` likewise matches the tracking number only (`GetIssuesInput.cs:26-28`).
- Citizen `mark-as-read` requires `Notifications.MarkAsRead`; the admin equivalent requires
  `Notifications.View` (`CitizenNotificationsAppService.cs:54,69` vs `AdminNotificationsAppService.cs:60,78`).
  Asymmetric, intentional-looking, and worth leaving alone — recorded here so the UI does not guess.
- Test coverage for the read side: **none**. The whole `test/` tree mentions `Issue` in exactly one file
  (`RoleAndPermissionSeedTests.cs`, permission names only), and EF tests run on **SQLite**
  (`MunicipalityEntityFrameworkCoreTestModule.cs:50,61`), so the filtered indexes
  (`ModelFilterSql.OpenResolution`) and `nvarchar(max)` behaviour are not exercised by any test today.

**Status (2026-11-21):**

- Sub-categories: one `WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[CategoryId] IN
  (@categoryIds1, @categoryIds2) ORDER BY [a].[Name], [a].[Id]` for both category endpoints (measured in
  the host log), replacing the whole-table load plus in-memory filter/group.
- The two file endpoints: one statement, `CROSS APPLY` over the child collection, carrying the parent's
  `CitizenId`/`MunicipalityId`/`CurrentTeamId` so the visibility check runs on the row it returned —
  `SELECT TOP(1) [a1].[Id], [a1].[StorageKey], [a1].[FileName], [a1].[ContentType], [a1].[FileSize],
  [a].[CitizenId] AS [IssueCitizenId], …`. Measured answers after the change: in-team image 200,
  in-team attachment 200, image of an issue outside the supervisor's team 404, attachment likewise 404,
  admin any issue 200, citizen own issue 200, citizen foreign image id 404, admin foreign image id 404.
- Support requests: the tracking-number lookup now goes through `GetTrackingNumberRowsAsync` (two columns
  on the clustered key) and the organization names through `GetListRowsAsync`; `IIssueRepository` is no
  longer injected into `SupportRequestsAppService` at all.
- `Sorting`: **unchanged and still advertised**, exactly as §4.5 predicted — implementing it would change
  the order of a live route, which is a decision for the frontend work, not a read-model task. Recorded in
  `frontend-implementation-context.md` so the UI stops treating it as working.
- Test coverage: the 66 EF Core tests now exercise the stores through `CurrentUserScope`, the organizations
  and teams app services, and the issue/support-request lifecycles, on SQLite; the SQL Server side is
  covered by the probe pass. `ModelFilterSql`'s filtered unique index remains SQL-Server-only behaviour
  with no test — unchanged, and still worth knowing.

## 5. Recommended read models (implement)

All of these are EF projections with `AsNoTracking()`, in the existing `Municipality.EntityFrameworkCore`
project, consumed by the existing app services. No new layer, no MediatR, no generic repository, no
CQRS folder structure, no change to routes, permissions, DTO shapes, filters, paging or ordering.

| Read model | Replaces | Effect |
| --- | --- | --- |
| `IIssueQueryStore.GetListAsync(IssueListFilter, paging) → List<IssueListRow>` | count+page+2 name lookups in both list endpoints | one round trip; joins category/sub-category names; selects the images collection and the open attempt id **in the same query**, which fixes §4.1 |
| `IIssueQueryStore.GetAsync(id) → IssueDetailRow?` (issue + images + attempts + attachments + 4 child collections, projected) | `FindWithDetailsAsync` for the two GET detail endpoints | keeps the response identical, stops tracking the aggregate on reads |
| `IIssueQueryStore.GetFileReferenceAsync(issueId, imageId)` / `(attemptId, attachmentId)` | full-aggregate loads in the two file endpoints | one row lookup; **scoping must be re-applied**: today the visibility check runs on the loaded aggregate, so the projection has to carry `MunicipalityId`, `CurrentTeamId`, `CitizenId` for the same check |
| `IOrganizationQueryStore.GetForScopeAsync(ids) → List<OrganizationScopeRow>` (`Id`, `Type`, `ParentOrganizationId`) | the entity loads inside `CurrentUserScope` | removes WKT from the hottest read in the admin API |
| `IOrganizationQueryStore.GetListAsync(...) → List<OrganizationListRow>` (with `HasBoundary = BoundaryWkt != null` computed in SQL) | the organizations list | same response, no polygon over the wire |
| `IIssueQueryStore.GetReportRowsAsync(filter) → List<IssueReportRow>` (`Status`, `Priority`, `CategoryId`, `CurrentTeamId`, `MunicipalityId`, `CreationTime`, `CompletedAt`, `AttemptCount`, `RejectedCount`, `FirstVerifiedAt`) + SQL-side group counts for the five tallies | `GetListWithAttemptsAsync` for reports | bounded payload, tally keeps the zero buckets (universe still supplied from enums, not from rows) |
| `ISubCategoryQueryStore.GetByCategoryIdsAsync(ids)` (one `WHERE CategoryId IN`) + reuse in both category endpoints | full-table load + in-memory filter | scales with the page |
| `INotificationQueryStore` — **not** introduced; add `AsNoTracking()` to the two read methods in `EfCoreNotificationRepository` | — | the entity is already flat; a projection would be ceremony |

Naming convention: `*QueryStore` (query-only) beside the existing `EfCore*Repository` (writes and
aggregate loads). **Correction, found while implementing:** the read rows cannot live in the
EntityFrameworkCore project — `Municipality.{Admin,Citizen}.Application` references Domain and Contracts
only, so the row types and the store *interfaces* are in `Municipality.Domain` (`Issues/`,
`Organizations/`), and only the implementations are in `Municipality.EntityFrameworkCore`. The rows stay
internal to the read path; the **DTOs in Contracts do not change**, so no consumer is broken.
`IssueDtoMapper` / `CitizenIssueDtoMapper` keep their public shape and take the read rows instead of
aggregates for the list/detail paths — the mappers then hold no queries at all, only presentation mapping,
and the id→name lookups disappear because the projection carries the names.

**Status (2026-11-21): all eight rows of that table are in the code**, with the differences below — each
of which is the smaller change, not a new idea:

| Drafted as | Shipped as | Why |
| --- | --- | --- |
| `IIssueQueryStore.GetAsync(id)` | `GetDetailAsync(id)` | "Get" implied a single row; the method returns the issue plus its four child collections |
| `GetFileReferenceAsync(imageId)` / `(attachmentId)` | `GetImageFileAsync(issueId, imageId)`, `GetResolutionAttachmentFileAsync(issueId, attemptId, attachmentId)` | the ids of the owning aggregate are part of the query, not an overload detail |
| `IOrganizationQueryStore.GetForScopeAsync(ids)` | `GetScopeRowAsync(id)`, `GetScopeRowsAsync(ids)`, `GetDescendantScopeRowsAsync(ancestorId)` | `CurrentUserScope` asks three different questions — its own node, a set of nodes, the subtree — and one method with an optional flag would have hidden which one costs a round trip |
| `ISubCategoryQueryStore.GetByCategoryIdsAsync` | `ISubCategoryRepository.GetByCategoryIdsAsync` | one query does not earn a second surface beside the repository it belongs to; the store boundary is where a *projection* is needed, and this one returns entities the caller already maps |
| report rows "`+ SQL-side group counts for the five tallies`" | projected rows, tally still in C# | the summary returns zero-count buckets for every status and priority (the universe comes from the enums, not the rows) plus two average durations; a single `GroupBy` gives neither, and the payload that mattered — whole aggregates — is gone |

`INotificationQueryStore` was **not** introduced, exactly as §5 recommended: the notification entity is
already flat, so `AsNoTracking()` went on `EfCoreNotificationRepository.GetPagedListAsync` instead.

## 6. Queries that should stay simple EF reads

Deliberately untouched, because a read model would add indirection without adding value:

- Notifications list/unread-count (flat entity, one table, real paging).
- Teams list and `TeamDto` mapping (single table, no children).
- Support-request list/detail — keep the repository call, add `AsNoTracking`, and replace only the two
  id→name lookups with the shared organization/tracking-number projections.
- Categories/sub-categories CRUD reads other than the §5 sub-category fetch.
- Every `FindWithDetailsAsync` reached from a **write** path (`IssueManager`, `OrganizationManager`,
  `TeamManager`, `SupportRequestManager`) — the aggregate must be tracked and complete there. This is the
  line CQRS must not cross: reads get projections, writes keep aggregates.
- `MarkAllReadAsync` — it is a write; loading the rows and calling `MarkRead` is the correct shape.
- `NtsMunicipalityBoundaryService.FindMunicipalityIdAtAsync` — the geometry is the point; only its
  fetch becomes a projection (`Id`, `BoundaryWkt`) so the audit columns stop travelling with it.

## 7. SQL Views — verdict: none now

Three candidates were considered.

| Candidate | Why a view was suggested | Verdict |
| --- | --- | --- |
| `vw_IssueList` (issue + classification names + image count + open attempt) | the §4.1 defect | **No.** An EF projection with two `JOIN`s and one correlated subquery produces the same SQL, is typed, is covered by the existing indexes, and needs no database object to migrate, permission or keep in sync |
| `vw_IssueSummary` (grouped counts by status/priority/category/team/municipality) | unbounded in-memory tally | **No.** `GroupBy` + `Count()`/`Average()` in LINQ translates to SQL aggregates on the same indexed columns; the current index set (`(MunicipalityId, Status)`, `(Priority, CreationTime)`, `CategoryId`, `CurrentTeamId`) already covers the grouping keys |
| `vw_OrganizationScope` (organization subtree for scope resolution) | recursive hierarchy | **Not yet.** The chain is fixed at Ministry → Governorate → Municipality, so `GetDescendantsAsync` is at most two round trips today. A view (or a recursive CTE) only earns its keep if a fourth level or a deep tree appears |

Re-entry criteria — introduce a view when **at least one** of these is true, with the measurement written
into this document before the code:

1. A read exceeds its budget on production-shaped data (baseline: `AppIssues` > 100 000 rows, or P95 for
   `/api/admin/issues` > 200 ms with the projection in place).
2. The same non-trivial JOIN is needed by three or more endpoints and would otherwise be duplicated in
   LINQ (right now: none — §5's projections are shared by construction).
3. Reporting requires columns from tables the application layer has no entity for (cross-module joins
   with Identity users, e.g. "issues per assigned employee"), which LINQ over project entities cannot
   express without a raw query.

If a view does become justified, the convention to follow is in §10.

## 8. Dedicated read tables — verdict: none

A read/denormalised table brings a second write path, and the sync machinery is not free: an
outbox/retry loop, idempotent handlers (the ABP local event bus here is at-most-once per UoW and has no
retry today), a backfill procedure for rows that existed before the table, a rebuild path for schema
changes, and a consistency statement for readers. None of that is paid for by a system with 20 issues
and no measured latency problem, and the brief's own rule — "Do not add read tables merely because CQRS
is being introduced" — applies.

If one is ever added, it is only justified for the reports surface, and it must come with: update on
`IssueStatusChangedEvent`/`ResolutionApprovedEvent`/`ResolutionRejectedEvent` inside the same local-event
transaction; a documented "eventually consistent, lag ≤ N seconds" contract on the summary DTO; a
reconciliation job keyed on `Issue.LastModificationTime`; and an idempotency guard per event id.

## 9. Risks and migration considerations

1. **Response content changes without the contract changing.** After §5, `IssueDto.Images`,
   `openResolutionAttemptId` and `CitizenIssueDto.ResolutionSummary` start returning data where they
   return empty/`null` today. Properties, names and types stay identical; swagger diffs clean. It is the
   citizen/admin list screens that gain thumbnails and the verification queue that gains the `attemptId`
   it needs — this is the fix, not a side effect. Recorded here because "no API change" would be a lie.
2. **Scoping on projected reads.** `GetFileReferenceAsync` and the projected detail lose the aggregate
   that the current visibility check reads. The projection must carry `MunicipalityId`, `CurrentTeamId`,
   `CitizenId`, and the same `IsVisible`/owner test must run against it, or the change quietly turns a
   404 into a 200 for an out-of-scope id. This is the highest-risk line in the whole plan and the first
   thing to verify with probes.
3. **Reads must not become writes.** A projected read cannot save; if a future caller needs to mutate,
   it must load the aggregate through the manager. Keep `AsNoTracking()` on the projection path only.
4. **`Issue.Description` migration.** One `ALTER TABLE … ADD Description nvarchar(4000) NULL`. Nullable
   is what keeps it safe: no backfill, no default, no rewrite of the 20 existing rows, and old rows read
   with `description: null`. Applied **only** through `Municipality.DbMigrator` run from its own
   directory (the standing rule), never `dotnet ef database update` against the host.
   *Done 2026-11-21; §11 has the measured schema and the pre-existing-row read-back.*
5. **The frontend decision this brief reverses.** `frontend-implementation-context.md` §7.1 records
   "design around the current contract, no description field", chosen 2026-11-21. This brief overrides
   it. The doc must be updated as part of Phase 4 so the two documents stop disagreeing, and the citizen
   submit flow gains the free-text step the brief originally wanted.
   *Reconciled in Step 5: `frontend-implementation-context.md` §7.1 now says the field is supported, and
   the submit flow lists the description step.*
6. **SQLite tests vs SQL Server reality.** EF tests run on SQLite; the filtered unique index
   (`UX_AppResolutionAttempts_IssueId_Open`) and `nvarchar(max)` are SQL Server behaviour and were never
   covered. Projections translate differently per provider, so a projection needs both a test (LINQ
   correctness, scoping) and a live probe against SQL Server (the response shape).
   *Both halves were needed, as written: the probes found nothing the tests later caught (§11, the
   unit-of-work defect), and the tests cannot see the SQL Server column types (§9.4).*
7. **Nothing here changes permissions, roles, error codes, routes, workflow transitions or file rules.**
   The 20 error codes that still answer 403 stay untouched; `ims-cleanup.sql` is still not executed.

## 10. Implementation plan and scope

Order matters: the correctness fix first, then the tracking hygiene, then Description last because it is
the only step with a database migration.

**Step 1 — issue read models (fixes §4.1).**
`Municipality.EntityFrameworkCore/Issues/IssueQueryStore.cs` (+ `IIssueQueryStore.cs` in the same folder,
`IssueListRow`/`IssueDetailRow`/`IssueReportRow` beside it), `EfCoreIssueRepository` untouched for the
write paths. `IssueDtoMapper`/`CitizenIssueDtoMapper` take read rows. `IssuesAppService.GetListAsync`,
`GetAsync`, `GetPendingResolutionsAsync`, `GetImageAsync`, `GetResolutionAttachmentAsync` and the three
citizen GETs switch to the store. Verification: probe the same three endpoints before/after on the same
ids (the §4.1 table becomes an expected-output table), plus the scoping probe as an unrelated-municipality
caller.

**Step 2 — organization scope/list projections (§4.3).**
`OrganizationQueryStore` with `GetForScopeAsync` and `GetListAsync(hasBoundary)`; `CurrentUserScope` and
`OrganizationsAppService` consume them; `NtsMunicipalityBoundaryService` gets a `(Id, BoundaryWkt)`
projection. Verification: response-identical probes against `/organizations`, `/organizations/{id}` and a
Governorate-scoped list.

**Step 3 — tracking + small reads (§4.2, §4.5).**
`AsNoTracking()` on the remaining read methods in the notification, team, organization-assignment,
sub-category and support-request repositories; `WHERE CategoryId IN` for both category endpoints;
drop the extra issue lookup in `SupportRequestsAppService` in favour of Step 1's store.
Verification: swagger diff must be byte-identical; s3/s4/s5/s7/s8/s9 probes unchanged.

**Step 4 — `Issue.Description` end-to-end.**
Domain: `Issue.Description` (nullable, `Check.Length` at `IssueConsts.DescriptionMaxLength` = 4000, the
const this feature finally names), constructor parameter, `IssueManager.CreateIssueAsync` signature.
Contracts: `CreateIssueDto.Description` (`[StringLength(4000)]`), `CitizenIssueDto`/
`CitizenIssueDetailsDto`/`IssueDto`/`IssueDetailsDto` gain `description`. Persistence: EF config +
migration (`Add Description nvarchar(4000) NULL`) applied through DbMigrator. HTTP: `CreateIssueWithFilesForm`
gains `Description` and the multipart controller copies it into the DTO (field name `description`); the
projections select it. Out of scope: search/keyword matching on description (a `LIKE` on `nvarchar(max)`-ish
text is exactly the kind of slow read that would need its own decision), report columns, notifications.
Verification: multipart POST with and without `description`, with 4001 chars, with description + 3 images
in one request; an existing row (no description) reads back `null` in both portals.

**Step 5 — documentation.**
Update `implementation-context.md` (read-path section, open items §7.10 for reports and §7.1 for the
description gap closing), `architecture.md` (the read-model convention, only because §5 changes how a
reader is written), `frontend-implementation-context.md` (§7.1 becomes "supported", the submit flow gains
the description step, the mark-as-read permission row corrected, and the "server-side sorting" note
corrected per §4.5).

**Deliberately not in scope:** SQL views, read tables, a second database, MediatR, `IQueryHandler`
abstractions, changing any route/permission/workflow rule, frontend changes, touching the 20 unmapped
error codes, executing the cleanup script.

**Verification available for the whole pass:** `%TEMP%/ims-lib.mjs` (token + call helpers), s3 lifecycle,
s4 upload, s5 support, s7 workflow, s8/s9 audits, `swagger-check.json` for the route diff, and
`ims-soc-scan.js` for the architecture scanner. Build is `dotnet build Municipality.slnx`.

## 11. What was implemented (2026-11-21)

Steps 1–5 of §10 ran in that order, each built and verified before the next started.

**Step 1 — issue read models.** `IIssueQueryStore` (Domain) + `EfCoreIssueQueryStore`
(EntityFrameworkCore) with `GetCountAsync`, `GetListAsync`, `GetListRowAsync`, `GetDetailAsync`,
`GetImageFileAsync`, `GetResolutionAttachmentFileAsync`, `GetIssueReportRowsAsync`,
`GetResolutionAttemptReportRowsAsync`, `GetTrackingNumberRowsAsync`; the row types
(`IssueListRow`, `IssueDetailRow`, `IssueImageRow`, `ResolutionAttemptRow`, `ResolutionAttachmentRow`,
`IssueTeamAssignmentRow`, `IssueStatusEventRow`, `IssuePriorityEventRow`, `IssueFileReferenceRow`,
`IssueReportRow`, `ResolutionAttemptReportRow`, `IssueTrackingNumberRow`) sit beside the interface in
Domain. Both admin issue GETs, the pending queue, both file GETs, the reports service and the three
citizen GETs now read through it; `IssueDtoMapper` / `CitizenIssueDtoMapper` map rows and hold no queries.
The write paths still use `IIssueRepository.FindWithDetailsAsync`.

**Step 2 — organization projections.** `IOrganizationQueryStore` + `EfCoreOrganizationQueryStore`
(`GetCountAsync`, `GetListAsync`, `GetListRowAsync`, `GetListRowsAsync`, `GetScopeRowAsync`,
`GetScopeRowsAsync`, `GetDescendantScopeRowsAsync`, `GetOverlappingBoundaryRowsAsync`,
`GetBoundaryCandidatesAsync`); `OrganizationListRow`/`OrganizationScopeRow`/`OrganizationBoundaryRow` in
Domain. `CurrentUserScope`, `OrganizationsAppService`, `NtsMunicipalityBoundaryService` and the reports
name lookups consume it. The overlap test moved from C# to SQL envelope predicates; the exact
point-in-polygon test stays in `NtsMunicipalityBoundaryService`.

**Step 3 — tracking + small reads.** `AsNoTracking()` on the read methods listed in §4.2, the sub-category
`GetByCategoryIdsAsync` on both category endpoints, and the support-request lookups through stores.

**Step 4 — `Issue.Description`.** See §9.4/§9.5 and `implementation-context.md`; the field is nullable in
the contract, required by the citizen form, `nvarchar(4000)` in SQL Server, one `AddColumn` in migration
`20261121124621_Phase4_IssueDescription`, applied through `Municipality.DbMigrator`.

**The one defect the plan did not predict — and the tests caught.** Swapping repository calls for plain
`ITransientDependency` stores silently removed **unit-of-work participation**: ABP's repositories join or
start the ambient UoW, so `IDbContextProvider<T>.GetDbContextAsync()` always had one; the new stores did
not. Nothing showed up in the HTTP probes, because every production caller is an application service and
already has an ambient UoW. It surfaced as 12 failures in `Municipality.EntityFrameworkCore.Tests`
(`Volo.Abp.AbpException : A DbContext can only be created inside a unit of work!`) in the tests that call
`ICurrentUserScope` directly — i.e. outside a request, which is a legitimate way to use the service. Fix:
`IUnitOfWorkEnabled` on `EfCoreOrganizationQueryStore` and `EfCoreIssueQueryStore`, which is the marker
ABP's own repositories carry. **Lesson for the next projection:** a read store that replaces a repository
must replace its unit-of-work behaviour too, and the test suite is what proves it — the passing probes
would not have.

**Verification (all of it re-run against the final build):**

| Check | Result |
| --- | --- |
| `dotnet build Municipality.slnx` | 0 errors (1 pre-existing warning: `MunicipalityHttpApiHostModule.cs:372` unreachable code) |
| `dotnet test Municipality.slnx` | 92 passed, 0 failed (26 Domain + 66 EntityFrameworkCore) |
| 47-probe read capture vs Step-1 baseline | 136 differences, all in the two §4.1 fields becoming populated (+ the probe block added between runs) |
| same capture re-run after Step 4 + UoW fix | only the 4 issues the description probes created; no existing row changed shape, order, scope answer or status code |
| swagger | byte-identical between the Step-4 capture and the final build; vs the pre-Phase-4 doc: 5 additive `description` properties (4 DTOs + 1 inline multipart form property) out of 180 schemas / 94 paths, nothing removed or renamed |
| generated SQL (`%TEMP%/ims-sql-evidence.txt`) | as quoted in §4.3/§4.5 |
| database | `AppIssues.Description` `nvarchar(4000)` (8 000 bytes), `is_nullable = 1`; before the probes 22 rows, 0 with a description; a pre-migration row reads back `description: null` in both portals |
| routes / permissions / workflow | unchanged; the 20 error codes that answer 403 untouched; `ims-cleanup.sql` not executed |
