# Frontend implementation context

Working document for the two Vue applications. It records what exists, what the real API contract is,
and the decisions that the UI must follow. Read this before touching `src/Citizen/Web` or
`src/Admin/Web`; the backend's own documents are `implementation-context.md` and `architecture.md`.

Status as of 2026-11-21: **no feature screen exists yet in either app.** Everything below marked
"verified" was measured against the repository and the running host today.

## 1. Current state of the two applications (verified)

Both apps are the hand-written skeleton described in architecture.md §7 — 17 files each, no UI kit,
no state library, no chart or map dependency:

| | Citizen | Admin |
| --- | --- | --- |
| path | `src/Citizen/Web` | `src/Admin/Web` |
| dev port | 5173 | 5174 |
| OIDC client id | `Municipality_Citizen_Web` | `Municipality_Admin_Web` |
| permission group | `MunicipalityCitizen` (3 parents + 5 leaves) | `MunicipalityAdmin` (7 parents + 26 leaves) |
| files | `config.ts`, `api/http.ts`, `auth/userManager.ts`, `auth/session.ts`, `router/index.ts`, `App.vue`, `views/HomeView.vue`, `views/CallbackView.vue`, `assets/main.css` | identical set |

Stack (from `package.json`, both apps): Vue `^3.5.44`, vue-router `^5.4.0`, oidc-client-ts `^3.5.0`,
Vite `^8.3.4`, TypeScript `5.9`, vue-tsc `^3.3.13`. `npm run build` = `vue-tsc --noEmit && vite build`.
`node_modules` is installed in both folders.

Already working and **must not be rewritten**:

- `auth/userManager.ts` — authorization-code + PKCE via `oidc-client-ts`, session in
  `sessionStorage`, callback at `/authentication/callback`.
- `auth/session.ts` — reads `GET /api/abp/application-configuration`, keeps `currentUser`
  (userName/name/email/roles) and `auth.grantedPolicies` filtered to the app's own group, and exposes
  `signIn`, `completeSignIn`, `signOut`, plus `apiReachable`/`error` state.
- `api/http.ts` — `request<T>(path, init)` attaches the bearer token, sets `Accept`/`Content-Type`,
  returns `undefined` for 204, and converts ABP problem-details into `ApiError(status, message, code)`.
- `api/http.ts` uses `credentials: 'omit'` — bearer token only, no cookies. Keep that.

`HomeView.vue` is a diagnostic page (API reachable? roles? granted permissions?). It stays reachable as
a diagnostics route but is not the citizen home.

## 2. Runtime prerequisites (verified today)

| Thing | Value |
| --- | --- |
| API host | `https://localhost:44387` — `/health-status` 200 |
| CORS | `Src.CorsOrigins = http://localhost:5173, http://localhost:5174` in the host `appsettings.json` |
| OIDC discovery | `/connect/authorize`, `/connect/token`, `/connect/userinfo`, `/connect/endsession`; scopes `openid email profile roles address Municipality` |
| Server-rendered account UI | `/Account/Login` 200, `/Account/Register` 200, `/Account/ForgotPassword` 200, `/Account/ConfirmEmail` **404** |
| SPA run | `cd src/Citizen/Web && npm run dev` / `cd src/Admin/Web && npm run dev` (local-development.md §"Run the web apps") |
| Env override | `.env.local` with `VITE_API_ORIGIN`, `VITE_OIDC_CLIENT_ID` (`.env.example` documents both) |
| Test data | the dev database holds `ims-*` probe fixtures (9 organizations, 3 teams, 14+ issues). The cleanup script was **not** executed |

Consequences the UI must handle: registration exists on the host, so the citizen app links out to
`/Account/Register` rather than inventing a form; email confirmation is not wired, so a fresh account
may need the `Citizen` role granted by an operator before it can report anything — the app must show a
clear "your account has no reporting permission yet" state rather than a blank screen.

