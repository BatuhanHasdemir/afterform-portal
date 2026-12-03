# AFTER/FORM — PHASE 2 FOUNDATION IMPLEMENTATION REPORT

## A. Executive Summary

Phase 2 delivers the ASP.NET Core 10 host, EF Core 10 persistence, an Identity-compatible MySQL schema, a one-shot migration service, private storage, and a Compose stack that serves the existing frontend and Hash Lab. On 1 December 2026, the locked Release build and publish succeeded, the initial migration and rerun succeeded against real MySQL, and the .NET, Node, Chrome, and TypeScript checks passed. On 3 December 2026, recovery confirmed the retained final clean build, restarted the existing verification stack, and reproduced database and private media persistence.

The approved Phase 1 architecture and the coordinator's recorded authorization governed the work. The interim report supplied project context. Phase 2 is ready to enter independent review. Phase 3 implementation remains pending formal approval. [Phase 1 decision](../phase-01/PHASE_DECISION.md) · [Independent Phase 1 review](../phase-01/REVIEWER_REPORT.md) · [Phase workflow](../README.md)

## B. Interruption Recovery and Existing Work Inventory

The first session completed foundation implementation and the full acceptance runs on 1 December, then stopped while finalizing verification and its report. Recovery on 3 December found the solution, both test projects, the initial migration and snapshot, the Compose assets, and four completed support documents. The main Phase 2 Developer report was missing.

| Workstream | At recovery | Evidence and action |
|---|---|---|
| .NET solution | COMPLETE | Three projects, package locks, clean locked restore and Release build. The retained final cold-build artifact matched the deployed assembly during recovery. |
| ASP.NET Core hosting | COMPLETE | Startup, dependency injection, validation, and route handling were in place. Health and representative routes were exercised again. |
| EF Core | COMPLETE | Oracle provider, explicit entity mapping, model snapshot, and successful model drift check. |
| Identity schema | COMPLETE | Real MySQL verified the widths, collation, lookups, and full unique indexes. |
| MySQL | COMPLETE | The earlier disposable stack passed the MySQL tests. Its existing data volume and persistence marker were verified again. |
| Migrations | COMPLETE | Initial application and an idempotent rerun passed. Recovery startup ran the same migration service successfully. |
| Docker | COMPLETE | Pinned images and verified topology were in place. The stack was stopped when the engine returned, then the owned containers resumed and became healthy. |
| Secrets | COMPLETE | Secret files, separate database identities, and configuration failure tests. Recovery reused the existing mount directory. |
| Storage | COMPLETE | Separate media and key-ring volumes. The existing media fixture survived startup and remained inaccessible through HTTP. |
| Frontend | COMPLETE | Host integration tests and a Chrome smoke against ASP.NET Core. Representative routes were reprobed during recovery. |
| Tests | COMPLETE | Full test results available from 1 December. Recovery reran the MySQL persistence assertion in verification-only mode. |
| Documentation | PARTIAL | Four support artifacts were complete. The Developer report was MISSING and was added during recovery. |

The original working tree had 12 unstaged tracked modifications and 18 untracked files, including Phase 1 work and its independent review. At continuation entry, `git status --short --branch --untracked-files=all` showed `main...origin/main`, 14 unstaged tracked modifications, and 59 untracked files. On completion it showed the same branch, 14 unstaged tracked modifications, and 60 untracked files. HEAD at all three checkpoints was `763da4424e3419d118454d1d319cb22d536baa81` and the index had no staged changes. The continuation added only this report to the working tree.

A SHA-256 comparison with the original 226-file working-tree manifest found two intended differences, `.gitattributes` and `.gitignore`. All 267 files captured in the final verification snapshot matched the working tree at recovery. Existing frontend, Express, Phase 0, and approved Phase 1 files were preserved. The original Phase 2 instructions supplied the coordinator's exact Phase 1 decision text and authorized adding the previously absent record. No Git reset, clean, commit, push, fetch, or branch switch was used.

## C. .NET Solution and Project Structure

