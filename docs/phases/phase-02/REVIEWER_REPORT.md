# AFTER/FORM — PHASE 2 INDEPENDENT REVIEW REPORT

## A. Executive Verdict

The Phase 2 foundation is ready for independent approval to begin Phase 3. On a fresh copy of the **actual working tree**, I independently rebuilt and published with Linux amd64 SDK 10.0.404, started an isolated Compose project against a new MySQL 8.4.13 data volume, and reproduced the migration, schema, HTTP, and restart checks. **12 .NET unit tests, 27 .NET/MySQL integration tests, 214 Node tests, 13 Express Chrome scenarios, and one separate ASP.NET Core Chrome smoke passed.** The TypeScript check also passed. No P0 finding remains.

The first migration and model make the long Identity-name boundary viable. The review’s main follow-ups are to preserve raw-SQL index details during future schema changes and clarify that readiness checks migration history, while the integration tests establish the current physical schema. The coordinator owns the separate phase decision.

Reviewed **3 December 2026** as a single independent reviewer. The approved Phase 1 decisions, three Phase 0 artifacts, relevant Phase 1 records, all five Phase 2 developer/support documents, canonical architecture and OpenAPI were accessible. The canonical PDF matched the previously inspected academic reference byte for byte. [Phase 1 decision](../phase-01/PHASE_DECISION.md) · [University interim report](../../reference/PROJECT_INTERIM_REPORT.pdf) · [Architecture](../../ARCHITECTURE.md) · [OpenAPI](../../openapi.yaml)

## B. Repository and Scope Verification

