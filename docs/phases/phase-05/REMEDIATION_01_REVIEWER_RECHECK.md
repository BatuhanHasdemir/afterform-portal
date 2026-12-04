# AFTER/FORM Phase 5 independent remediation recheck 01

**Review date** 4 December 2026 (Europe/Istanbul)  
**Subject** Malformed demo IDs, MP3 display-name parity, and final-source regressions

## A. Executive Verdict

Recommend Phase 5 for the coordinator’s decision. The original P1 is resolved on all four routes. The two original P3 filename discrepancies are resolved. The focused matrix produced 32 code-only 404s for eight malformed spellings across four routes, four identical 404s for an absent canonical ID, and four 200s for a valid existing ID. Authentication, role, ownership concealment, CSRF, body validation, and review persistence passed. The approved Local deployment requires one writer per private media volume.

## B. Repository Baseline and Isolation

- Branch `dev-alper` at `5c235c9333b2f5d893920b14129f9491e372c039`. The index held no staged changes, with 37 modified tracked paths and 26 untracked files. The evidence directory contains the full porcelain list, index listing, and SHA-256 manifest.
- Copied and byte-verified all 348 tracked and non-ignored untracked files before running verification. Built both images from that copy. The clean build and tests used Compose project `afterform-p3-remp4b41962dd`, loopback port `5287`, dedicated MySQL and media/key/recovery volumes, two dedicated `/28` networks, and privately generated test secrets. The fixed Express browser runner used free port 3200 with its own temporary directory. The filename comparator started an Express instance with a separate data directory and an ephemeral loopback port.
- Compared file hashes with the original independent Phase 5 snapshot. The application/test deltas were `DemoHttp.cs`, `MediaAudio.cs`, `MediaUpload.cs`, `MediaHttpTests.cs` and `demos.test.js`. Documentation deltas were the Developer remediation handoff, a link to it appended to the test evidence, and the original Reviewer report, which was added after taking the historical snapshot. There was no other application, test, contract, migration, or configuration delta.
- Scope was verified before fault fixtures by matching the app and DB Compose project and service labels, Docker’s published port, and the ownership labels on all four reviewer volumes. Both app and MySQL health checks passed. Test records were created in the fresh database. The repository suites provisioned their own built-in synthetic identities there.

Evidence root `C:/Users/Windows11/AppData/Local/Temp/afterform-p5-r01-b41962dd`. [Original independent report](REVIEWER_REPORT.md) · [Developer handoff](REMEDIATION_01_DEVELOPER.md) · [Historical and Developer evidence index](TEST_EVIDENCE.md)

## C. Original P1 Reproduction and Root Cause

The original independent real-MySQL run sent `not-a-uuid` as an authorized requester to each path below. For PATCH it sent a fresh CSRF token and a contract-valid status body. All four returned 500 with code `server.error`, the corresponding absent UUID requests returned 404 with code `demo.not_found`, and the isolated application logged four sanitized `FormatException` class names. The Developer’s separately preserved negative-control log reports one failed test as intended (exit 1, 0 passed, 1 failed, 0 skipped) and records all four old bodies byte-for-byte. I inspected both logs. This turn used only builds of the remediated application. The prior independent run and the Developer’s control establish the old side of the comparison.

| Authorized operation with `not-a-uuid` | Original observed | Remediated observed and contracted |
|---|---|---|
| `GET /api/demos/{id}` | `500 {"code":"server.error"}` | `404 {"code":"demo.not_found"}` |
| `GET /api/demos/{id}/audio` | `500 {"code":"server.error"}` | `404 {"code":"demo.not_found"}` |
| `GET /api/admin/demos/{id}` | `500 {"code":"server.error"}` | `404 {"code":"demo.not_found"}` |
| `PATCH /api/admin/demos/{id}/status` | `500 {"code":"server.error"}` | `404 {"code":"demo.not_found"}` |