## 3. API integration map (61 project routes, from the live swagger)

Everything is under `/api/citizen/...` or `/api/admin/...`. Response envelopes are ABP's
`PagedResultDto` = `{ totalCount: number, items: T[] }`.

### Citizen (9 routes)

| Method | Path | Permission | Notes for the UI |
| --- | --- | --- | --- |
| GET | `/citizen-categories` | `MunicipalityCitizen.Categories.View` | returns active categories **with** their `subCategories[]` — one call feeds the two selects |
| POST | `/citizen-issues` | `…Issues.Create` | **multipart/form-data only**: `categoryId`, `subCategoryId`, `description`, `latitude`, `longitude`, `address`, `images` (repeatable, ≤3, ≤5 MB, JPEG/PNG/WebP by magic bytes). Omit `images` for a report without photos. `description` is part of the required form, but the **contract** allows null — see §7.1 |
| GET | `/citizen-issues` | `…Issues.View` | query: `Status`, `Sorting`, `SkipCount`, `MaxResultCount` |
| GET | `/citizen-issues/{id}` | `…Issues.View` | `CitizenIssueDetailsDto` incl. `timeline[]` of `{status, changedAt}` |
| GET | `/citizen-issues/image?issueId=&imageId=` | `…Issues.View` | returns `FileContentDto` = `{fileName, contentType, content}` with **base64** bytes → build a data URL, do not treat it as a stream |
| GET | `/citizen-notifications` | `…Notifications.View` | query `UnreadOnly`, `Sorting`, paging |
| GET | `/citizen-notifications/unread-count` | `…Notifications.View` | `{count}` |
| POST | `/citizen-notifications/{id}/mark-as-read` | `…Notifications.MarkAsRead` | 204. Note the asymmetry: the **admin** equivalent needs only `Notifications.View` |
| POST | `/citizen-notifications/mark-all-as-read` | `…Notifications.MarkAsRead` | 204 |

Citizen issue fields: `id, trackingNumber, categoryId, categoryName, subCategoryId, subCategoryName,
description, latitude, longitude, address, status, creationTime, completedAt, images[],
resolutionSummary`.
**`description` is nullable** — the contract admits it, the citizen form requires it (§7.1) — and **there
is no priority field**.

### Admin (52 routes)

