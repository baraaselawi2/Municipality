# Local development

Everything below was executed and verified on 2026-10-17, the Phase-2 parts again on 2026-10-24, and
the Phase 3–10 parts on 2026-11-19, on Windows 11 (`.NET 10.0.400` SDK, Node `v24.18.0`, ABP CLI
`3.1.5`).

## 1. Prerequisites

| Tool | Version used | Check |
| --- | --- | --- |
| .NET SDK | 10.0.400 (`net10.0` target) | `dotnet --version` |
| ABP CLI | 3.1.5 | `abp --version` |
| dotnet-ef | 10.0.13 (updated from 10.0.8 for the Phase-2 design packages) | `dotnet ef --version` |
| Node / npm | 24.13.1 / 11.8.0 | `node -v`, `npm -v` |
| SQL Server | LocalDB 17.0 (SQL Server 2025 Express) | `sqllocaldb info` |

## 2. Database

The solution expects a SQL Server database named `Municipality`. A dedicated LocalDB instance is
used so that an existing `(localdb)\MSSQLLocalDB` stays untouched:

```bash
sqllocaldb create CityIMS 17.0 -s
sqllocaldb info CityIMS
```

Connection string (Windows authentication, no password belongs in any file):

```
Server=(localdb)\CityIMS;Database=Municipality;Trusted_Connection=True;Integrated Security=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

It lives in `src/Common/Municipality.DbMigrator/appsettings.json` and
`src/Municipality.HttpApi.Host/appsettings.json`. Change both, or override with
`appsettings.secrets.json`.

If your machine cannot reach LocalDB at all, any SQL Server express/standard instance works — the
solution has no LocalDB-specific dependencies.

## 3. Secrets and configuration

`appsettings.json` is safe to commit. Machine-specific or secret values belong in
`appsettings.secrets.json`, which is gitignored (`**/appsettings.secrets.json`) and loaded by
`AddAppSettingsSecretsJson()` in `Program.cs`.

For the host, copy the documented example and fill it in:

```bash
cp src/Municipality.HttpApi.Host/appsettings.example.json \
   src/Municipality.HttpApi.Host/appsettings.secrets.json
```

Keys that must not stay in `appsettings.json`:

- `AuthServer:CertificatePassPhrase` — passphrase of `openiddict.pfx`.
- `StringEncryption:DefaultPassPhrase`.

Never commit `openiddict.pfx` (`*.pfx` is gitignored) or a real connection string.

## 4. The signing certificate

OpenIddict signs identity tokens with `src/Municipality.HttpApi.Host/openiddict.pfx` in **all**
environments. `MunicipalityHttpApiHostModule.PreConfigureServices` sets
`AddDevelopmentEncryptionAndSigningCertificate = false` deliberately: the ASP.NET Core development
certificate on this workstation exists in `CurrentUser\My` but its private key is unreadable
(`CryptographicException: Keyset does not exist`), which makes `/connect/authorize` fail while
issuing the code. Relying on the OS development certificate therefore breaks a fresh clone.

If `openiddict.pfx` is missing, create one that is never shared and record its passphrase in
`appsettings.secrets.json`:

```powershell
$pass = 'a-passphrase-you-keep-locally'
$rsa  = [Security.Cryptography.RSA]::Create(3072)
$req  = [Security.Cryptography.X509Certificates.CertificateRequest]::new(
          'CN=Municipality OpenIddict', $rsa,
          [Security.Cryptography.X509Certificates.HashAlgorithmName]::SHA256,
          [Security.Cryptography.X509Certificates.RSASignatureFormat]::Pkcs1)
$cert = $req.CreateSelfSigned([DateTimeOffset]::UtcNow.AddDays(-1), [DateTimeOffset]::UtcNow.AddDays(365))
[IO.File]::WriteAllBytes("$PWD/src/Municipality.HttpApi.Host/openiddict.pfx", $cert.Export('Pfx', $pass))
```

The browser-facing Kestrel endpoint is separate. `dotnet run` with the default profile binds
`https://localhost:44387`, which needs a trusted development certificate
(`dotnet dev-certs https --trust`). Where that is not available, run the host over plain HTTP —
OpenIddict's transport-security requirement is already relaxed in Development through
`AuthServer:RequireHttpsMetadata: false` in `appsettings.Development.json`:

```bash
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5000 \
  dotnet run --project src/Municipality.HttpApi.Host --no-launch-profile
```

