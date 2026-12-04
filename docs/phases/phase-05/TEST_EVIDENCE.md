# Phase 5 Developer test evidence

## Reproduction environment

The working tree was copied into `%TEMP%/afterform-phase5-cc467f13/source` with all tracked and non-ignored untracked paths. Docker used project `afterform-p3-remp4cc467f13` and port 5281. Only that project's database, media, keys and recovery volumes were used for verification. The repository's normal Compose file was merged with a scratch `ipam.json` defining two checked non-overlapping /28 networks. The test project used freshly scoped secrets. Node scripts verified the project labels and loopback binding before fault or restart operations. Browser trace, screenshot and video recording were disabled for the credential-bearing scenarios. The host used Windows, Node 24.21.0, npm 11.19.0 and installed Chrome 158.0.8127.89. Compose 5.5.1 used Engine 29.8.0 on Linux amd64. The application used SDK 10.0.404, ASP.NET Core 10.0.15, EF Core 10.0.15, Connector/NET 26.10.0 and MySQL 8.4.13.

In the commands below, `@c` is the PowerShell array `-f compose.yaml -f <scratch>/ipam.json -p afterform-p3-remp4cc467f13`. Set `AFTERFORM_PORT=5281`, `AFTERFORM_DOTNET_URL=http://127.0.0.1:5281`, `AFTERFORM_DOTNET_PROJECT=afterform-p3-remp4cc467f13` and a test-only `AFTERFORM_SECRET_DIR`. Run from the isolated copy. Use `docker compose @c restart app` followed by `docker compose @c up -d --no-build --wait --wait-timeout 100 app` between the suites that share the original IP rate budget. The media integration test provisions the disposable browser administrator. Run it before the browser media scenario. Counts below are passed/failed/skipped. A dash denotes a command without test counters.

## Executed checks

| Command | Environment | Exit | Counts | Evidence |
|---|---|---:|---|---|
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --prefer-offline` | Windows scratch | 0 | — | Installed 78 packages from package-lock |
| `node dev-mock/openapi.mjs` | Windows | 0 | — | Regenerated docs/openapi.yaml. The Node suite checks reproducibility and both runtime scopes |
| `npm.cmd ls --depth=0` | Windows scratch | 0 | — | node-dependencies.log |
| `docker run --rm afterform-p3-remp4cc467f13-verify:phase3 list Afterform.slnx package --include-transitive --no-restore` | Linux SDK image | 0 | — | dotnet-dependencies.log |
| `npm.cmd run check` | Windows scratch | 0 | — | ts-final.log |
| `npm.cmd test` | Windows scratch | 0 | 230/0/0 | node-final.log. Includes media allowlist, generation expiry, SHA-256 avalanche and shared Express contract |
| `npm.cmd run e2e -- --trace off --output "$work/browser-express"` | Installed Chrome and Express | 0 | 13/0/0 | browser-express.log |
| `docker compose --progress plain @c --profile verification build app verify` | Pinned Linux amd64 SDK and runtime | 0 | — | build-release.log. Release build and publish |
| `docker run --rm afterform-p3-remp4cc467f13-verify:phase3 restore Afterform.slnx --locked-mode --force` | Pinned .NET 10 SDK | 0 | — | locked-restore.log. All three project lockfiles restored |
| `docker compose @c up -d --no-build --wait --wait-timeout 100 app` | Fresh isolated MySQL | 0 | — | up-first.log and migrator output. Applied both migration IDs and attained readiness |
| `docker compose @c run --rm --no-deps migrate` | Existing isolated MySQL schema | 0 | — | repeat-migration.log. EF reported an up-to-date database |

| `docker compose @c config --quiet` | Isolated Compose | 0 | — | Release configuration resolved |
| `docker run --rm afterform-p3-remp4cc467f13-verify:phase3 test tests/Afterform.UnitTests -c Release --no-build --no-restore` | Linux SDK image | 0 | 40/0/0 | release-unit.log. Media signatures, basename and ranges, trace capacity and TTL, and the Phase 3 baseline |
| `docker compose @c --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter 'FullyQualifiedName~MediaHttpTests\|FullyQualifiedName~MediaFailureTests'` | Isolated MySQL and real HTTP | 0 | 3/0/0 | release-mysql-media.log. Media and exact boundaries, private bytes, roles, trace projection, Unicode sort/search, review concurrency and database-write failure/reconciliation |
| `docker compose @c --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter 'FullyQualifiedName!~MediaHttpTests&FullyQualifiedName!~MediaFailureTests'` | Isolated MySQL and actual host | 0 | 42/0/0 | release-mysql-regression.log. Includes migration history and no model drift |
| `node --test tests/contract/dotnet-auth-cases.mjs` | Windows and isolated ASP.NET Core | 0 | 21/0/0 | release-dotnet-auth-cases.log. Twenty HTTP subtests plus the parent |
| `node --test tests/contract/dotnet-auth-rates.mjs` | Windows and isolated ASP.NET Core | 0 | 1/0/0 | release-dotnet-auth-rates.log |

| `node --test tests/contract/dotnet-auth-outage.mjs` | Windows and isolated MySQL | 0 | 1/0/0 | release-dotnet-auth-outage.log. 19 expected HTTP observations, zero unhandled faults, five sanitized faults |
| `node --test tests/contract/dotnet-media-durability.mjs` | Windows and isolated MySQL | 0 | 1/0/0 | release-dotnet-media-durability.log. Durable file/metadata and session survived restart, projection expired on restart and old orphans were removed |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js media.spec.js --output "$work/release-results-chrome-media"` | Installed Chrome against isolated .NET/MySQL | 0 | 2/0/0 | release-chrome-media.log. Artist/admin workflow, blocked decoration, exact partial media bytes, safe traces, stale verification, languages, keyboard and logout |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js auth.spec.js inspector.spec.js --output "$work/release-results-chrome-auth"` | Installed Chrome against isolated .NET/MySQL | 0 | 9/0/0 | release-chrome-auth.log |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js inspector-remediation.spec.js --output "$work/release-results-chrome-privacy"` | Installed Chrome against isolated .NET/MySQL | 0 | 15/0/0 | release-chrome-privacy.log |

| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js inspector-mount.spec.js --output "$work/release-results-chrome-mount"` | Installed Chrome against isolated .NET/MySQL | 0 | 18/0/0 | release-chrome-mount.log. Includes throttling and IME |
| `node --test tests/contract/dotnet-media-durability.mjs` after adding disconnect coverage | Windows and isolated MySQL | 0 | 1/0/0 | durability-cancellation.log. Observed live staging before disconnect and verified cleanup |
| `git diff --check` | Windows checkout | 0 | — | No whitespace errors |

The 275 application, configuration and verification paths match the isolated snapshot by SHA-256. The user databases and verification databases used distinct Docker resources.

## Earlier runs and remediation

| Command | Environment | Exit | Counts | Finding |
|---|---|---:|---|---|
| `docker compose @c --profile verification run --rm --no-deps verify` on the initial media image | Isolated MySQL and real HTTP | 1 | 40/2/0 | integration-baseline.log. Two inherited assertions expected the old unimplemented route and single migration. Replaced with equivalent fallback coverage and complete migration and drift checks |
| `docker compose @c --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter 'FullyQualifiedName~MediaHttpTests'` | Isolated MySQL and real HTTP | 1 | 1/1/0 | mysql-media.log. Connector/NET replaced Turkish İ with ?. Explicit utf8mb4 corrected the transport encoding |
| Same filtered media command after the encoding fix | Isolated MySQL and real HTTP | 0 | 2/0/0 | mysql-media-final.log. Original exact Turkish ordering assertion passed |
| `node --test tests/contract/dotnet-auth-cases.mjs` with the first media-cache middleware | Windows and isolated ASP.NET Core | 1 | 19/2/0 | dotnet-auth-cases.log. The response retained the cookie handler's no-cache directive |
| `node --test tests/contract/dotnet-auth-outage.mjs` with the first media-cache middleware | Windows and isolated MySQL | 1 | 0/1/0 | dotnet-auth-outage.log. HealthChecks' default caching policy replaced the expected no-store header |
| `node --test tests/contract/dotnet-media-durability.mjs` first run | Windows and isolated MySQL | 0 | 1/0/0 | dotnet-media-durability.log. Scoped staging permission failure, truncated multipart, restart persistence, reconciliation and trace loss |

The first attempt to prepare an isolated Docker network ran before Docker Desktop became available. It did not start a container. After startup, the same setup succeeded using checked network assignments. The recorded unsuccessful suites were rerun after remediation. The Developer report gives the resulting review verdict.

The subsequent [remediation 01 evidence](REMEDIATION_01_DEVELOPER.md) covers the independent review's malformed demo ID and MP3 filename findings, including the pre-fix negative control.