| Module | Routes | Permission leaf |
| --- | --- | --- |
| Issues | `GET /issues` (Status, Priority, CategoryId, SubCategoryId, TeamId, MunicipalityId, Keyword, CreatedFrom, CreatedTo, Sorting, paging), `GET /issues/{id}`, `POST /issues/{id}/set-priority`, `POST /issues/assign-team`, `POST /issues/reassign-team`, `POST /issues/mark-work-ready` (204), `POST /issues/submit-resolution` (**multipart**: `issueId`, `description`, `files` ≤5), `POST /issues/approve-resolution`, `POST /issues/reject-resolution`, `GET /issues/pending-resolutions`, `GET /issues/image`, `GET /issues/resolution-attachment` | `Issues.View`, `SetPriority`, `AssignTeam`, `MarkWorkReady`, `SubmitResolution`, `Verify`, `RejectResolution`; `RequestSupport` is granted but **no endpoint reads it** — opening a support request uses `SupportRequests.Create` |
| Organizations | `GET /organizations` (Type, ParentOrganizationId, Name, IsActive, paging), `GET/POST/PUT /organizations[/{id}]`, `POST /organizations/{id}/set-is-active`, `POST /organizations/{id}/set-boundary` (JSON `{wkt}`), `POST /organizations/assign-user-to-organization`, `DELETE /organizations/user-from-organization`, `GET /organizations/assigned-users` | `Organizations.View`, `Create`, `Update` — there is **no** `ManageBoundary` or `AssignUser` permission; boundary, user assignment/removal and `set-is-active` all require `Organizations.Update` |
| Teams | `GET /teams` (MunicipalityId, Name, IsActive, paging), `GET /teams/{id}`, `POST /teams`, `PUT /teams/{id}`, `POST /teams/{id}/set-is-active`, `GET /teams/{id}/members` (`{teamId, supervisor, employees[], employeeCount}`), `POST /teams/employee-to-team`, `DELETE /teams/employee-from-team`, `POST /teams/transfer-employee`, `POST /teams/assign-supervisor-to-team`, `DELETE /teams/supervisor-from-team` | `Teams.View`, `Create`, `Update`, `ManageMembers`, `AssignSupervisor` |
| Categories | `GET /categories` (ActiveOnly, Name, paging), `GET /categories/{id}`, `POST /categories/category`, `PUT/DELETE /categories/{id}/category`, `POST /categories/sub-category`, `PUT/DELETE /categories/{id}/sub-category` | `Categories.View`, `Manage` |
| Support requests | `GET /support-requests` (IssueId, FromOrganizationId, ToOrganizationId, Status, Priority, Sorting, paging), `GET /support-requests/{id}`, `POST /support-requests` (`{issueId, priority?, reason, requestedSupport}`), `POST /support-requests/{id}/accept|reject|fulfill` | `SupportRequests.View`, `Create`, `Accept`, `Reject`, `Fulfill` |
| Notifications | `GET /admin-notifications`, `GET /admin-notifications/unread-count`, `POST /admin-notifications/{id}/mark-as-read`, `POST /admin-notifications/mark-all-as-read` | `Notifications.View`, `Manage` (granted, no endpoint reads it) |
| Reports | `GET /reports/issue-summary` (MunicipalityId, TeamId, CreatedFrom, CreatedTo), `GET /reports/support-request-summary` | `Reports.View` |

`IssueSummaryDto` is the only dashboard data source and is real: `total, open, completed,
awaitingVerification, rejectedResolutions, averageProcessingMinutes, averageVerificationMinutes,
byStatus[], byPriority[], byCategory[], byTeam[], byMunicipality[]` where each entry is
`{key, label, count}`. `key` is a **nullable string** — a team or municipality with no issues still
appears, so a chart must handle zero rows without hiding them.

`GET /issues` and `GET /issues/{id}` return the same shape (`IssueDetailsDto : IssueDto`):
`id, trackingNumber, citizenId, municipalityId, currentTeamId, categoryId, categoryName, subCategoryId,
subCategoryName, latitude, longitude, address, description, priority, status, completedAt, creationTime,
images[], openResolutionAttemptId`, plus on details `resolutionAttempts[], teamAssignments[],
statusHistory[], priorityHistory[]`. The list rows already carry `images[]` and
`openResolutionAttemptId`, so a triage table can show thumbnails and an "awaiting review" marker without
opening each issue.

## 4. Wire-format rules that will bite

1. **Enums are integers on the wire.** `IssueStatus` 1..4 (Pending, InProgress, AwaitingVerification,
   Completed), `IssuePriority`/`SupportRequestPriority` 1..4 (Low, Medium, High, Critical),
   `ResolutionAttemptStatus` 1..3, `SupportRequestStatus` 1..4, `OrganizationType` 1..3,
   `NotificationKind` 1..12. TS mirrors these as numeric unions + Arabic label maps; never compare a
   status to a string.
2. **The two upload endpoints are multipart-only.** The JSON variants of
   `POST /api/citizen/citizen-issues` and `POST /api/admin/issues/submit-resolution` are not published;
   a JSON body answers 415. Do not set `Content-Type` when sending `FormData` — `http.ts` currently sets
   `application/json` whenever `init.body` exists, so the upload helpers must bypass that line.
3. **`FileContentDto.content` is base64**, not a URL. Image previews are `data:` URLs built in a
   composable, and the byte payload must not be kept in global state.
4. **Hidden equals missing.** An out-of-scope id and a nonexistent id both answer 404
   `Municipality:RecordNotFound`. Never render "you are not allowed to see this".