The two SPAs then need their API origin pointed at the same place. `.env` ships the HTTPS default;
`.env.local` overrides it without being committed:

```bash
echo 'VITE_API_ORIGIN=http://localhost:5000' > src/Citizen/Web/.env.local
echo 'VITE_API_ORIGIN=http://localhost:5000' > src/Admin/Web/.env.local
```

Those two files exist on this workstation and are what the Phase 1 verification ran against.

## 5. Build, test, migrate, run

```bash
cd Municipality

dotnet restore Municipality.slnx
dotnet build Municipality.slnx --no-restore          # expect 0 errors
dotnet test  Municipality.slnx --no-build            # 26 domain + 66 EF Core = 92 tests

# LocalDB does not always start on its own. It must be running before the migrator is used.
sqllocaldb info CityIMS        # State: Stopped ->
sqllocaldb start CityIMS

# schema + seed data (roles, permission matrix, OpenIddict clients, admin user)
# Run it from its OWN folder: the console host reads appsettings.json from the current
# directory. From the solution root there is no such file, the connection string is empty and
# EF Core fails with "The ConnectionString property has not been initialized".
# DOTNET_ENVIRONMENT=Development is what enables the Development-only seed (see "First login").
cd src/Common/Municipality.DbMigrator
DOTNET_ENVIRONMENT=Development dotnet run --no-build
cd ../../..

# API host  -> http://localhost:5000 (or https://localhost:44387 with the default profile)
dotnet run --project src/Municipality.HttpApi.Host

# Citizen SPA -> http://localhost:5173
cd src/Citizen/Web && npm install && npm run dev

# Admin SPA   -> http://localhost:5174
cd src/Admin/Web && npm install && npm run dev
```

`npm run build` in either web folder type-checks (`vue-tsc --noEmit`) and produces `dist/`.
`typescript` is pinned to 5.9 because `vue-tsc` cannot drive the TypeScript 7 preview compiler.

Two build/run habits that cost real debugging time:

- **`dotnet test` does not build the host project**, and `dotnet run --no-build` runs whatever binary
  is already in `bin/`. After any Domain or Application edit, rebuild the host explicitly
  (`dotnet build src/Municipality.HttpApi.Host/Municipality.HttpApi.Host.csproj`) before restarting it,
  otherwise a probe keeps reporting the old behaviour and looks like a failed fix.
- **Stop the running host before `dotnet build`.** While `Municipality.HttpApi.Host` is running its
  own `bin/` files are locked, and the build fails with `MSB3027 … file is being used by another
  process` rather than a compile error.

| URL | What it is |
| --- | --- |
| `http://localhost:5173` | Citizen web application |
| `http://localhost:5174` | Administration web application |
| `http://localhost:5000/swagger` | API with all citizen and admin routes |
| `http://localhost:5000/Account/Login` | Shared identity page |
| `http://localhost:5000/.well-known/openid-configuration` | OIDC discovery |
| `http://localhost:5000/health-status` | Health check |

### First login

The template seeds the built-in host administrator (`admin`) with the ABP default development
password, documented by ABP itself and printed on the login page by the theme's development helper.
It exists to get you in; change it before any shared environment and never use it as a business
account. It is **not** one of the seven application roles — signing in with it shows the maximum
permission set, so it is useful for smoke tests and misleading for authorization tests.

Because the data scope in `Municipality.Admin.Application` fails closed, an account with no
organization binding and no team binding sees **nothing** — that would have included `admin`, and
every local smoke test with it. So `MunicipalityRoleDataSeedContributor` adds the built-in `admin`
to the `SuperAdmin` role, which is the one role the scope treats as global. Conditions worth
knowing:

- Development only. It reads `IAbpHostEnvironment`, and a console host does not inherit one
  automatically, so `MunicipalityDbMigratorModule` maps `DOTNET_ENVIRONMENT` onto it. Run the
  migrator with `DOTNET_ENVIRONMENT=Development` or the grant silently does not happen.
- Idempotent: re-running the migrator leaves exactly one membership row.
- It changes **no** permission grant. The matrix is untouched; only a role membership is added, and
  only for that account.
- Production administrators must be granted `SuperAdmin` deliberately. Nothing outside Development
  does it for you.

Check it landed:

```bash
sqlcmd -S "(localdb)\CityIMS" -d Municipality -C -Q \
  "SELECT u.UserName, r.Name FROM AbpUserRoles ur JOIN AbpUsers u ON u.Id=ur.UserId JOIN AbpRoles r ON r.Id=ur.RoleId"
```

