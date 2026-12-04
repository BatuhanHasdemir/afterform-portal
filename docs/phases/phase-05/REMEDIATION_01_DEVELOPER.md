# Phase 5 remediation 01 — Developer recheck handoff

## A. Independent Findings Addressed

The [independent review, section W](REVIEWER_REPORT.md#w-security-findings-and-risk-register) identified four authorized demo routes returning 500 for malformed identifiers (P1) and two MP3 names classified differently across runtimes (P3). The negative control below reproduces the P1 on the submitted Phase 5 application.

## B. Root Cause Analysis

The handlers compared a route string with the mapped demo primary key. During query parameter conversion, the EF mapping called `Guid.ParseExact(value, "D")`. A malformed string raised `FormatException`, which the existing HTTP boundary rendered as `500 {"code":"server.error"}`. For filenames, the application checked the suffix of the unbounded basename and subsequently truncated the display name. A suffix check also treated the entire name `.mp3` as an extension.

## C. Exact Source Changes

| File | Change |
|---|---|
| [DemoHttp.cs](../../../src/Afterform.Web/Demos/DemoHttp.cs) | Add one canonical-ID predicate. Call it before the detail query shared by both roles and before the status-update query/retry loop. |
| [MediaAudio.cs](../../../src/Afterform.Web/Demos/MediaAudio.cs) | Apply the same predicate before the visible-demo query and any file lookup. |
| [MediaUpload.cs](../../../src/Afterform.Web/Demos/MediaUpload.cs) | Apply the extension check to the bounded display name and require a character before the final extension. |
| [MediaHttpTests.cs](../../../tests/Afterform.IntegrationTests/MediaHttpTests.cs) | Add two real HTTP/MySQL cases covering ID and filename boundaries. |
| [demos.test.js](../../../tests/integration/demos.test.js) | Exercise matching filename vectors through the Express upload endpoint. |

## D. UUID Validation and HTTP Contract Behavior

The contract exposes IDs as opaque strings. The issued demo key uses lowercase ASCII hex in the 36-character hyphenated D form. The predicate checks length, parses with `TryParseExact`, and compares the canonical D string ordinally to the input. It accepts any canonical UUID bit pattern. An uppercase spelling, surrounding whitespace, braces or omitted hyphens cannot alias an existing opaque key. For a matched resource route, malformed keys return the same code-only 404 as an absent row or a concealed foreign demo. A completely omitted path segment can identify the collection itself. The HTTP tests use a 35-character incomplete ID to exercise the resource boundary unambiguously. [Contract decisions](../phase-01/API_CONTRACT_DECISIONS.md)

## E. Authorization and CSRF Precedence

The middleware resolves the session and checks CSRF on PATCH. Endpoint filters then enforce the required role. An authorized PATCH retains the existing JSON/body validation before the ID check. Guest requests with a valid token receive 401, artists on an admin endpoint receive 403, and missing CSRF receives 400 even for malformed IDs. Session resolution can access MySQL. Malformed IDs return before any demo entity query is built.

## F. MP3 Filename Parity Decision

The Phase 1 display cap is 255 UTF-16 units. The Express reference takes the last cleaned, trimmed name segment, caps it, then checks its final extension case-insensitively. ASP.NET now checks that same displayed name for a nonempty stem and final `.mp3`. It retains its surrogate-safe cap and independent signature check. With valid ID3 data, `.mp3` and 252 ASCII stem characters followed by `.mp3` receive 415. A 251-character stem with that extension succeeds. Opaque storage keys still come from the server. [Express implementation](../../../dev-mock/routes/demos.mjs)

## G. New Regression Tests

`ResourceIdsPreserveAuthorizedMissingAndErrorPrecedence` creates two artists, a separate administrator session and an actual uploaded resource. Its first assertion compares all four authorized malformed responses, including the entire body. It then checks existing, absent, incomplete, nonhex, compact, braced, space-prefixed and alternate-case IDs, plus foreign ownership, guest/role errors and PATCH tokens. Successful PATCH uses an allowed status and a fresh token. The existing lifecycle case separately verifies the persisted decision and 200/206/416 audio bytes and headers.

`Mp3ExtensionIsCheckedOnTheDisplayedBasename` and the Express integration test exercise the same six names with valid MP3 bytes. They compare successful display names and exact 415 envelopes, including Turkish text and a supplementary Unicode character.

## H. Build and Test Execution Matrix

Raw logs and the expanded PowerShell runner are in `%TEMP%/afterform-rem01-5b1cabd9`. The working directory was its `source` snapshot. For the commands below, `$work` is that scratch root and the PowerShell environment was:

```powershell
$env:AFTERFORM_PORT='5294'
$env:AFTERFORM_DOTNET_URL='http://127.0.0.1:5294'
$env:AFTERFORM_DOTNET_PROJECT='afterform-p3-remp45b1cabd9'
$env:AFTERFORM_SECRET_DIR=Join-Path $work 'secrets'
$c=@('-f','compose.yaml','-f',"$work/ipam.json",'-p',$env:AFTERFORM_DOTNET_PROJECT)
```

Command expansions used in the matrix:

```powershell
# INTEGRATION <filter>
docker compose @c --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter $filter
# BROWSER <suite paths> <label>
npx.cmd --no-install playwright test -c playwright.dotnet.config.js @suite --output "$work/release-results-$label"
# Before each isolated integration cohort, contract runner and browser group
docker compose @c restart app
docker compose @c up -d --no-build --wait --wait-timeout 100 app
```

The media filter was `FullyQualifiedName~MediaHttpTests|FullyQualifiedName~MediaFailureTests`. Its disjoint complement was `FullyQualifiedName!~MediaHttpTests&FullyQualifiedName!~MediaFailureTests`. Repeated runs and parent subtests are identified separately.

| Command | Exit | Pass / fail / skip | Log |
|---|---:|---|---|
| `docker compose @c config --quiet` | 0 | — | exits.log |
| `docker compose --progress plain @c --profile verification build app verify` | 0 | Release compile, zero warnings and errors, publish | final-build.log |
| `docker compose @c up -d --no-build --wait --wait-timeout 120 app` | 0 | MySQL and app healthy | final-up.log |
| `docker compose @c run --rm --no-deps migrate` | 0 | Repeat migration | release-repeat-migration.log |
| `npm.cmd ci` | 0 | Locked dependencies installed | npm-ci.log |
| `npm.cmd test` | 0 | 231 / 0 / 0 | node.log |
| `npm.cmd run check` | 0 | TypeScript | check.log |
| `npm.cmd run e2e -- --output "$work/express-results"` | 0 | 13 / 0 / 0 | express.log |
| `docker run --rm "$env:AFTERFORM_DOTNET_PROJECT-verify:phase3" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 40 / 0 / 0 | release-unit.log |
| INTEGRATION, media filter | 0 | 5 / 0 / 0 | release-mysql-media.log |
| INTEGRATION, complementary filter | 0 | 42 / 0 / 0 | release-mysql-regression.log |
| `node --test tests/contract/dotnet-auth-cases.mjs` | 0 | 20 HTTP cases plus one parent / 0 / 0 | release-dotnet-auth-cases.log |
| `node --test tests/contract/dotnet-auth-rates.mjs` | 0 | 1 / 0 / 0 | release-dotnet-auth-rates.log |
| `node --test tests/contract/dotnet-auth-outage.mjs` | 0 | 1 / 0 / 0, including 19 HTTP observations | release-dotnet-auth-outage.log |
| `node --test tests/contract/dotnet-media-durability.mjs` | 0 | 1 / 0 / 0 | release-dotnet-media-durability.log |
| BROWSER `media.spec.js`, label `chrome-media` | 0 | 2 / 0 / 0 | release-chrome-media.log |
| BROWSER `auth.spec.js inspector.spec.js`, label `chrome-auth` | 0 | 9 / 0 / 0 | release-chrome-auth.log |
| BROWSER `inspector-remediation.spec.js`, label `chrome-privacy` | 0 | 15 / 0 / 0 | release-chrome-privacy.log |
| BROWSER `inspector-mount.spec.js`, label `chrome-mount` | 0 | 18 / 0 / 0 | release-chrome-mount.log |

The final four ASP.NET browser groups contain 44 distinct cases. The two MySQL groups contain 47 distinct cases. The outage audit recorded zero unhandled faults and five expected sanitized errors.

## I. Failed Runs and Corrections

Before changing application code, the isolated project built the submitted app and started it against fresh MySQL. After adding the regression, `docker compose --progress plain @c --profile verification build verify` built the test binary only (exit 0). INTEGRATION with filter `FullyQualifiedName~ResourceIdsPreserve` then exited 1, with 0/1/0. The four observed responses were all exactly `500 {"code":"server.error"}`. See `baseline-build.log`, `baseline-up.log`, `control-build.log` and `control.log`. Rebuilding both images with the three source corrections made the same assertion pass. The negative control is excluded from passing counts.

## J. Data and Environment Preservation

All application operations used the new Compose project on port 5294, with its own database, media, keys and recovery volumes. Setup generated private test-only credentials, and assigned two isolated /28 networks (`10.228.244.0/28` and `10.228.244.16/28`). The existing manual and prior verification projects were outside the command scope. The Express runner used its own fixture directory and its configured browser port 3200.

The checked-out branch was `dev-alper`, HEAD `5c235c9333b2f5d893920b14129f9491e372c039`. Comparing the final checkout to the exercised snapshot found 346 byte-identical files after excluding the two remediation documentation updates. These include the original Reviewer report (SHA-256 `e87102418fe46721f9e91b122f3c66ac07714c2e243aa03caf7fe8ef6eed40ba`), EF model, migrations, project configuration and the exercised application/tests. The index was empty.

## K. Remaining Risks

After the checks, `docker compose @c stop app db` stopped only the remediation stack (exit 0). Its private volumes and local evidence remain available.

Private media storage still supports one Local application writer per volume. Distributed writers and physical storage loss remain outside the verified deployment. The malformed-ID database claim concerns demo lookups: the guard placement establishes the short circuit by source inspection, while the HTTP matrix verifies observable behavior. This run used no SQL profiler.

## L. Independent Reviewer Recheck Instructions

1. Copy the current tracked and non-ignored untracked files into a fresh reviewer directory. Choose a free loopback port and a unique Compose project matching `afterform-p3-remp4` followed by eight lowercase hex digits for the existing isolation checks. Create fresh test secrets and scoped volumes. Build both images from that copy using H. Confirm project labels, port mapping and health before testing.
2. Run INTEGRATION with `FullyQualifiedName~ResourceIdsPreserve`. Also issue independent HTTP calls with a new owner, second artist and admin. Try `not-a-uuid` on detail, audio, admin detail and status PATCH. Use a valid token and `{"status":"accepted"}` for PATCH. Compare all four complete responses with `404 {"code":"demo.not_found"}`, then repeat with a valid absent key. Check the owner and administrator can still read a real resource and the administrator can save a decision.
3. Repeat the malformed and existing paths as a guest and foreign artist. Check guest 401, foreign artist reads 404, admin-only 403 for an artist and missing CSRF 400 on PATCH. Independently inspect the three guard locations in C and their order relative to middleware, body validation and the LINQ calls. Check the clean app's sanitized logs during this focused run for `FormatException`.
4. Run INTEGRATION with `FullyQualifiedName~Mp3ExtensionIsChecked` and `node --test tests/integration/demos.test.js`. Send the same valid MP3 bytes to each backend with the names in F/G. Compare status, error body or displayed filename as applicable.
5. Run the entire matrix in H on the final source. Restart only the new app between rate-sensitive groups. Run the media integration group before the media browser suite to provision the scoped admin. Check the maximum upload and one-byte overflow, full/ranged/unsatisfiable audio, SHA-256 and restart persistence, plus Inspector privacy, mount and replay behavior. Record independent outputs and conclusions.

## M. Developer Remediation Verdict

**REMEDIATION IMPLEMENTED AND DEVELOPER-VERIFIED — READY FOR INDEPENDENT RECHECK**