5. **409 means a workflow refusal** (15 mapped codes: concurrency and state-machine), 400 means invalid
   input or a rule like `IssueFileNotAccepted`, and **20 codes still answer 403** even though they are
   input/state refusals (implementation-context.md §5). The error mapper must therefore key on the
   `error.code`, not on the HTTP status, and fall back to the status only when the code is unknown.
6. **401 for anonymous API calls** (the host suppresses the login redirect for `/api`), so an expired
   token surfaces as `ApiError(401)` — that is the session-expiry hook: clear the OIDC user and route
   to sign-in with a "session ended" message, never a raw error.
7. **Timestamps are UTC**; display through `Intl.DateTimeFormat('ar', …)` with the user's zone.
8. **Tracking numbers are Latin-alphanumeric** (`yyMMdd-XXXXXX`). Inside an RTL page they must be
   wrapped in an element with `dir="ltr"` (or `unicode-bidi: isolate`), otherwise the bidi algorithm
   reorders them as `K4M7QP-261119`. This was reproduced in the identity preview screenshots.
9. **`Sorting` is accepted and ignored.** It exists only on the six inherited
   `PagedAndSortedResultRequestDto` inputs (`/issues`, `/issues/pending-resolutions`, `/support-requests`,
   `/citizen-issues`, both notification lists); `/organizations`, `/teams` and `/categories` have no
   `Sorting` parameter at all. No application service or read model reads the value — the server applies a
   fixed order per list (issue lists: `Priority desc, CreationTime asc, Id asc`). Do not build a sortable
   header that pretends to change server order; sort the current page client-side and label it as such.
   Paging is `SkipCount`/`MaxResultCount`.
10. **`Keyword`, `Name` and date filters are server-side.** Do not filter a page locally and present it
    as a filtered result set.

## 5. Authorization integration

- Roles: `SuperAdmin`, `Ministry`, `Governorate`, `Municipality`, `Supervisor`, `Employee`, `Citizen`.
- The granted list from `application-configuration` is the only source of truth for what the UI shows;
  `session.ts` already filters it to the app's group. Build `hasPermission(name)` on top of it and use
  it in route guards and `v-if` on actions.
- Data scope is **not** a UI concern: the server narrows every list by the caller's organization/team.
  A Ministry/Governorate user gets `MunicipalityId` filters because the API accepts them, not because
  the UI decides who may see what.
- Navigation must be role-shaped, not role-labelled: a Supervisor sees the verification queue and their
  team; an Employee sees assigned work and "العمل جاهز للمراجعة"; a Municipality officer sees triage,
  assignment and approve/reject; Ministry/Governorate see rollups and the support ladder.

The actual grants come from `MunicipalityAdminPermissionDataSeedContributor.RoleGrants` (26 admin leaves
total, 7 parents + 26 leaves, `MunicipalityCitizen` 3 parents + 5 leaves; SuperAdmin receives all 26):

| Role | Leaves granted (verbatim from the seed) |
| --- | --- |
| Ministry | `Issues.View`, `Organizations.View`, `SupportRequests.View/Create/Accept/Reject/Fulfill`, `Reports.View`, `Notifications.View` |
| Governorate | `Issues.View`, `Organizations.View`, `Teams.View`, `Categories.View`, `SupportRequests.View/Create/Accept/Reject/Fulfill`, `Reports.View`, `Notifications.View` |
| Municipality | `Issues.View/SetPriority/AssignTeam/Verify/RejectResolution/RequestSupport`, `Teams.View/Create/Update/ManageMembers/AssignSupervisor`, `Organizations.View`, `Categories.View`, `SupportRequests.View/Create`, `Reports.View`, `Notifications.View/Manage` |
| Supervisor | `Issues.View`, `Issues.SubmitResolution`, `Teams.View`, `Categories.View`, `Notifications.View` |
| Employee | `Issues.View`, `Issues.MarkWorkReady`, `Teams.View`, `Notifications.View` |

