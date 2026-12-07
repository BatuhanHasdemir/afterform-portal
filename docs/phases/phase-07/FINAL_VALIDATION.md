# Phase 7 final validation

## Environment and evidence

Tests ran on 7 December 2026 using Windows with PowerShell 7, Node 24.21.0, Playwright 1.64.1, installed Chrome 158.0.8127.108, Docker Engine 29.8.0 and Compose 5.5.1. The approved Compose pinned Linux .NET SDK 10.0.404, ASP.NET Core 10.0.15 and MySQL 8.4.13 images. This was one loopback app writer. The verification stack was project `afterform-p3-remp4ea4a8a36`, published at `http://127.0.0.1:5081` while testing.

Local command output is under `%TEMP%/afterform-phase7-ea4a8a36` (`$d` below). The directory holds disposable secrets and private working material. Five individually inspected application screenshots are the shareable evidence.

## Exact command record

During these runs, PowerShell used these settings. A reviewer should use their own project, free port and new secret files.

~~~powershell
$d = "$env:TEMP/afterform-phase7-ea4a8a36"
$p = 'afterform-p3-remp4ea4a8a36'
$env:AFTERFORM_SECRET_DIR = "$d/secrets"
$env:AFTERFORM_PORT = '5081'
$env:AFTERFORM_DOTNET_PROJECT = $p
$env:AFTERFORM_DOTNET_URL = 'http://127.0.0.1:5081'
$c = @('-p', $p, '-f', 'compose.yaml', '-f', "$d/ipam.json")
~~~