- `Afterform.slnx` contains `src/Afterform.Web`, `tests/Afterform.UnitTests`, and `tests/Afterform.IntegrationTests`. All projects target `net10.0` and use the root SDK and central build/package settings.
- `Program.cs` supplies normal web hosting, explicit `migrate` mode, and the container readiness probe. It validates configuration and the published frontend at startup, configures the persistence and Data Protection services, and exposes process liveness and schema-aware readiness.
- `Data/` contains the DbContext, persistent entities, Oracle connection setup, design-time factory, and Unicode text behavior. `Http/` handles HTTP fallbacks and errors. `Storage/` validates and initializes private paths. The web project packages the existing `web/` tree as `wwwroot`.

[Approved target architecture](../phase-01/TARGET_ARCHITECTURE.md)

## D. Dependency Verification

| Component | Verified version |
|---|---|
| .NET SDK | 10.0.404, with roll-forward disabled |
| ASP.NET Core and .NET runtime | 10.0.15 for both shared frameworks |
| EF Core, EF Core Relational and Design, Identity EF, `dotnet-ef` | 10.0.15 |
| Oracle `MySql.EntityFrameworkCore` and `MySql.Data` | 10.0.12 and 26.10.0 |
| Official MySQL image and server | Image tag 8.4.13.1, server `SELECT VERSION()` result 8.4.13 |
| Docker Compose and Engine | Compose 5.5.1 and Linux Engine 29.8.0 |
| Linux ICU | 74.2-1ubuntu3.1 on Ubuntu Noble |

The isolated source copy used `git ls-files -z --cached --others --exclude-standard` to enumerate tracked and intended untracked files and copied actual working-tree contents. Per-file SHA-256 checks verified the copy. This preserved the uncommitted project files without relying on installed packages or a HEAD-only export. Docker's Linux amd64 build ran `dotnet restore Afterform.slnx --locked-mode` against all three projects, `dotnet build Afterform.slnx -c Release --no-restore` with zero warnings and zero errors, and `dotnet publish src/Afterform.Web -c Release --no-build --no-restore -o /out` successfully. The local tool restore resolved `dotnet-ef` 10.0.15, and the runtime reported both 10.0.15 shared frameworks.

The final no-cache runtime image was present on recovery as `afterform-p2-verified-63ac10a7-clean:phase2`, SHA-256 `6a00dbe8994b35e3527b2c8bb7bd80896cae056843caa4cce23bf5884eb1c658`. The running app and the clean image returned the same SHA-256 for `/app/Afterform.Web.dll`, `7fec4745e1c859fcbe5accec9ed728cdbecb2ec5b0a8284c3229a8173f1c3085`. The installed Windows SDK was 10.0.401. An isolated download of the exact Windows SDK timed out and the host SDK was left in place. The exact Linux SDK provided the executed verification environment. [Dependency pins, image digests and compatibility details](DEPENDENCY_VERIFICATION.md)

## E. EF Core and MySQL Integration

`PortalDbContext` maps Identity users and roles, demos and ownership, review status and revision, SHA-256 integrity metadata, credential version, and the recovery and session records. The migration creates seven Identity tables, three domain tables, and the EF migration history, with two role definitions seeded. The migration also defines full email and username indexes, demo owner/status/time indexes, unique storage keys, and session and recovery expiry indexes.

Real MySQL verified ownership restrictions, cascading dependent rows, duplicate storage-key rejection, checks for demo status and size, exact `BINARY(32)` digest round-tripping, UTC timestamps, and rejection of a stale review revision. UUIDs map through the provider's Guid support to `CHAR(36) CHARACTER SET ascii COLLATE ascii_bin`. Oracle-specific charset APIs and explicit column declarations in the migration preserve the approved schema where the provider scaffold omitted column collation. Recovery and session rows provide the persistence shape for later transactional workflows.

Turkish text behavior uses stored search-folded values and ICU Turkish sort keys with numeric ordering. MySQL matched Turkish text and literal percent/underscore characters, then sorted equivalent `Tráck 2` and `Track 2` by UUID before `Track 10`. A 120-unit ligature fixture retained its full 2,882-byte key in `VARBINARY(8192)`. The index uses a 768-byte key prefix followed by the full ASCII UUID. The ordering query compares the full stored key. [Schema and SQL evidence](MIGRATION_VERIFICATION.md) · [Approved data model](../phase-01/DATA_MODEL.md)

## F. Identity Schema and Column Sizing