Two consequences for Phase 3: `GET /api/admin/teams` is scope-filtered to the caller's own team(s)
(`TeamsAppService.GetListAsync` passes `scope.TeamIds` for a non-global user), so Supervisor and Employee
can build "my team" from `Teams.View` without ever being able to list organizations — they hold no
`Organizations.View`, so their screens must not fetch `/api/admin/organizations` at all; and only
Municipality and SuperAdmin hold the teams/organizations/categories write leaves, so those CRUD screens
appear for exactly those two.

## 6. Frontend architecture decisions

Deliberate, and to be kept unless a real reason appears:

- **No component library, no Tailwind.** The existing convention is plain CSS with custom properties;
  a kit would produce exactly the generic dashboard look the brief forbids. One `styles/tokens.css`
  (color, spacing, radii, shadows, status colors) + `styles/base.css` + per-component scoped CSS.
- **No Pinia.** State that matters is the session (already a `reactive` singleton) and per-view server
  data. Global stores would duplicate what `composables/useAsync.ts` + route params already give, and
  the brief says no global state for data that does not need it.
- **Folder layout** (identical shape in both apps):

  ```
  src/
    api/            http.ts (exists) + issues.ts, categories.ts, notifications.ts, … one module per API area
    types/          hand-mirrored DTO/enum types, one file per area, no logic
    composables/    useSession, usePermissions, useAsync, usePagedList, useMap, useUpload, useToast
    components/      ui/ (Button, Field, Select, Chip, StatusChip, Dialog, Toast, Skeleton, EmptyState,
                        ErrorState, Pagination, DataTable) + domain/ (IssueCard, Timeline, MapPicker,
                        BoundaryMap, PhotoUploader, KpiTile, BarChart)
    views/          one folder per feature area
    router/         routes + guards (auth, permission)
    styles/         tokens.css, base.css
    config.ts       (exists)
  ```

- **API modules return typed data only** — no UI state, no toasts. Views own interaction; composables own
  repeated behavior; `types/` mirrors the contracts exactly, so a backend change shows up as a
  type error rather than a runtime surprise.
- **Charts are hand-built SVG** (`BarChart`, `StackedBar`) fed by `LabeledCountDto[]`. A chart library is
  a dependency for one screen; the reports surface is five count groups and a set of labelled bars.
- **Maps**: `leaflet` (~40 KB, MIT) is the one added dependency, decided 2026-11-21 (§7.4), used only by
  `components/domain/MapPicker.vue` (citizen) and `BoundaryMap.vue` (admin). Tiles are OSM in development
  behind `VITE_TILE_URL`; everything else stays dependency-free.
- **Animation**: CSS transitions + Vue `<Transition>`/`<TransitionGroup>` only — page fades, list
  enter/leave, dialog and drawer, skeleton shimmer, toast slide, form-step slide. All inside
  `@media (prefers-reduced-motion: reduce) { animation/transition: none }`. No animation library.
- **i18n**: Arabic-first, `dir="rtl"` in `index.html` and `lang="ar"`. Strings live in
  `src/i18n/ar.ts` with an `en.ts` mirror so a secondary language is a lookup swap, not a rewrite.
  Numbers/dates use `Intl` with the chosen locale. No UI kit means no third-party strings to translate.

## 7. Gaps between the brief and the real backend — decisions needed

### 7.1 The free-text description on a report — **closed 2026-11-21 from the backend side**

This item said "design around the current contract". The requirements owner then reversed that choice,
and the backend implemented it on 2026-11-21: `Issue.Description` exists (nullable, `nvarchar(4000)`,
migration `20261121124621_Phase4_IssueDescription`), `CreateIssueDto.Description` is
`[StringLength(4000)]` **without** `[Required]`, the multipart form binds a `description` field, and both
`IssueDto.Description` and `CitizenIssueDto.Description` return it in list and detail responses.