- **Git baseline.** Local `main` at `763da4424e3419d118454d1d319cb22d536baa81`, tracking local `origin/main`. Before review, 14 unstaged tracked modifications and 60 untracked files, no staged changes and no removals. The byte-checked isolated copy contained **268 files**. The snapshot copied working-tree bytes because HEAD alone lacks the Phase 1 and Phase 2 work.
- **Preservation and interruption.** All **267** entries in the retained Phase 2 verification manifest matched current files. The only addition relative to that snapshot was the Phase 2 Developer report. The retained 226-file pre-Phase 2 manifest differs only in `.gitattributes` and `.gitignore`. The independent Phase 1 snapshot and reviewed report corroborate preservation of the existing frontend, Express contract, Phase 0 and Phase 1 artifacts. The previous session’s start and finish index/log observations remain developer evidence. Current HEAD and staging were independently inspected.
- **Phase 2 delta.** Two tracked ignore/attributes edits, and 42 additions relative to the 226-file handoff. These include the coordinator-supplied Phase 1 decision, five Phase 2 developer/support records, the root solution/SDK/package/Docker files, infrastructure under `infra/`, the web host and EF artifacts under `src/Afterform.Web/`, and unit/integration projects under `tests/Afterform.*Tests/`. The developer inventory matches that scope. [Developer inventory](DEVELOPER_REPORT.md#m-files-added-or-modified)
- **Source and output boundary.** Existing ignored `bin`/`obj` and local dependency outputs were preserved and excluded from the review build. `.dockerignore` restricts build input to metadata, the .NET projects, and static web files, excluding build results and the designated secret folder. The Compose secret generator wrote fresh files outside the checkout. Registration, login, logout/session issuance, password reset, production CSRF, upload, admin business endpoints and the Inspector were absent from the .NET host. Identity registration in tests exercises data plumbing. Frontend pages remain addressable shells on .NET.
- **After review.** The 268 initial files retained their hashes. The prior 74 Git status entries were preserved. The sole additional entry was the untracked `docs/phases/phase-02/REVIEWER_REPORT.md`. HEAD and staging were unchanged, and `git diff --check` passed. No Phase 2 decision file was created.

## C. Developer Claims Verification Matrix

| Developer claim | Verdict | Independent evidence and limit |
|---|---|---|
| ASP.NET Core 10, three projects, exact SDK/Linux build | **VERIFIED** | Actual amd64 SDK reports 10.0.404; new Docker build succeeded on three locked projects. |
| EF Core/Identity EF 10.0.15, Oracle provider 10.0.12 | **VERIFIED** | Restored package graph on all projects, MySql.Data 26.10.0, and the integration run used it. |
| Locked restore, Release build and publish, zero compiler warnings/errors | **VERIFIED** | Fresh `--no-cache` build executed all three stages; build log reported 0/0. |
| MySQL 8.4.13, first/current migration and repeatability | **VERIFIED** | Fresh database, direct server and catalog queries, idempotent second migrate, independent EF drift check. |
| Identity widths, expanded address, normalized uniqueness and Turkish sorting | **VERIFIED** | Real MySQL catalog and data tests, plus pinned ICU checks. Other hosts and comprehensive Unicode sort parity remain unverified. |
| Runtime account denied DDL | **VERIFIED** | MySQL integration reproduced 1142; catalog grants confirmed app DML and scoped migrator DDL. |
| Compose, separate secrets and unpublished DB | **VERIFIED** | Fresh project, resolved settings reviewed with names only, healthy app/DB and exited migrator, UID 1654, app-only read-only secret mount, zero host DB bindings. |
| App/DB restart, durable DB/media and health behavior | **VERIFIED** | App and DB restart on same reviewer containers, both marker checks, readiness restored. Pre-migration and unreachable-DB one-offs independently returned 503 with live 200. The stop/start outage sequence was not reproduced verbatim. |
| Frontend/static files, JSON/HTML fallbacks and no dev/unsafe file routes | **VERIFIED** | Live .NET HTTP tests and separate Chrome smoke. A real private-volume marker also returned 404 via HTTP. |
| Hash Lab six digests and Chrome smoke on .NET | **VERIFIED** | Compared six browser results on the fresh .NET host to Node crypto, with no unexpected Chrome errors. |
| 12 .NET unit, 27 .NET integration, 214 Node, 13 Express E2E, TypeScript | **VERIFIED** | All independently reproduced. Sections D and L list commands, environments and outcomes. |
| Interruption work preserved, 267-file snapshot matched, only report added | **VERIFIED** | Validated retained 267-file and 226-file manifests against checkout. The particular historical builder and staging events are limited to retained evidence. |
| Phase 3 work was not started | **VERIFIED** | Source and route inventory show foundation only. |

## D. Independent .NET Build and Dependency Verification

The source SDK file pins 10.0.404 with `rollForward: disable`. The central project props target net10.0 and treat warnings as errors. Web is the single deployable project. Both test projects reference Web and use their own lockfiles. The phase used neither cached Windows build outputs nor installed Windows SDK 10.0.401.

Inside the isolated snapshot, `docker compose -p $review --profile verification build --no-cache app verify` exited **0**. The digest-pinned Dockerfile actually executed `dotnet restore Afterform.slnx --locked-mode`, `dotnet build Afterform.slnx -c Release --no-restore` and `dotnet publish src/Afterform.Web -c Release --no-build --no-restore -o /out`. All three projects restored in about 115 s, the build reported **0 warnings and 0 errors**, and publish produced `/out`. An independent version query of the pinned SDK and runtime images returned 10.0.404 and both Microsoft shared frameworks at 10.0.15 on Linux amd64. The runtime base reported libicu74 74.2-1ubuntu3.1. Compose 5.5.1 used Docker Linux Engine 29.8.0.

The restored graph, read with `docker run --rm --network none "${review}-verify:phase2" package list --project Afterform.slnx --include-transitive --no-restore --format json`, showed EF Core/Relational and Identity EF 10.0.15 in all resolved graphs, design package 10.0.15 in Web, Oracle EF 10.0.12 and MySql.Data 26.10.0. A temporary verify container mounted the snapshotted local tool manifest read-only. `dotnet tool restore` resolved dotnet-ef 10.0.15. `dotnet ef migrations has-pending-model-changes --project src/Afterform.Web --configuration Release --no-build` exited **0**. Package and version claims use actual runtime/build output. Native Windows and ARM64 were outside this run. [Dockerfile](../../../Dockerfile) · [SDK pin](../../../global.json) · [Central packages](../../../Directory.Packages.props) · [Dependency matrix and digests](DEPENDENCY_VERIFICATION.md)

## E. EF Core and MySQL Schema Assessment

`PortalDbContext` derives from Identity EF Core and maps the seven standard Identity tables. Real catalog queries found those seven, `DemoSubmissions`, `ActiveSessions`, `RecoveryTokens`, and `__EFMigrationsHistory`. The only migration row was `20261201191241_InitialFoundation` at EF 10.0.15. Two seeded role definitions were present. Seeder/source inspection found no imported passwords or legacy accounts.

The EF model, initial migration, designer and snapshot were inspected. The migration explicitly applies ASCII binary collation to canonical UUID columns with the provider’s Guid converter. Real catalog and integration checks covered `CHAR(36)` IDs, `BINARY(32)` digest storage, `DATETIME(6)` UTC conversion, case-sensitive status values, owner and storage constraints, and optimistic revision. Integration verified owner-delete restriction, orphan rejection, duplicate storage-key rejection, invalid status/size failure, nullable notes, and user/roles/recovery/session cascade when there are no demos. Recovery and active sessions store binary digests with user FKs, credential version and expiry boundaries. Separate expiry indexes support cleanup. Plan Phase 3 transactions against those tables and preserve common lock order. For future opaque-ID routes, validate UUID-shaped input before EF conversion so a wrong-shaped client ID maps to the agreed 404. [EF mappings](../../../src/Afterform.Web/Data/PortalDbContext.cs) · [Entities](../../../src/Afterform.Web/Data/PortalEntities.cs) · [Initial migration](../../../src/Afterform.Web/Data/Migrations/20261201191241_InitialFoundation.cs) · [Provider integration tests](../../../tests/Afterform.IntegrationTests/MySqlTests.cs)

**Migration detail to preserve.** The actual 768-byte title-key prefix comes from raw SQL in the initial migration, while the EF model describes the indexed properties. Model-drift success compares metadata and snapshots. Carry the intentional prefix and the provider’s hand-specified ASCII UUID DDL through any future index rewrite or migration squash. Validate the resulting catalog to catch differences that the EF drift check cannot see. [EF migration management](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing)

## F. Identity Column-Sizing Assessment

Live MySQL metadata confirmed **Email, NormalizedEmail, UserName and NormalizedUserName are all `VARCHAR(512) NOT NULL`**, with `utf8mb4_0900_bin` and **NO PAD**. Both unique indexes use the full value. The maximum-width integration fixture constructed a 254-unit Unicode address. It expanded to 500 UTF-16 units through the actual `ILookupNormalizer`. Identity created it successfully and returned the same ID through normalized and raw email and username lookups. Removing the combining dot did not match. A duplicate normalized email with a different username was rejected with MySQL 1062. The recreated MySQL schema and successful insert prove index fit for this pinned server configuration.

Root ICU folding and the explicit ECMAScript trim set address dotted-I expansion, supplementary scalars and contextual Greek case. Keep the bounds on the normalized representation, and convert invalid-input exceptions into the agreed coded responses in the Phase 3 auth adapter. These are store and Identity service tests. HTTP registration and concurrency are Phase 3 acceptance. [Normalization implementation](../../../src/Afterform.Web/Data/PortalText.cs) · [Identity EF wiring](../../../src/Afterform.Web/Data/PortalPersistence.cs) · [MySQL Unicode collations](https://dev.mysql.com/doc/refman/8.4/en/charset-unicode-sets.html)

## G. Turkish Search and Sorting Assessment

`PortalText` uses Unicode NFKD, removes mark categories, lowercases with pinned ICU and maps dotless ı to i for search folding. MySQL returned the intended match for Turkish text containing literal percent and underscore. Sort keys use Turkish ICU with case/accent and numeric options. Real SQL put the accent-equivalent Track 2 titles in canonical ascending UUID order before Track 10.

The independent boundary probe in the built verify image observed the **2,882-byte** key for 120 copies of U+FDFA, and the SQL catalog/live rows confirmed `VARBINARY(8192)` and the same stored width. The supplemental probe scanned Unicode scalar values individually and repeated the highest-expansion scalar candidates up to the 120 UTF-16-unit limit. Its largest repeated result was 2,882 bytes. It also generated long keys sharing the same first 768 bytes with distinct full-key ordering. The actual MySQL index is nonunique and covers a 768-byte prefix plus the full ASCII UUID. The integration query orders by the **whole stored binary value** then UUID. The evidence supports ample width for the tested corpus. It does not prove every possible mixed input or cross-version equivalence. Preserve the production query’s full-key ordering, add a long shared-prefix case to real SQL acceptance, and verify or regenerate persisted keys when changing the pinned ICU. Native Windows, ARM64 and full Node/ICU collation parity remain unverified. [Text implementation](../../../src/Afterform.Web/Data/PortalText.cs) · [Ordering tests](../../../tests/Afterform.IntegrationTests/MySqlTests.cs) · [InnoDB limits](https://dev.mysql.com/doc/refman/8.4/en/innodb-limits.html)

## H. Migration and Database Lifecycle Verification

I used only the new review project `afterform-p2-review-7b4859d09a`. Configured it on loopback 5197 after checking listeners, Docker project labels and volume ownership. The verified developer stack on 5189 continued running. The reviewer project’s fresh DB volume and secret directory were separate.

| Check | Command and independent result |
|---|---|
| Start empty DB | `docker compose -p $review up -d --no-build --wait --wait-timeout 100 db` exited 0. The authenticated TCP check became healthy. |
| First migration and app boot | `docker compose -p $review up -d --no-build --wait --wait-timeout 100 app` exited 0. Migrator exited 0 before app readiness. Actual MySQL `SELECT VERSION()` returned 8.4.13. The 11 tables and one migration row are listed in E. |
| Repeat | `docker compose -p $review run --rm --no-deps migrate` exited 0, reported up to date, and returned the same single migration. |
| Negative migration | `docker compose -p $review run --rm --no-deps -e Database__User=af_app migrate` with that service’s own disposable migration secret deliberately mismatched the principal. It exited 1 and emitted only the failure class. The actual failed dependency-gate path is source-inspected. |
| Model drift | Restored the local tool manifest in the exact SDK container. EF command exited 0 and reported no changes since the last migration. |
| Permissions | Catalog privileges gave app SELECT/INSERT/UPDATE/DELETE and the separate migrator scoped schema DDL. The app’s real DB test reproduced 1142 on CREATE TABLE. DB root had zero remote-account rows. |

Fresh initialization and routine rerun are established. The bootstrap hook creates accounts on first initialization. It is not a stand-alone rerunnable script. The current runbook could say more about partial bootstrap and nontransactional MySQL DDL. If a migration fails after some DDL commits, inspect the physical schema and migration history and use a reviewed forward repair or restore rather than treating a rerun as proof of safe recovery. [Runbook](FOUNDATION_RUNBOOK.md) · [Migration evidence](MIGRATION_VERIFICATION.md) · [Bootstrap](../../../infra/mysql/00-afterform-users.sh)

## I. Docker Compose and Infrastructure Security

`docker compose -p $review config --quiet` exited 0. I inspected resolved environment **key names**, dependencies, ports, networks and secret mounts. No credential values were printed. The DB network was internal, while the app also used a project-specific frontend network. MySQL had zero host port bindings. App published 127.0.0.1:5197 only. The health-gated, one-shot migrate service and healthy DB are declared app dependencies. The verify service is profile-gated and explicitly uses the disposable database.

App ran as **UID 1654** and mounted only its read-only application secret. The reviewer secret directory had a protected ACL, two allowed principals, and three distinct generated files. Private media and Data Protection used separate named volumes outside `wwwroot`. I observed a Data Protection key file without reading or printing its contents. Own test credential values were absent in the inspected logs, image config and history. This scoped check is evidence for the review stack, with external secret handling still a deployment concern. Local MySQL is configured for required TLS and the live catalog showed two TLS connections for the app identity. The Local mode encrypts the link on a private network; the target external profile requires VerifyFull and trusted certificates. [Compose topology](../../../compose.yaml) · [Secret generator](../../../infra/New-FoundationSecrets.ps1) · [Connection validation](../../../src/Afterform.Web/Data/DatabaseConnection.cs) · [Compose startup ordering](https://docs.docker.com/compose/how-tos/startup-order/)

A configuration-free `docker run --rm --network none "${review}-foundation:phase2"` exited **1** with a missing configuration category. An HTTPS-required one-off returned **400** `{"code":"https.required"}` over HTTP even with a caller-supplied forwarded scheme. End-to-end external TLS and Data Protection key-ring encryption are outside the Local acceptance. Secret file locations must stay outside allowlisted build/public paths. `.dockerignore` excludes the designated folder; consider also excluding stray environment and private-key files within admitted source folders. [Build context rules](../../../.dockerignore) · [Startup](../../../src/Afterform.Web/Program.cs)

## J. Health, Persistence and Startup Behavior

| Scenario | Reviewer result |
|---|---|
| Listening before schema exists | A temporary app using the fresh DB before the first migration returned liveness 200 and readiness 503 `{"status":"Unhealthy"}`. |
| Unreachable database | A separate disposable app configured with a non-listening MySQL port returned live 200 and ready 503 with the same generic response. |
| App restart | `docker compose -p $review restart app` exited 0. Readiness returned 200. Verification-only DB test **1/1** and the private media marker hash matched. |
| Database restart | `docker compose -p $review restart db` exited 0 on the independently labeled review DB. Readiness recovered to 200. Original app and DB container IDs matched. Verification-only DB test **1/1** and the media marker hash matched. The real marker remained HTTP 404. |
| Missing configuration or mismatched migration login | Both negative runs exited 1 and reported a category/class without secret values. |

The command execution policy rejected the combined explicit DB stop/start outage sequence with “blocked by policy.” The reviewer checked an unreachable DB separately and reproduced a real reviewer-owned DB restart and recovery. The developer's exact prolonged stopped-DB sequence remains reported-only. The readiness implementation uses a live connection and compares the exact expected and applied migration IDs. It detects unavailable DB and absent or mismatched history. It would not detect all missing or altered objects behind a matching history ledger. Add external integrity/operational checks if that failure mode matters for upgrades or recovery, and document the limited health guarantee. [Health source](../../../src/Afterform.Web/Data/DatabaseReadinessCheck.cs) · [App health wiring](../../../src/Afterform.Web/Program.cs) · [ASP.NET health checks](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0)

## K. Frontend and HTTP Verification

Live .NET tests verified landing, admin and artist shell routes, Lab entry/trace routes, JavaScript modules, CSS, fonts and SVG with expected media types and nosniff. The separate Chrome smoke loaded five representative pages, recomputed six displayed algorithm outputs with Node crypto, verified an AVIF image’s media type, and logged zero unexpected browser errors. The module and file requests stayed on the same origin.

The host returned JSON 404 `{"code":"not_found"}` with no-store for unknown and unimplemented API routes, including `GET /api/me` and `POST /api/auth/login`. Unknown pages, reset/outbox helpers, and private-file paths used the HTML 404. HEAD preserved status and suppressed body on the exercised API fallback. The supplemental request for an actual private-volume marker returned 404. These establish the current hosting surface. Logged-in portal and admin workflows remain covered by Express tests. [Live HTTP tests](../../../tests/Afterform.IntegrationTests/HostTests.cs) · [HTTP handler](../../../src/Afterform.Web/Http/FoundationHttp.cs)

## L. Independent Test Reproduction

Commands below use `$review=afterform-p2-review-7b4859d09a` from the isolated worktree snapshot, with its private `AFTERFORM_SECRET_DIR`, loopback port 5197 and fresh volumes. The pinned .NET and MySQL checks used Linux amd64. Frontend checks used Windows, PowerShell 7.6.9, Node 24.21.0, npm 11.19.0, and Chrome 158.0.8127.89. `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache (Join-Path $root 'npm-cache')` exited 0 with 78 packages. I checked that port 3200 was available and kept each `TEMP`/`TMP` outside Playwright-managed output.

| Exact invocation | Exit | Total | Passed | Failed | Skipped | Evidence |
|---|---:|---:|---:|---:|---:|---|
| `docker run --rm --network none "${review}-verify:phase2" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 12 | 12 | 0 | 0 | 153 ms runner time. Includes configuration, private storage and text. |
| `docker compose -p $review --profile verification run --rm --no-deps verify` | 0 | 27 | 27 | 0 | 0 | About 1 s runner time. Real MySQL database/roles and HTTP to the live ASP.NET container. Fixture config enforces the explicit disposable service. |
| `docker compose -p $review --profile verification run --rm --no-deps -e AFTERFORM_PERSISTENCE_STAGE=verify verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter FullyQualifiedName~PersistenceMarker` | 0 each | 1 per run | 1 per run | 0 | 0 | 898 and 923 ms after app and DB restart. These rerun one test, with create disabled. |
| `npm.cmd test` | 0 | 214 | 214 | 0 | 0 | 46 suites, 15.51 s, zero cancelled/todo. |
| `npm.cmd run e2e` | 0 | 13 | 13 | 0 | 0 | 23.8 s, installed Chrome. Targets **Express**. |
| `npm.cmd run check` | 0 | — | — | — | — | No TypeScript diagnostics. |
| `node --input-type=module -` with isolated Playwright smoke | 0 | 1 smoke | 1 | 0 | 0 | **ASP.NET Core** at 127.0.0.1:5197. Five page loads, six exact digest checks, image type, JSON fallback and zero unexpected browser errors. |

Build output, resolved package graph, runtime pins, and EF commands are in D. Supplemental MySQL catalog checks used SQL over `docker compose -p $review exec -T db` with the locally mounted disposable administrator credential. The separate pinned SDK ICU probe used `dotnet run --project /tmp/af-probe/Probe.csproj -c Release` within the verify image and exited 0. No exact Windows SDK or ARM64 build, production HTTPS, full platform collation parity, or Phase 3 browser suite was executed.

## M. Security and Phase 3 Readiness Assessment

The handoff identifies Identity EF store integration, schema constraints, session and recovery rows, history and readiness behavior, and private storage/key custody. It is sufficient to start the Phase 3 implementation. Keep one user-row lock order for session issuance and reset. Session creation must recheck credential version after the expensive verification. Reset must recheck recovery proof under the lock and commit credential replacement, token consumption and revocation together. Exercise both ordering directions, rollback, account uniqueness and deployment restart with real MySQL. Add cookie and key lifecycle, throttling, public timing/shape parity, and explicit file-based HMAC secret injection before those functions are exposed. The Phase 1 portable fixtures remain the contract reference where matching .NET endpoints exist. [Phase 3 handoff](PHASE_3_READINESS.md) · [Auth architecture](../phase-01/AUTH_SECURITY_DECISIONS.md) · [Shared cases](../../../tests/contract/phase-01-cases.json)

| Carry-forward item | Owner and evidence required |
|---|---|
| UTF-8 request policy | Phase 3, independent valid/malformed charset tests and agreed coded response. |
| HMAC key provisioning and pair age; login/reset race | Phase 3, bounded provisioning, rotation/expiry/restart and cross-session tests with auth transitions, plus transaction barriers and real DB rollback. |
| Inspector sensitive timing and branch suppression | Phase 4–5, per-stage forbidden fields, failure-shape parity, session ownership, replay and expiry tests. |
| Conditional audio and file/metadata consistency | Phases 5–6, 206/416 and precondition/error headers, interrupted writes, exact limits and reconciliation. |
| Avalanche stale-state and timing copy | Phases 4 and 7, oversize/empty-input and superseded work behavior, accurate timing language and accessible presentation. |

Production cookie behavior, actual HMAC token validation and revocation, and user-facing Identity workflows remain Phase 3 work. Persistent key-ring protection beyond Local, certificate trust, and deliberate proxy configuration require acceptance before external deployment.

## N. Findings and Risk Register

| Severity | Evidence and impact | Recommended correction and responsible phase | Blocks Phase 3 |
|---|---|---|---|
| **P1** | The readiness check in `DatabaseReadinessCheck.cs` compares history IDs. An out-of-band schema change with unchanged history can still appear ready. The repeat migration was independently a no-op and proves neither arbitrary drift detection nor interrupted-DDL repair. | Describe the exact guarantee in the runbook. For future schema changes verify catalog invariants and record recovery steps for a partial MySQL migration or bootstrap. **Phase 3 before additional migrations, or Phase 6 deployment hardening.** | No |
| **P1** | The initial migration applies the 768-byte index prefix and ASCII UUID facets through physical DDL. Future scaffolded changes could lose the prefix or generate an oversized index despite a green snapshot check. | Preserve and test the catalog attributes after future migrations. Test a long shared-prefix ordering case against the production query at **Phase 5**. | No |
| **P1** | The Local key ring persists without proven encryption at rest, and external MySQL certificate verification and app HTTPS were not exercised. | Configure and verify key protection and trusted certificates before using authentication outside the Local profile. Exercise cookie lifecycle and explicit proxy trust in **Phases 3 and 6**. | No |
| **P1** | Existing Phase 1 credential lifecycle and public timing decisions are specified as design while the related middleware and service boundaries remain to be implemented. | Implement and test HMAC key and pair expiry, reset/login transaction races, and UTF-8 behavior in **Phase 3**. Enforce public trace rules in **Phase 4**. | No |
| **P2** | Docker allowlists admit all ordinary files under Web/.NET sources, so stray environment or key files placed there outside the excluded secret folder could enter the build context. Current review found a scoped, safe secret layout. | Keep secret generation outside the checkout and consider explicit excludes and an automated build-context check. **Before external packaging.** | No |
| **P2** | Scalar and expansion probe plus real SQL support the pinned ICU setting. Platform parity and compound input coverage remain bounded. | Keep the pin, add collation/version and index migration fixtures in **Phase 5**, and verify any newly supported platform before advertising parity. | No |

No P0 finding. The managed command rejection narrowed the outage sequence only. The independent connection failure, real restart, and both persistence checks establish the required lifecycle evidence. The dedicated review project is retained healthy on loopback with its own test data. Existing developer and unrelated Docker resources were preserved.

## O. Final Phase 2 Review Verdict

The reproduced build, catalog and constraint checks, migration repeatability, security boundaries, restart/persistence, and both browser baselines satisfy Phase 2 entry requirements for the next phase. The remaining risks have owners and can be addressed within their assigned scope. The formal phase decision is recorded separately by the coordinator.

**APPROVED — READY FOR PHASE 3**