The Phase 1 Reviewer found a valid email can grow beyond Identity's default username width during normalization. The implemented mapping makes `Email`, `NormalizedEmail`, `UserName`, and `NormalizedUserName` all `VARCHAR(512) NOT NULL` with `utf8mb4_0900_bin`. MySQL metadata showed `NO PAD` and full-column unique indexes for `NormalizedUserName` and `NormalizedEmail`.

The real MySQL test normalized a 254 UTF-16-unit input into 500 units, created the user through Identity `UserManager`, and recovered the same record through both email and username lookup. The dotted-I combining mark remained significant in lookup. Inserting a duplicate normalized email with a different username failed with MySQL error 1062. Unit tests checked JavaScript-compatible trimming and Unicode lowercasing, including supplementary code points and contextual Greek case mapping. [Schema evidence](MIGRATION_VERIFICATION.md) · [Phase 1 review finding](../phase-01/REVIEWER_REPORT.md)

## G. Database Migration and Restart Evidence

Initial migration `20261201191241_InitialFoundation` applied on 1 December to a fresh disposable MySQL volume. The EF design-time command `dotnet ef migrations has-pending-model-changes --project src/Afterform.Web --configuration Release` exited 0 with no pending model changes.

| Check | Command and observed result |
|---|---|
| Fresh startup | `docker compose -p afterform-p2-verified-63ac10a7 up -d --no-build --wait --wait-timeout 100 app`. Authenticated DB health passed, the migrator exited 0, and the app became ready with the expected 11 tables. |
| Repeat migration | `docker compose -p afterform-p2-verified-63ac10a7 run --rm --no-deps migrate`. Exited 0 with “No migrations were applied. The database is already up to date,” and listed the same single migration ID. |
| App restart | `docker compose -p afterform-p2-verified-63ac10a7 restart app`. The filtered MySQL check read the earlier marker and the private media marker persisted. |
| Database interruption | The verified project's DB container was stopped. Application liveness stayed 200 and readiness returned 503 with `{"status":"Unhealthy"}`. Starting that same container restored readiness to 200. The original database row and private media file persisted. |
| 3 December recovery | `docker compose -p afterform-p2-verified-63ac10a7 start --wait --wait-timeout 60 db app` reused the labeled containers and all three named volumes. The migrator ran again, reported the same history and exited 0. The DB and app became healthy. A read-only persistence assertion found the earlier row and timestamp. The media marker was present on the volume and its HTTP path returned 404. |

The app's runtime principal was denied DDL with MySQL error 1142. In the final database, the observed count of remote root accounts was zero. The full suite wrote only synthetic fixtures in the disposable verification database. [Migration and persistence evidence](MIGRATION_VERIFICATION.md)

## H. Docker Compose Verification

`docker compose -p afterform-p2-verified-63ac10a7 config --quiet` exited 0 in both sessions. The verified project has a digest-pinned MySQL image, a one-shot migration service, and a digest-pinned non-root .NET runtime base. The app runs as UID 1654. The DB and migrator sit on the internal `database` network. The app also joins the `frontend` network and publishes `127.0.0.1:5189`. MySQL has no published host ports.

The checked volume labels assigned `db-data`, `keys`, and `media` to the verification project. Before resuming services, recovery checked Compose labels, volume labels, the existing private secret directory, and that port 5189 was free. The final project was retained healthy on loopback. The provisional project's stopped containers and volumes were preserved. Docker Desktop was started to restore access to the Linux engine. Subsequent Compose actions targeted only the verified disposable project. [Foundation runbook](FOUNDATION_RUNBOOK.md) · [Image digests](DEPENDENCY_VERIFICATION.md)

## I. Configuration and Security Boundaries

Compose provides distinct file-mounted credentials to MySQL bootstrap, migration, and web runtime. MySQL root is local to the database container. The dedicated migration user owns the scoped schema changes. The app receives only its DML credential and mounts private media and Data Protection volumes outside `wwwroot`. Media staging and final directories share the same private filesystem.