The contract decision stays as the owner phrased it — *"nullable في العقد + مطلوب في النموذج"*: **the API
accepts a report with no description, the citizen form requires one.** So:

- The submit flow is now category → sub-category → **description (required, max 4000 chars)** →
  location (map or device) → address (512 chars, optional next to the pin) → photos (≤3) → review. The
  review step still restates everything, description included.
- Validate the 4000 limit in the form (`maxlength` plus a counter), because the server answers 400 with
  a model-validation problem-details body, not a friendly code.
- Blank or whitespace-only text is stored as `NULL` by the aggregate, so never post spaces to mean
  "empty" — send nothing, or let the required field refuse it.
- Reports created before 2026-11-21 read back `description: null`. **Old and new rows must render
  together**: show "لا يوجد وصف" (or omit the row) rather than an empty box, and never assume the field
  is a string. The probes filed both cases: `261121-SFNXLZ` has Arabic text, `261121-JH7TM6` has none.
- `description` is **not** searchable: `Keyword` matches the tracking number only, so the admin list's
  search box must not promise text search.
- Do not confuse this field with the `description` part of `POST /issues/submit-resolution` — that one is
  the supervisor's resolution text (`ResolutionAttempt.Description`), a different column on a different
  entity, and it is required.

### 7.2 No "recent activity" endpoint

The admin dashboard's "recent activity" is served by `GET /issues` with a small page size — **and the
order the server actually applies is `Priority desc, CreationTime asc, Id asc`**, not
`creationTime desc`, because the `Sorting` parameter is ignored (§4 rule 9). Either present that queue as
"most urgent first" or sort the fetched page locally and label it as such; do not imply the server
honoured a sort it never read. The KPI strip comes from `reports/issue-summary`. That is real data; no
new endpoint is needed, but the dashboard must not promise a feed the API does not have.

### 7.3 No user-search endpoint for pickers

`AddEmployeeToTeam`, `AssignSupervisorToTeam` and `AssignUserToOrganization` take a **user id**. The only
read that yields candidate users is `GET /organizations/assigned-users`. Pickers must therefore be built
from that endpoint (users already bound to the municipality), which is also what the backend's role rules
require. A user who is not yet bound cannot be picked — the UI must say "bind the user to the
municipality first" instead of pretending a search exists.

### 7.4 Map and boundary tooling — **decided 2026-11-21: Leaflet + OSM tiles, development only**

Boundary maintenance needs a WKT polygon (`POST /organizations/{id}/set-boundary` → `{wkt}`), so the
admin screen must draw polygons and export WKT. Chosen: add `leaflet` (+ `leaflet` drawn via a small
hand-written polygon editor, not a plugin) for the citizen location picker and the admin boundary view,
with OSM raster tiles **in development only** — verified reachable. Because this is documented as a
dev-only dependency, the tile URL lives in `config.ts` behind `VITE_TILE_URL` so a government/contracted
tile service is a config swap, not a rewrite. Marker drag + "استخدم موقعي" (`navigator.geolocation`) cover
the citizen picker; the boundary view is read-only polygon + WKT textarea for paste/export.

### 7.5 Registration and email confirmation

`/Account/Register` answers 200 but `/Account/ConfirmEmail` answers 404, and no email sender is
configured (notifications are in-app only by design). Self-registration therefore produces an account
with no `Citizen` role and no way to confirm it. The citizen app links to registration with an honest
note, and the "no permission yet" state stays visible.

### 7.6 Priority is admin-only

`CitizenIssueDto` has no `priority`, so the citizen UI must not display or imply one. The brief's
"priority only if the backend exposes it" resolves to: not exposed to citizens.

## 8. Page map

### Citizen (`src/Citizen/Web`)