The old code bound the string route segment into the mapped primary-key predicate before validation. EF’s value conversion called `Guid.ParseExact(value, "D")` on that parameter. The generic HTTP boundary translated the resulting format failure to the 500 envelope. The historical reviewer log is `afterform-p5-review-1c360271/review-malformed-id.log` under the same temp parent. The Developer’s control is `afterform-rem01-5b1cabd9/control.log`. [Original finding](REVIEWER_REPORT.md#w-security-findings-and-risk-register) · [EF conversion](../../../src/Afterform.Web/Data/PortalDbContext.cs#L137)

## D. Shared UUID Validation Source Review

`DemoHttp.IsCanonicalId` checks length 36, calls nonthrowing `Guid.TryParseExact(id, "D", …)`, and uses ordinal string equality against the parsed UUID’s lowercase D representation. The existing DTO emits that representation, and the entity defaults and database renderings use the same form. The contract treats demo IDs as opaque strings and documents canonical lowercase UUID ordering. An exact issued key is therefore a supported ID, while alternative UUID spellings have no documented right to alias it. The predicate has no version or variant restriction.

The shared detail handler checks before composing its visible-demo query, covering both the artist and admin route. Audio checks before querying or opening the file. Review checks after parsing and field validation but before its first query and retry loop. Each rejection uses the existing `DemoHttp.Missing()`. The converter and general exception boundary remain in place and the diff adds no exception suppression. The guard short-circuits demo query construction by inspection. Session resolution can still use MySQL. I did not profile SQL statements. [Shared detail and review handlers](../../../src/Afterform.Web/Demos/DemoHttp.cs) · [Audio handler](../../../src/Afterform.Web/Demos/MediaAudio.cs#L30) · [ID defaults](../../../src/Afterform.Web/Data/PortalEntities.cs#L15) · [Approved wire behavior](../phase-01/API_CONTRACT_DECISIONS.md) · [OpenAPI](../../openapi.yaml)

## E. Four-Route Live HTTP Verification

An independent scratch client created two artists, uploaded a generated one-second MPEG-1 Layer III tone as `Route control.mp3`, then made real HTTP requests to Kestrel backed by the dedicated MySQL service. The admin followed the same login path. A repeat used a separately generated admin identity and password, provisioned only in the reviewer-owned database. Each row was run on all four routes listed in section C. PATCH used a fresh session-bound CSRF token with `{"status":"accepted","statusNote":"  scoped reviewer decision  "}`.

| Input per route | Expected | Observed on all four routes |
|---|---|---|
| Issued lowercase D-form key of the new demo | 200 | 200, exact ID in JSON or exact uploaded bytes for audio |
| Fresh UUID in canonical D form, absent from the database | code-only 404 | `404 {"code":"demo.not_found"}` |
| `not-a-uuid` | code-only 404 | `404 {"code":"demo.not_found"}` |
| Issued ID with its last character removed (35 units) | code-only 404 | `404 {"code":"demo.not_found"}` |
| Issued ID with final character replaced by `z` | code-only 404 | `404 {"code":"demo.not_found"}` |
| Issued ID with hyphens removed | code-only 404 | `404 {"code":"demo.not_found"}` |
| Issued ID in braces | code-only 404 | `404 {"code":"demo.not_found"}` |
| Uppercase spelling of the issued ID | code-only 404 | `404 {"code":"demo.not_found"}` |
| Issued ID with a leading ASCII space (`%20`) | code-only 404 | `404 {"code":"demo.not_found"}` |
| Issued ID with a trailing ASCII space (`%20`) | code-only 404 | `404 {"code":"demo.not_found"}` |

The harness compared response text exactly and checked `Cache-Control: no-store` for each negative response. The private audio check compared the full response bytes against the input. A scoped `docker logs --since <UTC timestamp> <review-project>-app-1` query counted zero `FormatException` records and zero unhandled/application-request failure markers during the focused run. Files `focused.log` and `snapshot/reviewer-r01-http.mjs` record every case and input construction. The repeat’s output is `focused-generated.log`.

## F. Authentication, Role and CSRF Precedence

Separate cookie contexts were used for unauthenticated guest, owner, different artist, and admin. The following exact envelopes passed on both malformed and existing IDs where specified.

| Context and input | Observed |
|---|---|
| Guest across all four routes with a valid guest CSRF token for PATCH | `401 {"code":"auth.unauthenticated"}` |
| Artist on admin GET or on admin PATCH with valid artist CSRF | `403 {"code":"auth.forbidden"}` |
| Different artist on shared detail/audio for existing foreign, absent canonical, or malformed key | `404 {"code":"demo.not_found"}` for all three |
| Admin PATCH with malformed key and absent or invalid token | `400 {"code":"csrf.invalid"}` |
| Admin PATCH with malformed key, valid token and status string outside the enum plus numeric note | `400 {"code":"validation.failed","fields":{"status":["invalid_value"],"statusNote":["invalid_value"]}}` |
| Admin PATCH with malformed key, valid token and malformed JSON | `400 {"code":"validation.failed"}` |
| Guest and artist PATCH with valid respective CSRF token and malformed JSON | 401 or 403 with the corresponding exact auth envelope |
| Admin PATCH with malformed key and valid token and body | `404 {"code":"demo.not_found"}` |
| Admin PATCH with existing ID and valid token and body | 200. The owner subsequently read the accepted status and trimmed note. |

A reviewer-only MySQL read confirmed revision 1 with pending status and no note, revision 2 after acceptance with `scoped reviewer decision`, and revision 3 after a valid `in_review` update with a whitespace-only note that persisted as SQL NULL. Authentication resolves the session before `AuthHttp` validates a mutation’s CSRF token. Endpoint metadata defers JSON parsing until after the role filter, followed by field validation and then the ID guard. Existing demo ownership is enforced by the shared scoped query. [Middleware order](../../../src/Afterform.Web/Program.cs#L84) · [CSRF and body metadata](../../../src/Afterform.Web/Auth/AuthHttp.cs#L15) · [Role and ownership queries](../../../src/Afterform.Web/Demos/DemoHttp.cs#L23)

## G. MP3 Filename Parity Recheck

The Phase 1 contract calls for a cleaned basename, a 255 UTF-16-unit display cap, an MP3 extension and a valid ID3 or MPEG Layer III prefix. The Developer now checks the final bounded name for a nonempty stem and a case-insensitive `.mp3` suffix. The live comparator used the same generated 16,512-byte MPEG fixture through actual multipart Express and ASP.NET endpoints. It compared the exact rejection JSON and the complete stable fields of accepted responses, including the unchanged display name, content type, size and SHA-256. It validated each generated ID, timestamp suffix and response Location separately.

| Filename / control input | UTF-16 units | ASP.NET / Express | Exact result |
|---|---:|---|---|
| `Session Track.MP3` | 17 | 201 / 201 | Identical accepted display name |
| `İzmir Çığ Öyküsü.mp3` | 20 | 201 / 201 | Identical accepted display name |
| `Mix 🎵 𝄞.mp3` | 13 | 201 / 201 | Identical accepted display name |
| `.mp3` | 4 | 415 / 415 | `{"code":"upload.unsupported_type"}` |
| 251 `a` characters and `.mp3` | 255 | 201 / 201 | Exact 255-unit name |
| 252 `b` characters and `.mp3` | 256 | 415 / 415 | `{"code":"upload.unsupported_type"}` |
| 249 `c` characters, `🎵` and `.mp3` | 255 | 201 / 201 | Exact 255-unit name |
| 254 `d` characters, `🎵` and `.mp3` | 260 | 415 / 415 | `{"code":"upload.unsupported_type"}` |
| `Track.wav` with valid MP3 bytes | 9 | 415 / 415 | `{"code":"upload.unsupported_type"}` |
| `Track.mp3` with ordinary text bytes | 9 | 415 / 415 | `{"code":"upload.unsupported_type"}` |

The original run observed 201 on .NET and 415 on Express for both `.mp3` and the 256-unit ASCII case. Both now agree. ASP.NET strips both kinds of path separator through last-segment selection and avoids splitting a surrogate pair at the cap. The extension check works on metadata only, and the signature gate still rejects a valid name with invalid bytes. File creation and promotion continue to use a separate server-generated UUID. The smoke verified the private UUID-backed file and MySQL digest against HTTP bytes. [Upload validation and storage](../../../src/Afterform.Web/Demos/MediaUpload.cs) · [Express comparator implementation](../../../dev-mock/routes/demos.mjs#L169) · [Approved filename and upload rules](../phase-01/API_CONTRACT_DECISIONS.md#media-and-additional-http-methods)

A supplemental comparison used interior U+0085 and U+009F in the display names `A\u0085B.mp3` and `A\u009FB.mp3`. Both runtimes returned 201 with matching size and SHA-256. ASP.NET stored the display name `AB.mp3`, while Express preserved each interior character. The historical source contains the same cleanup expressions. ASP.NET uses `char.IsControl`, and Express explicitly removes C0 and DEL. This is a pre-existing metadata fidelity difference in the Express reference. It does not affect private storage addressing or validity of the tested files.

## H. New Regression Test Quality

- `ResourceIdsPreserveAuthorizedMissingAndErrorPrecedence` creates a real uploaded record, two artists, a guest and an admin. Its first aggregate assertion assembles all four responses before asserting the exact status/body vector. The Developer’s control log shows that assertion catches all four original failures. The remainder checks valid existing, canonical absent and variant IDs, plus guest, role, foreign ownership and absent-CSRF precedence. It compares complete error text. Its successful status update checks HTTP 200. Existing lifecycle coverage separately checks concurrency and persisted review effects.
- `Mp3ExtensionIsCheckedOnTheDisplayedBasename` and the Express test apply the same six filename cases to real uploads with an approved ID3-prefix fixture. They assert exact successful display names and exact code-only 415 bodies, including both original failure cases, the inclusive cap, uppercase extension, Unicode and wrong extension. The independent harness uses a generated MPEG tone and compares additional cases and stable success fields.
- Coverage gaps in the two new shipped .NET cases include invalid-but-present CSRF, malformed or invalid body precedence, trailing whitespace as its own case, and direct persisted revision/note assertions in the new ID case. The independent checks cover each. An all-numeric generated UUID is theoretically possible, so the shipped case skips the uppercase observation only when its uppercased spelling is unchanged. The pre-existing media lifecycle and security assertions were retained, and the diffs add the new cases without replacing them. [New MySQL tests](../../../tests/Afterform.IntegrationTests/MediaHttpTests.cs#L21) · [Express regression](../../../tests/integration/demos.test.js)

## I. Final Build and Test Execution Matrix

All commands ran from the independent snapshot unless otherwise noted. `$root` is the evidence root in B, `$snap = "$root/snapshot"`, and `$project = "afterform-p3-remp4b41962dd"`. PowerShell used `$compose=@('-f',"$snap/compose.yaml",'-f',"$root/ipam.yaml",'-p',$project)`, `AFTERFORM_PORT=5287`, `AFTERFORM_DOTNET_URL=http://127.0.0.1:5287`, `AFTERFORM_DOTNET_PROJECT=$project`, `AFTERFORM_SECRET_DIR=$root/secrets`, and `TEMP`/`TMP` pointing to `$root/temp`. Each test command wrote its own log and exit status. The runner is `$root/run-review.ps1`.

Command forms used in the table:

```powershell
# INTEGRATION <filter>
docker compose @compose --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter <filter>
# CHROME <suite paths> <stage>
npx.cmd --no-install playwright test -c playwright.dotnet.config.js <suite paths> --output "$root/results-<stage>"
# Between rate-sensitive cohorts
docker compose @compose restart app
docker compose @compose up -d --no-build --wait --wait-timeout 100 app
```

| Check | Command / argument | Exit | Passed / failed / skipped or outcome | Evidence in `$root` |
|---|---|---:|---|---|
| Compose config | `docker compose @compose config --quiet` | 0 | Valid | Setup |
| Pinned .NET Release build and publish | `docker compose --progress plain @compose --profile verification build --no-cache app verify` | 0 | Locked restore, Release build (0 warnings, 0 errors) and publish | `dotnet-build.log` |
| App and real MySQL startup | `docker compose @compose up -d --no-build --wait --wait-timeout 120 app` | 0 | App and MySQL healthy | `provision.log` |
| Repeat migration | `docker compose @compose run --rm --no-deps migrate` | 0 | Repeat succeeded on the fresh DB | `repeat-migrate.log` |
| Locked JS dependency install | `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache 'C:/Users/Windows11/AppData/Local/Temp/afterform-p4-v4ed2cbd4b/npm-cache' --prefer-offline` | 0 | Installed into independent snapshot | `npm-ci.log` |
| TypeScript | `npm.cmd run check` | 0 | Passed | `typescript.log` |
| Node | `npm.cmd test` | 0 | 231 / 0 / 0 | `node.log` |
| .NET unit | `docker run --rm --network none "${project}-verify:phase3" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 40 / 0 / 0 | `unit.log` |
| Real MySQL media | INTEGRATION `'FullyQualifiedName~MediaHttpTests\|FullyQualifiedName~MediaFailureTests'` | 0 | 5 / 0 / 0 | `mysql-media.log` |
| Real MySQL inherited | INTEGRATION `'FullyQualifiedName!~MediaHttpTests&FullyQualifiedName!~MediaFailureTests'` | 0 | 42 / 0 / 0 | `mysql-inherited.log` |
| Portable auth HTTP | `node --test tests/contract/dotnet-auth-cases.mjs` | 0 | 20 HTTP cases / 0 / 0, plus one TAP parent | `auth-cases.log` |
| Auth rate limit | `node --test tests/contract/dotnet-auth-rates.mjs` | 0 | 1 / 0 / 0 | `auth-rates.log` |
| Signed-in MySQL outage | `node --test tests/contract/dotnet-auth-outage.mjs` | 0 | 1 / 0 / 0, 19 observations | `auth-outage.log` |
| Media durability and restart | `node --test tests/contract/dotnet-media-durability.mjs` | 0 | 1 / 0 / 0 | `media-durability.log` |
| ASP.NET media Chrome | CHROME `media.spec.js` `chrome-media` | 0 | 2 / 0 / 0 | `chrome-media.log` |
| ASP.NET auth and Inspector Chrome | CHROME `auth.spec.js inspector.spec.js` `chrome-auth` | 0 | 9 / 0 / 0 | `chrome-auth.log` |
| Inspector privacy Chrome | CHROME `inspector-remediation.spec.js` `chrome-privacy` | 0 | 15 / 0 / 0 | `chrome-privacy.log` |
| Inspector mount and focus Chrome | CHROME `inspector-mount.spec.js` `chrome-mount` | 0 | 18 / 0 / 0 | `chrome-mount.log` |
| Express Chrome | `npm.cmd run e2e -- --trace off --output "$root/express-results"` | 0 | 13 / 0 / 0 | `express.log` |
| Direct HTTP and precedence | `node ./reviewer-r01-http.mjs` | 0 | 4 valid, 4 absent and 32 malformed route checks, plus precedence and persistence | `focused.log` |
| Fresh independent admin cross-check | `node ./reviewer-r01-http-generated.mjs` | 0 | Same route and security observations with a newly generated admin identity and credential; repeat excluded from suite totals | `focused-generated.log` |
| Filename parity | `node ./reviewer-r01-filename.mjs` | 0 | 10 scenarios against each backend | `filename.log` |
| Additional C1 display check | `node ./reviewer-r01-filename-c1.mjs` | 0 | 2 paired filename normalization checks matched their runtime-specific expectations | `filename-c1.log` |
| Independent media boundary and byte verification | `node ./reviewer-r01-media-smoke.mjs` | 0 | All assertions passed, including 100,000,000 and 100,000,001 bytes | `media-smoke.log` |

The Dockerfile pins SDK 10.0.404 and ASP.NET Core and .NET runtime 10.0.15 by digest. The reviewed host reported MySQL 8.4.13 and both .NET runtimes at 10.0.15. Central package pins are EF Core 10.0.15, Oracle MySQL EF provider 10.0.12, and MySql.Data 26.10.0. The 47 MySQL and 44 ASP.NET Chrome counts each combine disjoint cohorts. The auth outage observations, supplemental scripts and historical negative control are excluded from the normal suite totals. [Build pins](../../../Dockerfile) · [Packages](../../../Directory.Packages.props) · [Compose definition](../../../compose.yaml)

## J. Media and Inspector Regression Results

- A generated one-second MP3 uploaded, returned the correct SHA-256 and played back byte-for-byte. An independent streamed file of exactly 100,000,000 bytes returned 201 with 100,000,435 bytes of total multipart transport. Adding one file byte returned 413. The accepted large upload’s independent stream hash agreed with the response, the private blob, binary MySQL SHA-256, and full authorized HTTP playback. Authorized responses gave complete 200 bytes, correct 206 ranges, and the empty 416 with size-bearing `Content-Range`. The durability test exercised app and DB restart, staging failure, orphan reconciliation, and transient trace loss.
- The admin decision persisted and appeared to the artist. Review note normalization, clearing, and revision behavior were confirmed in MySQL. The media smoke also exercised concurrent reviews and verified both completed revisions.
- Another session could not retrieve the protected Inspector trace. The independent smoke matched the absent response shape, checked the retained-session cache and revocation behavior, and verified authorized retrieval through a properly bound session. Chrome separately observed one upload request, one authorized trace retrieval, and distinct browser, server and synthetic event origins. Replay produced no further mutation or trace GET. Local SHA-256 verification sent no API request, and the pending digest race did not replace the newer comparison.
- The 18 Chrome mount tests covered delayed and blocked Inspector loading, preserved focused editing, keyboard order, IME composition, and form submission. The media Chrome case blocked decorative `fingerprint.js` and completed sign-in, upload, local verification, and logout. Browser privacy tests passed for close, expiry, replay, replacement, and detached markup. The signed-in/guest MySQL outage returned the expected responses in all 19 observations, including readiness 503 with live static assets and sanitized database-backed failures. Its log audit counted five sanitized errors, zero unhandled faults, and zero raw fault or fixture-secret matches. Chrome independently verified recovery after MySQL restarted. [Media Chrome assertions](../../../tests/e2e-dotnet/media.spec.js) · [Mount assertions](../../../tests/e2e-dotnet/inspector-mount.spec.js) · [Privacy assertions](../../../tests/e2e-dotnet/inspector-remediation.spec.js) · [Scoped outage suite](../../../tests/contract/dotnet-auth-outage.mjs)

## K. Security Findings and Remaining Risks

| Finding or boundary | Status at this gate |
|---|---|
| Original P1, malformed authorized demo ID produces a 500 | Resolved on all four routes. The contracted 404 was observed exactly, and the focused log window had zero format failures. |
| Original P3, `.mp3` and 256-unit basename diverge from Express | Resolved for both reported edges. The 255-unit inclusive case and the signature control also agree. |
| P3 residual, interior C1 control characters in filename metadata | Pre-existing, nonblocking display difference. .NET strips the two tested characters as required by the cleanup rule. Express keeps them. Both accepted the same valid bytes with the same SHA-256. |
| Local private media has one application writer per volume | Existing deployment constraint. Reconciliation tracks in-flight files within one process. This review exercised the approved single-writer topology. |
| Production deployment and physical loss | TLS, external recovery, key custody, multi-process storage and admission, operational monitoring, physical storage loss and production saturation belong to later verification. |

No new P0 or P1 finding in the reviewed changes. The scoped app logs and real HTTP behavior are live observations. The claim about early demo lookup is based on source order. [Storage scope](MEDIA_AND_STORAGE_IMPLEMENTATION.md) · [Phase 6 readiness](PHASE_6_READINESS.md)

## L. Data Preservation

The reviewer commands used the isolated snapshot, test-only users and secrets, and the dedicated project. Scoped restarts, outage simulation, reconciliation and fixture setup targeted only that project. Compared starting and ending manifests for all 348 original paths and verified identical bytes, the same branch and HEAD, no staged changes, and identical original Git status after accounting for this new report. The original Reviewer report’s SHA-256 remained `e87102418fe46721f9e91b122f3c66ac07714c2e243aa03caf7fe8ef6eed40ba`. All pre-existing container identities and named volumes still existed. The reviewer-owned app and database were stopped after the suites (exit 0). Its isolated volumes and logs were retained. The preservation audit found all 149 pre-existing containers by ID and name and all 135 pre-existing named volumes. The only checkout addition is this review report.

## M. Phase 5 Readiness Assessment

The remediated build meets the Phase 5 gate for the approved Local scope. The blocking ID issue, access and CSRF precedence, private media lifecycle, Inspector regressions, and all mandatory build and test cohorts were independently exercised. The original filename discrepancy is closed. The single-writer constraint and later deployment work remain recorded. Formal approval and authorization for any next phase belong to the coordinator.

## N. Final Independent Verdict

**APPROVED — READY FOR COORDINATOR PHASE 5 DECISION**