The startup test `docker run --rm afterform-p2-verified-63ac10a7-foundation:phase2` exited 1 with `Database:Host is required.` when required configuration was absent. Startup and health response handling omit credentials and connection details. EF SQL logging is disabled. Local database traffic requires TLS within the private Docker network. Outside Local the host requires HTTPS for ordinary requests and defaults to MySQL `VerifyFull`. Forwarded headers are not trusted. The runbook records the future file-based HMAC key injection point and the external deployment work for trusted TLS and Data Protection key-ring encryption. [Configuration and operational instructions](FOUNDATION_RUNBOOK.md)

## J. Same-Origin Frontend Hosting

ASP.NET Core serves the existing landing page, static assets, Hash Lab, and addressable admin and artist pages. Automated requests verified JavaScript modules, CSS, fonts, icons, and HTML types. Unknown pages return HTML 404 and unknown or unimplemented `/api` paths return JSON 404. Private files and `/dev` recovery routes remained inaccessible. The existing frontend keeps its relative `/api` URLs.

The separate Chrome smoke ran against the live .NET service on `127.0.0.1:5189`. It loaded the landing page and admin and upload pages, ran six digest algorithms in the Hash Lab and matched their results to Node crypto, confirmed `/api/me` returned 404, and saw zero page errors. Sign-in, submissions, recovery, and admin workflows remain available through the existing Express development server in Phase 2. Hosting the page shells establishes the static surface for the later ASP.NET Core endpoint work.

On 3 December, HTTP checks returned 200 for `/`, `/lab/sha256.html`, `/health/live`, and `/health/ready`. They returned 404 for `/api/me` with JSON, and for `/files/private-fixture.bin` and `/dev/outbox` with HTML. [Foundation runbook](FOUNDATION_RUNBOOK.md)

## K. New .NET and MySQL Test Results

All .NET runs used Linux amd64 containers with the pinned SDK and runtime. Integration ran against the live ASP.NET Core service and disposable MySQL 8.4.13 with Oracle EF provider 10.0.12. Counts below are observed runner output. The filtered runs are rechecks of one existing test.

