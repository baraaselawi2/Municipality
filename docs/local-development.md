# Local development

Everything below was executed and verified on 2026-10-17 on Windows 11 (`.NET 10.0.400` SDK, Node
`v24.13.1`, ABP CLI `3.1.5`).

## 1. Prerequisites

| Tool | Version used | Check |
| --- | --- | --- |
| .NET SDK | 10.0.400 (`net10.0` target) | `dotnet --version` |
| ABP CLI | 3.1.5 | `abp --version` |
| dotnet-ef | 10.0.8 | `dotnet ef --version` |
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
dotnet test  Municipality.slnx --no-build            # 16 tests

# schema + seed data (roles, permission matrix, OpenIddict clients, admin user)
dotnet run --project src/Common/Municipality.DbMigrator --no-build

# API host  -> http://localhost:5000 (or https://localhost:44387 with the default profile)
dotnet run --project src/Municipality.HttpApi.Host

# Citizen SPA -> http://localhost:5173
cd src/Citizen/Web && npm install && npm run dev

# Admin SPA   -> http://localhost:5174
cd src/Admin/Web && npm install && npm run dev
```

`npm run build` in either web folder type-checks (`vue-tsc --noEmit`) and produces `dist/`.
`typescript` is pinned to 5.9 because `vue-tsc` cannot drive the TypeScript 7 preview compiler.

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

To exercise the matrix, create a user and give it an application role (Supervisor, Municipality, …)
from the Identity user screens or the `/api/identity/users` API, then sign in to the admin SPA with
that account.

## 6. Verifying Phase 1

```bash
sqlcmd -S "(localdb)\CityIMS" -d Municipality -Q "SELECT Name FROM AbpRoles ORDER BY Name"
sqlcmd -S "(localdb)\CityIMS" -d Municipality -Q \
  "SELECT ProviderKey, COUNT(*) AS Grants FROM AbpPermissionGrants WHERE ProviderName='R' GROUP BY ProviderKey ORDER BY Grants DESC"
sqlcmd -S "(localdb)\CityIMS" -d Municipality -Q \
  "SELECT ClientId, RedirectUris FROM OpenIddictApplications"
```

Expected: seven application roles plus the template `admin`; grant counts of 29 (SuperAdmin), 18
(Municipality), 11 (Governorate), 7 (Ministry), 5 (Supervisor), 4 (Citizen), 3 (Employee); two
`Municipality_*_Web` public clients.

## 7. Known noise

- `Savepoints are disabled because Multiple Active Result Sets (MARS) is enabled` during migration:
  caused by `MultipleActiveResultSets=true` in the template connection string. Harmless here; drop
  the flag if you want it silent.
- One build warning `CS0162 Unreachable code` in `MunicipalityHttpApiHostModule` comes from the
  `MultiTenancyConsts.IsEnabled` block in generated code and is kept so that re-enabling tenancy
  still compiles.
- `XSRF-TOKEN has set 'SameSite=None' and must also set 'Secure'` appears when the host runs over
  plain HTTP; it disappears under HTTPS.