Expected after a Development migrator run: `admin -> admin` and `admin -> SuperAdmin`.

To exercise the matrix, create a user and give it an application role (Supervisor, Municipality, …)
from the Identity user screens or the `/api/identity/users` API, then sign in to the admin SPA with
that account. Two flags matter for an API-created account before it can sign in: `isActive` is
**false** unless the create request sets it (or a later `PUT` does), and e-mail confirmation blocks
the password grant when no mail sender is configured locally.

## 6. Verifying the schema

```bash
sqlcmd -S "(localdb)\CityIMS" -d Municipality -C -Q \
  "SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId"
sqlcmd -S "(localdb)\CityIMS" -d Municipality -C -Q \
  "SELECT t.name, i.name, i.is_unique, i.filter_definition FROM sys.indexes i JOIN sys.tables t ON t.object_id=i.object_id
   WHERE i.filter_definition IS NOT NULL AND t.name LIKE 'App%' ORDER BY t.name, i.name"
sqlcmd -S "(localdb)\CityIMS" -d Municipality -C -Q \
  "SELECT name FROM sys.tables WHERE name LIKE 'App%' ORDER BY name"
```

Expected: three migration rows — `20261017134952_Initial`,
`20261023185107_Phase2_OrganizationsAndTeams`, `20261119160920_Phase3_Backend` — 16 `App*` tables, and
the **12** filtered indexes (`implementation-context.md` §5 has them with their filters): the five
current-slot indexes on `[EndedAt] IS NULL`, the four name/tracking-number indexes on
`[IsDeleted] = 0`, `UX_AppResolutionAttempts_IssueId_Open` on `[Status] = 1` and
`UX_AppSupportRequests_IssueId_FromId_Open` on `([IsDeleted] = 0 AND [IsOpen] = 1)`. The schema is
applied **only** through `Municipality.DbMigrator`; never run `dotnet ef database update` against the
host.

`AppOrganizations`, `AppTeams`, `AppCategories` and `AppIssues` start empty on a fresh database on
purpose — no organization, team, category or issue data is seeded, because inventing some would look
like real administration data. Rows in them on this workstation are probe fixtures (`ims-*` names),
not seed output; §8 covers removing them.

**Any DML against these tables needs `SET QUOTED_IDENTIFIER ON`.** SQL Server refuses an
`INSERT`/`UPDATE`/`DELETE` on a table with a filtered index otherwise, with
`Msg 1934 … SET options have incorrect settings: 'QUOTED_IDENTIFIER'`, and `sqlcmd` does not set it by
default. `SET ANSI_NULLS ON` alongside it, as the cleanup script does.

## 7. Verifying Phase 1

```bash
sqlcmd -S "(localdb)\CityIMS" -d Municipality -Q "SELECT Name FROM AbpRoles ORDER BY Name"
sqlcmd -S "(localdb)\CityIMS" -d Municipality -Q \
  "SELECT ProviderKey, COUNT(*) AS Grants FROM AbpPermissionGrants WHERE ProviderName='R' GROUP BY ProviderKey ORDER BY Grants DESC"
sqlcmd -S "(localdb)\CityIMS" -d Municipality -Q \
  "SELECT ClientId, RedirectUris FROM OpenIddictApplications"
```

Expected: seven application roles plus the template `admin`; grant counts of 56 (`admin`, which ABP's
own contributor fills with every defined permission), 31 (SuperAdmin), 18 (Municipality),
11 (Governorate), 8 (Ministry), 5 (Citizen), 5 (Supervisor), 4 (Employee); two `Municipality_*_Web`
public clients. 123 of the rows carry a `MunicipalityAdmin.*` or `MunicipalityCitizen.*` name —
41 distinct permission definitions, 10 parents and 31 leaves. The matrix itself is in
`architecture.md` §4 and is asserted by `RoleAndPermissionSeedTests`.

To see only the application permissions rather than the built-in ones, add
`AND Name LIKE 'Municipality%'` to that query.

## 8. Verifying Phases 3–10 over HTTP

With the host running on `https://localhost:44387`:

```bash
# route surface
curl -sk https://localhost:44387/swagger/v1/swagger.json | node -e "
const s=JSON.parse(require('fs').readFileSync(0,'utf8'));const v=['get','put','post','patch','delete'];
let a=0,c=0;for(const p of Object.keys(s.paths)){const m=Object.keys(s.paths[p]).filter(x=>v.includes(x)).length;
if(p.startsWith('/api/admin/'))a+=m;if(p.startsWith('/api/citizen/'))c+=m}
console.log('admin',a,'citizen',c,'total',Object.keys(s.paths).length+' paths')"

# anonymous API must answer 401, not a 302 to the login page
curl -sk -o /dev/null -w "%{http_code}\n" https://localhost:44387/api/admin/issues
curl -sk -o /dev/null -w "%{http_code}\n" https://localhost:44387/            # still 200
```

Expected: **61 project-owned method routes — 52 under `/api/admin/`, 9 under `/api/citizen/`** (the
117-route total includes ABP's built-ins), `401` for the anonymous API call and `200` for `/` and
`/health-status`.

### The two upload endpoints are multipart-only

`POST /api/citizen/citizen-issues` and `POST /api/admin/issues/submit-resolution` accept
`multipart/form-data` and nothing else; the JSON twins of those application-service methods are marked
`[RemoteService(IsEnabled = false)]` so Swagger does not fail with a conflicting method/path. A JSON
body to either route is refused with **415**, so the forms must use these field names:

| Endpoint | Form fields |
| --- | --- |
| `POST /api/citizen/citizen-issues` | `categoryId`, `subCategoryId`, `latitude`, `longitude`, `address`, `images` (repeatable; omit it for a report without photos) |
| `POST /api/admin/issues/submit-resolution` | `issueId`, `description`, `files` (repeatable) |

Downloads take query parameters, not route ids, because ABP would otherwise try to bind them as the
resource id:

- `GET /api/admin/issues/image?issueId=&imageId=`
- `GET /api/citizen/citizen-issues/image?issueId=&imageId=` (own issue only)
- `GET /api/admin/issues/resolution-attachment?issueId=&attemptId=&attachmentId=`

### Probe suites and their fixtures

The HTTP probes exercised in this phase are Node scripts under `%TEMP%` (`ims-lib.mjs` plus
`ims-s1`…`ims-s9`); they are dev tooling, so they are intentionally **not** in the repository. They
authenticate with the password grant as `Municipality_App`, and they only ever create rows named
`ims-*`. `ims-s7.mjs` is the suite derived from the code rather than from assumptions and answers
24/24; `ims-s6-audit.mjs` is the status-code sweep behind `implementation-context.md` §5.

Everything they wrote is still in the dev database (9 organizations, 3 teams, 14 issues, 2 categories
and their child rows). `%TEMP%\ims-cleanup.sql` removes exactly those fixtures and nothing else:

- guards first — the three named user ids, `UserOrganizationAssignment` count, the `admin` role
  memberships — each printing its own line, and any failure `ROLLBACK`s and returns without deleting;
- a before-count snapshot of the 25 affected tables, then deletes children → parents, including the
  `AbpBlobs` rows whose names start `issues/{id}/` for the deleted issues;
- a dangling-reference check that rolls the whole transaction back if anything still points at a
  deleted row, then `COMMIT` and the after-counts;
- `AbpAuditLogs` / `AbpAuditLogActions` are **never** touched, and neither is `AbpRoles` or the
  permission grants;
- the real `AbpUsers` rows for `admin` survive, verified at the end by re-listing roles, users,
  organizations and teams.

To check it without deleting anything, run the dry-run copy — the same script with its `COMMIT TRAN`
replaced by `RAISERROR(N'dry run: rolling back on purpose',16,1)`, so the transaction always rolls
back:

```bash
sqlcmd -S "(localdb)\CityIMS" -d Municipality -C -i "%TEMP%\ims-cleanup-dryrun.sql"
```

Stop the host first when running the real script: a live probe session can insert new `ims-*` rows
while the transaction is open, which makes the dangling check meaningless.

## 9. Known noise
- `Savepoints are disabled because Multiple Active Result Sets (MARS) is enabled` during migration:
  caused by `MultipleActiveResultSets=true` in the template connection string. Harmless here; drop
  the flag if you want it silent.
- One build warning `CS0162 Unreachable code` in `MunicipalityHttpApiHostModule` comes from the
  `MultiTenancyConsts.IsEnabled` block in generated code and is kept so that re-enabling tenancy
  still compiles.
- `XSRF-TOKEN has set 'SameSite=None' and must also set 'Secure'` appears when the host runs over
  plain HTTP; it disappears under HTTPS.