| Date and suite | Exact command | Passed / failed / skipped | Result |
|---|---|---|---|
| 1 December, .NET unit | `docker run --rm afterform-p2-verified-63ac10a7-verify:phase2 test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 12 / 0 / 0 | Test runner reported 92 ms. Configuration validation, storage paths, and normalization passed. |
| 1 December, .NET integration | `docker compose -p afterform-p2-verified-63ac10a7 --profile verification run --rm --no-deps verify` | 27 / 0 / 0 | Test runner reported about 3 s. HTTP hosting, readiness, static and private boundaries, and the real MySQL checks passed. |
| 1 December, persistence after each restart | `docker compose -p afterform-p2-verified-63ac10a7 --profile verification run --rm --no-deps -e AFTERFORM_PERSISTENCE_STAGE=verify verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter FullyQualifiedName~PersistenceMarker` | 1 / 0 / 0 per run | Passed after the app restart and again after the DB container restart, in about 1 s and 2 s respectively. |
| 3 December, recovery persistence | `docker compose -p afterform-p2-verified-63ac10a7 --profile verification run --rm --no-deps -e AFTERFORM_PERSISTENCE_STAGE=verify verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter FullyQualifiedName~PersistenceMarker` | 1 / 0 / 0 | Exit 0, 1 s. The same database marker was read again without inserting it. |

## L. Existing Express and Chrome Regression Results

The complete regression suite ran on 1 December from the verified working-tree copy on Windows 11 x64, PowerShell 7.6.9, Node 24.21.0, npm 11.19.0 and Chrome 158.0.8127.89. Dependency setup ran `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache <isolated-cache>` and installed 78 packages. Playwright used one worker, initially free port 3200, and an isolated scratch `TEMP` and `TMP` separate from `test-results`.

| Suite | Exact command | Passed / failed / skipped | Observed result |
|---|---|---|---|
| Express and frontend Node tests | `npm.cmd test` | 214 / 0 / 0 | 46 suites, 44 contract wire cases included, 24.837 s. |
| Frontend TypeScript | `npm.cmd run check` | No test counter | `tsc -p tsconfig.json` exited 0 with no diagnostics. |
| Express browser scenarios | `npm.cmd run e2e` | 13 / 0 / 0 | Chrome, 38.1 s. This suite used Express. |
| Live .NET Chrome smoke | `node --input-type=module -` with an inline `@playwright/test` script targeting port 5189 | One smoke invocation, exit 0 | The assertions described in section J passed, including all six digest comparisons. |

## M. Files Added or Modified

| Area | Files |
|---|---|
| Root configuration | Modified `.gitattributes` to declare LF for the MySQL init script and `.gitignore` for .NET build output and the local secret directory. Added `.config/dotnet-tools.json`, `.dockerignore`, `Afterform.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `Dockerfile`, `compose.yaml`, and `global.json`. |
| Local infrastructure | Added `infra/New-FoundationSecrets.ps1` and `infra/mysql/00-afterform-users.sh`. |
| Web host | Added `src/Afterform.Web/Afterform.Web.csproj`, `src/Afterform.Web/Program.cs`, `src/Afterform.Web/FoundationConfigurationException.cs`, `src/Afterform.Web/appsettings.json`, `src/Afterform.Web/packages.lock.json`, `src/Afterform.Web/Http/FoundationHttp.cs`, and `src/Afterform.Web/Storage/PrivateStorage.cs`. |
| Persistence | Added `src/Afterform.Web/Data/DatabaseConnection.cs`, `src/Afterform.Web/Data/DatabaseReadinessCheck.cs`, `src/Afterform.Web/Data/DesignDbContextFactory.cs`, `src/Afterform.Web/Data/PortalDbContext.cs`, `src/Afterform.Web/Data/PortalEntities.cs`, `src/Afterform.Web/Data/PortalPersistence.cs`, and `src/Afterform.Web/Data/PortalText.cs`. |
| Migration | Added `src/Afterform.Web/Data/Migrations/20261201191241_InitialFoundation.cs`, `src/Afterform.Web/Data/Migrations/20261201191241_InitialFoundation.Designer.cs`, and `src/Afterform.Web/Data/Migrations/PortalDbContextModelSnapshot.cs`. |
| Unit tests | Added `tests/Afterform.UnitTests/Afterform.UnitTests.csproj`, `tests/Afterform.UnitTests/ConfigurationTests.cs`, `tests/Afterform.UnitTests/PortalTextTests.cs`, and `tests/Afterform.UnitTests/packages.lock.json`. |
| Integration tests | Added `tests/Afterform.IntegrationTests/Afterform.IntegrationTests.csproj`, `tests/Afterform.IntegrationTests/FoundationFixture.cs`, `tests/Afterform.IntegrationTests/HostTests.cs`, `tests/Afterform.IntegrationTests/MySqlTests.cs`, and `tests/Afterform.IntegrationTests/packages.lock.json`. |
| Phase records | Added `docs/phases/phase-01/PHASE_DECISION.md` as supplied by the coordinator. The first session added `docs/phases/phase-02/FOUNDATION_RUNBOOK.md`, `docs/phases/phase-02/DEPENDENCY_VERIFICATION.md`, `docs/phases/phase-02/MIGRATION_VERIFICATION.md`, and `docs/phases/phase-02/PHASE_3_READINESS.md`. Recovery added `docs/phases/phase-02/DEVELOPER_REPORT.md`. |

## N. Outstanding Issues and Deferred Work

- Native Windows .NET and ICU, and Linux ARM64, remain unverified. The executed container target was Linux amd64. Changing ICU requires checking and regenerating persisted title sort keys through a reviewed migration.
- The Local profile demonstrated loopback HTTP, required MySQL TLS and key-volume persistence. Production certificate trust, HTTPS deployment, and Data Protection key-ring encryption and token use remain unverified.
- Registration, login, live sessions, recovery transactions, production CSRF, upload and streaming, admin business routes, Security Inspector, and presentation mode remain assigned to later phases. The Phase 1 UTF-8 and conditional media findings stay with their endpoint implementation phases.

## O. Phase 3 Readiness

The independently reviewable foundation includes the actual database schema, isolated Compose environment, migration history, and same-origin host needed for the Phase 3 authentication work. All mandatory Phase 2 acceptance gates have executed successfully, including real MySQL and Docker. This Developer verdict permits independent review. Starting Phase 3 requires the separate review and coordinator decision. [Phase 3 readiness handoff](PHASE_3_READINESS.md)

**READY FOR INDEPENDENT PHASE 2 REVIEW**