| Command | Exit | Pass / fail / skip or outcome | Local log |
|---|---:|---|---|
| `./infra/New-FoundationSecrets.ps1 -Directory $env:AFTERFORM_SECRET_DIR` | 0 | Fresh secret files | `secret-init.log` |
| `docker compose @c config --quiet` | 0 | Compose config resolved | `config.log` |
| `docker compose --progress plain @c --profile verification build app verify` | 0 | Pinned app and verification images built. Restore, compile and publish layers were cached | `build.log` |
| `docker compose @c up -d --no-build --wait --wait-timeout 150 app` | 0 | Fresh storage, both services healthy, migrator exited 0 | `up.log` |
| `docker compose @c ps -a`, `Invoke-WebRequest http://127.0.0.1:5081/health/live` and `Invoke-WebRequest http://127.0.0.1:5081/health/ready` | 0 | Both health endpoints returned 200 on startup and before teardown | `health.log`, `health-final.log` |
| `docker compose @c run --rm --no-deps migrate` | 0 | Repeat migration succeeded. Both migration IDs already applied | `migrations.log` |
| `docker run --rm --network none "${p}-verify:phase3" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 40 / 0 / 0 | `dotnet-unit.log` |
| `docker compose @c --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter 'FullyQualifiedName~MediaHttpTests\|FullyQualifiedName~MediaFailureTests'` | 0 | 5 / 0 / 0, including administrator fixture preparation | `mysql-media.log` |
| `docker compose @c --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter 'FullyQualifiedName!~MediaHttpTests&FullyQualifiedName!~MediaFailureTests'` | 0 | 42 / 0 / 0 | `mysql-regression.log` |
| `npm.cmd run check` | 0 | TypeScript checkJs, before and after the copy edits | `typescript.log`, `typescript-final.log` |
| `npm.cmd test` | 0 | 231 / 0 / 0, before and after the copy edits, counted once | `node.log`, `node-final.log` |
| `node --input-type=module -e "import {openapiYaml} from './dev-mock/openapi.mjs'; import {readFileSync} from 'node:fs'; if(!readFileSync('docs/openapi.yaml').equals(Buffer.from(openapiYaml())))process.exitCode=1; else console.log('OpenAPI matches source byte for byte.')"` | 0 | Byte match | `openapi.log` |
| `docker compose --progress plain @c build app` | 0 | Rebuilt app after translation changes | `build-final.log` |
| `docker compose @c up -d --no-build --wait --wait-timeout 100 app` | 0 | Verified final app readiness with the same test database | `up-final.log` |
| `node "$d/capture.mjs" "$d"` | 0 | Supplemental classroom smoke, real audio advancement, digest checks, API silence, saved decision in artist view | `classroom-rerun.log` |
| `node "$d/recapture.mjs" "$d"` | 0 | Reframed synthetic HMAC evidence at 1280×1040 | `recapture.log` |
| `docker compose @c --profile verification down --volumes --remove-orphans` | 0 | Owned 3 containers, 4 volumes and 2 networks removed. Label queries then found zero | `down.log`, `preservation.log` |
| `git diff --check` | 0 | No whitespace errors | Checkout |

The media filter contains an ordinary literal pipe. Between cohorts the app was restarted with `docker compose @c restart app` and `docker compose @c up -d --no-build --wait --wait-timeout 100 app` to reset the disposable host's process-local admission counters. Both returned 0 each time. This was limited to the verification project.

### Chrome command and counts

For each row the command was `node node_modules/@playwright/test/cli.js test -c playwright.dotnet.config.js <specs> --output <path>` with the loopback settings above. The config disables automatic screenshot, trace and video recording. Common desktop viewport was 1280×800. Existing specs also covered 390px, 680px and 1365px, light/dark, and reduced motion.

| Spec arguments | Output | Exit | Pass / fail / skip | Local log |
|---|---|---:|---|---|
| `media.spec.js` | `$d/results-media` | 0 | 2 / 0 / 0 | `chrome-media.log` |
| `auth.spec.js inspector.spec.js` | `$d/results-auth` | 0 | 9 / 0 / 0 | `chrome-auth.log` |
| `inspector-remediation.spec.js` | `$d/results-privacy` | 0 | 15 / 0 / 0 | `chrome-privacy.log` |
| `inspector-mount.spec.js` | `$d/results-mount` | 0 | 18 / 0 / 0 | `chrome-mount.log` |
| `presentation.spec.js` | `$d/results-presentation` | 1, 1, then 0 | 0 / 1 / 0 on each draft run, then 1 / 0 / 0 | `chrome-presentation.log`, `chrome-presentation-final.log`, `chrome-presentation-confirmation.log` |
| `presentation.spec.js media.spec.js` | `$d/results-final` | 0 | 3 / 0 / 0 on rebuilt app | `chrome-final.log` |

**45 distinct Chrome cases passed.** The first draft Instructor checks expected the wrong final heading for file integrity and then for CSRF. The expected order was corrected to match the fixed lesson catalog. The first supplemental classroom probe exited 1 because it tried to click the mobile menu toggle at desktop width. The successful run clicked the desktop language controls directly. These draft runs and the final repeated media cases are excluded from the distinct totals.

## Mandatory demonstration evidence

| Scenario | Observed result |
|---|---|
| Registration | Real registration HTTP 201, browser result and fictional Identity V3 example. Live configuration and two-iteration example distinguishable. |
| Sign-in and logout | Real successful login, generic failure, authorized session, logout and guest result. |
| Recovery and reset | Real generic 202 and reset 204 via the private Local mailbox. Older authenticated session revoked. Synthetic clock exercised across expiry. |
| CSRF | Authorized normal operations, existing stale-pair 400 and single refresh, and independent RFC 4231 example assertion. |
| MP3 upload and playback | Real 201, native digest equality, four authorized redacted server stages, one projection read, replay with zero additional requests, and Chrome audio advancing beyond 0.25 s. MySQL tests also check private range semantics and ownership. |
| Local integrity | One original and one one-bit-altered MP3 gave MATCH and MISMATCH. Zero additional API requests for either selection. |
| Administrator workflow | Administrator saved Accepted with a note, and the artist saw both after reload. |
| Instructor controls and accessibility | Seven selectable lessons for six scenarios. Keyboard launch and End, labelled dialog and restored focus, playback pause/resume, previous/next, restart and reduced-motion stepping. Translation used actual desktop TR/EN controls. |
| Inspector privacy | Approved privacy assertions passed with disposable accounts and recorder lifetime tests. Synthetic timeline rows contained no real browser/server events. Targeted replay stayed local. |

Independent fixture hashes from the rehearsal were `f2e659b65b88c6c4b8afb2a2c7661631ff04657d6c00fccf69f0f72dde8428a3` for the original and `c132de3bd0e9e8def2d692e2115bc49d59a2979f0d626aea102c2ae03b51bd66` for the altered file.

## Screenshots and limits

- [Instructor view and PBKDF2](evidence/01-instructor-pbkdf2.png)
- [Synthetic HMAC](evidence/02-instructor-hmac.png)
- [Redacted server upload stage](evidence/03-upload-redacted.png)
- [Local match](evidence/04-local-match.png)
- [Local mismatch](evidence/05-local-mismatch.png)

The preservation comparison found the same 24 pre-existing containers by ID, name and state, 139 named volumes and 11 networks by ID and name. It includes an existing AFTER/FORM-labelled network, which remained untouched. The comparison records resource identities, while all writes in the tests targeted new verification resources. The verification stack's containers, volumes and networks have been removed.

Chrome was the demonstration browser. Browser repetitions on other engines, a screen-reader session, and projection on physical classroom hardware were outside this run. The Express browser suite, standalone auth/rate/outage/durability contract scripts and hosted CI were outside this narrow Phase 7 rerun. Node tests included the existing mock HTTP contract suite. No Phase 6 verification runner was used.