| Route | Page | API | Permission |
| --- | --- | --- | --- |
| `/` | home: welcome, primary "تقديم بلاغ", how-it-works, recent reports | `citizen-issues` (page 1), `citizen-categories` | `Issues.View` |
| `/reports/new` | guided form, 4 steps: (category + sub-category) → (map/device + address) → photos → review | `citizen-categories`, `citizen-issues` (multipart POST) | `Issues.Create` |
| `/reports/new/done` | confirmation + tracking number, copy action | response of the POST (kept in view state) | — |
| `/reports` | my reports list, status filter, paging | `GET /citizen-issues` | `Issues.View` |
| `/reports/:id` | details + timeline + images | `GET /citizen-issues/{id}`, `GET /citizen-issues/image` | `Issues.View` |
| `/notifications` | my notifications, unread filter, mark read | the four notification routes | `Notifications.View` |
| `/authentication/callback` | (exists) | — | — |
| `/diagnostics` | the current `HomeView` | `application-configuration` | — |

### Admin (`src/Admin/Web`)

| Route | Page | API | Permission |
| --- | --- | --- | --- |
| `/` | dashboard: KPI tiles, status/priority/category charts, recent issues | `reports/issue-summary`, `GET /issues` | `Reports.View` |
| `/issues` | triage queue: filters, table, paging | `GET /issues` | `Issues.View` |
| `/issues/:id` | issue detail: images, team history, status history, priority history, actions | `GET /issues/{id}` + the action routes | per action |
| `/verification` | pending resolutions queue | `GET /issues/pending-resolutions` | `Issues.Verify` |
| `/my-work` | employee: assigned issues + "العمل جاهز للمراجعة" | `GET /issues` (team scope), `mark-work-ready` | `Issues.MarkWorkReady` |
| `/support-requests` | the ladder: list, create, accept/reject/fulfil | `support-requests` routes | `SupportRequests.*` |
| `/organizations` | tree + detail + boundary map + assigned users | `organizations` routes | `Organizations.*` |
| `/teams` | teams, members, supervisor, transfer | `teams` routes | `Teams.*` |
| `/categories` | categories and sub-categories | `categories` routes | `Categories.Manage` |
| `/reports` | reports and statistics | both summary routes | `Reports.View` |
| `/notifications` | admin notifications | `admin-notifications` routes | `Notifications.View` |

## 9. Design foundation — **direction A «كلسي رسمي», chosen 2026-11-21**

`styles/tokens.css` carries these values. The colors, radii and status sets are the `.dir-a` set from the
rendered preview, so what was approved is what ships; `--accent-hover`, `--shadow-md`, the spacing and the
type scale were not exercised in the preview and are new here — they are the first place to look if a
rendered screen disagrees with the approved screenshot.

```
--font-ui: 'IBM Plex Sans Arabic'   --font-mono: 'IBM Plex Mono'
--bg: #F4F1EA      --surface: #FFFFFF   --ink: #17201F   --muted: #66716F
--line: #E3DCCE    --line-strong: #CFC6B4  --input-bg: #FCFBF8
--accent: #C8102E  --accent-hover: #A80D26  --accent-line: #E7B6BE  --focus: rgba(200,16,46,.14)
--success: #0F7B5F

--c-pending  #8A6300 / bg #FFF6E0 / border #F0DCAE
--c-progress #1B5FAA / bg #E9F1FB / border #C3D8F0
--c-verify   #6A4BA0 / bg #F1ECFA / border #D9CCEF
--c-done     #0F7B5F / bg #E5F3EE / border #B6DCCB
--c-critical #C8102E        (danger reuses --accent; info reuses --c-progress)

--space-1..8: 4 8 12 16 24 32 48 64
--r-sm 6px  --r-md 8px  --r-lg 12px  --r-chip 999px
--shadow-sm: 0 1px 2px rgba(23,32,31,.05)   --shadow-md: 0 2px 8px rgba(23,32,31,.08)
--fs-xs 12 … --fs-3xl 34   --lh-tight 1.25  --lh-body 1.65

Sidebar (admin chrome): #1B2422 / ink #F2F5F3 / link #A9B7B2 / active rgba(255,255,255,.10)
Table head: #FAF8F3
```

Semantic rules that hold regardless of palette: **red is an action color, not a decoration** — `--accent`
appears on the primary button, the critical-priority marker and the focus ring, and nowhere else;
`#0F7B5F` green appears only on `Completed` and success toasts; status chips always pair text + background
+ border so meaning never rests on hue alone (contrast on the four chips was read off the rendered
preview). No gradients, no glass, one shadow level per surface.

Status semantics, fixed: Pending = amber, InProgress = blue, AwaitingVerification = violet,
Completed = green, Critical priority = the red accent as **text plus a right border on the row** (right,
because the page is RTL) — never a full red card.

### 9.1 Typography

IBM Plex Sans Arabic as the UI face, IBM Plex Mono for tracking numbers and ids. Both are **self-hosted**
in `public/fonts/` (`woff2` subset, `font-display: swap`) — a government service must not depend on a
third-party CDN at render time. The preview used the Google Fonts `@import` only to render; that import
does not ship.

### 9.2 The three identity directions (rendered, for the record)

Open `C:\Users\baraa\AppData\Local\Temp\ims-fe-preview\identity-preview.html` in a browser, or view the
cropped screenshots `dir-a.png`, `dir-B.png`, `dir-C.png` in the same folder. Each shows a 390px citizen
screen and a 1100px admin screen with real Arabic copy and the four status chips. **A was chosen.**

| | A — «كلسي رسمي» | B — «أخضر بلدي» | C — «طيني دافئ» |
| --- | --- | --- | --- |
| face | IBM Plex Sans Arabic | Tajawal | Cairo |
| canvas | limestone `#F4F1EA` | cool sand `#EFF2EE` | warm sand `#FAF3EC` |
| primary | Jordanian red `#C8102E` | deep municipal green `#0E5C3A` | terracotta `#9E2B25` |
| shapes | 8px radii, pill chips, hairline borders | 4px radii, square chips, no shadows | 14px radii, soft shadows |
| chrome | dark charcoal-green sidebar | deep green sidebar, red reserved for danger | espresso sidebar, teal as the success/second color |
| reads as | institutional, document-like | austere, operational, dense | warm, civic, approachable |

## 10. Verification protocol (Phase 4)

1. `npm run typecheck` and `npm run build` in both apps (vue-tsc must be clean).
2. Both dev servers up, host up, and every workflow exercised **against the real API** with the seeded
   `ims-*` fixtures — no mock data anywhere.
3. Screenshots at 390×844 (citizen), 768×1024 (tablet), 1440×900 (admin desktop) for: citizen home,
   each submit step, confirmation, my reports, issue detail with timeline, notifications; admin
   dashboard, triage table with filters, issue detail with actions, verification queue, my-work,
   support ladder, organizations tree + boundary, teams, categories, reports.
4. Permission pass: log in as each of the six staff roles and confirm navigation and actions match the
   grant matrix; confirm a citizen session cannot reach an admin route.
5. Error states: 401 (expired session), 403, 404 (hidden == missing), 409 (workflow refusal), 400
   (oversize/non-image upload), empty list, API down.
6. `prefers-reduced-motion` on; keyboard-only walk of the submit form and the triage table; contrast
   check on every status chip.
7. Console must be free of errors/warnings on every page.

## 11. Phase status

| Phase | State |
| --- | --- |
| 1 — audit + design foundation | done: this document, the rendered identity options, and the three decisions recorded above (direction A, design around the current citizen contract, Leaflet + OSM dev tiles) |
| 2 — citizen portal | not started — **awaiting approval to write code** |
| 3 — admin portal | not started |
| 4 — polish + browser verification | not started |
