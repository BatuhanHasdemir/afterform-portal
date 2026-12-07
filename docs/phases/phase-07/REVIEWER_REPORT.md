# AFTER/FORM — Phase 7 independent reviewer report

**Review date** 7 December 2026 (Europe/Istanbul)  
**Scope** Local academic demonstration, classroom materials, and final delivery

## A. Executive Summary

Recommend Phase 7 for the coordinator’s Local academic delivery decision. The approved Phase 5 implementation was preserved. All six scenarios ran in one completed live classroom rehearsal. All mandatory regressions passed on the final source. Instructor playback and local file verification sent zero application API requests. A stale header and topology diagram in the inherited architecture document are the one meaningful documentation caveat. They do not block the presentation because the setup instructions and current application demonstrate the correct architecture.

This review used genuine ASP.NET Core and MySQL in disposable loopback projects and independently drove the classroom sequence through installed Chrome. Separate automated suites covered the final submitted source. The Phase 5 coordinator decision and historical remediation evidence establish the approved baseline. Developer test counts, screenshots and earlier notes were reviewed as submitted evidence.

## B. Repository Baseline and Phase 5 Preservation

The checkout was `dev-alper` at `81c29975cad0e4b4b1d2a8b2e2388505ca9d2b51`. The reviewed merge and Phase 5 commit `9e36e560475e902c31ce927d964e5ff562d77173` have exactly the same Git tree, `f4876d306dca2f5815576d83258fd3b5eeadfa73`. `git diff --exit-code 9e36e56 HEAD` exited 0. The applicable approval is the Phase 5 coordinator’s Local single-writer decision. The historical reviewer’s exact malformed-ID correction and the existing C1 display-name caveat remain in that evidence. [Phase 5 decision](../phase-05/PHASE_5_DECISION.md) · [Original independent Phase 5 review](../phase-05/REVIEWER_REPORT.md) · [Phase 5 correction](../phase-05/REMEDIATION_01_REVIEWER_RECHECK.md)

I recorded Git status and the complete index before testing. Three tracked paths were modified, 13 paths were untracked, and the staged diff was empty. The review copy included all 363 tracked and nonignored untracked files, each SHA-256 verified. Reviewed instructions included root `AGENTS.md`, the phase index, README, architecture and the Phase 5 approval artifacts. The deferred Phase 6 path contained no tracked phase artifact, and the Phase 6A workflow and `verify-dotnet.mjs` were absent.

## C. Phase 7 Source Changes

The Developer’s inventory is complete. Tracked changes were `README.md` and the eight string edits across `web/js/i18n/en.js` and `web/js/i18n/tr.js`. The additions were one `presentation.spec.js`, seven Phase 7 Markdown documents and five PNGs. The scoped comparison found no changes to backend, auth/CSRF, EF models, migrations, storage, audio authorization, hashing, Inspector runtime, Compose, lockfiles, current Playwright configuration, or inherited tests. README now describes the actual ASP.NET Core application and references the classroom guide. [README](../../../README.md) · [English strings](../../../web/js/i18n/en.js) · [Turkish strings](../../../web/js/i18n/tr.js) · [New browser spec](../../../tests/e2e-dotnet/presentation.spec.js)

## D. Classroom Environment Reproducibility

I first recorded all Compose projects, container IDs/names/states, named volumes, network IDs/names, and TCP listeners. An existing project was listening on loopback 5080. The classroom guide checks 5081 and explicitly allows another free port. This review used 5317 for the regression project and 5319 for the final fresh classroom rehearsal. Both project names were generated independently and checked against existing container, volume and network labels before startup. Docker’s default network allocation worked. No subnet override was needed. [Demo guide](DEMO_SETUP.md)

- Regression project `afterform-p3-remp464952e61`, `http://127.0.0.1:5317`. A locked, no-cache Release build produced the app and verification images. Initial MySQL and app were healthy, migration had exit 0, and both health routes returned 200. Repeating migration succeeded.
- Classroom project `afterform-p3-remp4340146d3`, `http://127.0.0.1:5319`. The reviewed images came from the exact build above and were separately tagged for a fresh project with new secrets and new volumes. Before data work I verified the app/DB/migrate labels, all four volume labels, both network labels and the published loopback port. The admin fixture passed on the second fresh stack.
- The port preflight recognized the existing occupied 5080 without making a request or starting a service there. Both reviewer ports were checked before use. The guide’s port-conflict remedy is to select another free port and use that value consistently, issuing recovery links at the new origin. Its private `ps -a` and recent-log diagnostics are correctly scoped. The separate actual database outage restored readiness after restart.
- I stopped only the classroom app and DB, then resumed with the same port, secrets and volumes. Both health routes returned 200. A fresh authenticated Chrome context confirmed the accepted decision and note, and the real API returned the same original-file digest. To repeat with empty data, use a new name, empty secret directory and independent volumes. The two projects directly exercised this fresh-start pattern. The verified setup works without using a host SDK or host MySQL service.

Review evidence is in `C:/Users/Windows11/AppData/Local/Temp/afterform-p7-review-64952e61`, abbreviated `$root` below. The work copy is `$root/source`. Evidence consists of redacted check outputs, command transcripts a source-byte manifest, and Docker inventories. It has private disposable demo secrets and should be treated as local working material. [Compose](../../../compose.yaml) · [Secret helper](../../../infra/New-FoundationSecrets.ps1)

## E. Demonstration Data and Safety

I ran the repository’s scoped `ResourceIdsPreserveAuthorizedMissingAndErrorPrecedence` fixture before the classroom demonstration. It created a test-only administrator and synthetic records in the new MySQL database. The existing public registration path created artists. The read/write operations targeted only the new project. I sourced the standard synthetic admin fixture offscreen and did not echo its values. A second invocation of the secrets helper on an already-created reviewer directory was refused with all four original file hashes unchanged. [Scoped administrator fixture](../../../tests/Afterform.IntegrationTests/MediaHttpTests.cs#L21) · [Safety guide](DEMO_SETUP.md)

The audio generator ran with the documented `toneMp3({ frequency: 440, seconds: 3 })` using separate fresh output directories. Both 48,768-byte files have the same length. The second flips bit 0 of zero-based byte 500. A complete XOR count found exactly one differing bit; a second encoding reproduced the original bytes. The corresponding independent SHA-256 values are below. They are public classroom fixtures.

| Fixture | SHA-256 |
|---|---|
| `af-tone.mp3` | `f2e659b65b88c6c4b8afb2a2c7661631ff04657d6c00fccf69f0f72dde8428a3` |
| `af-tone-changed.mp3` | `c132de3bd0e9e8def2d692e2115bc49d59a2979f0d626aea102c2ae03b51bd66` |

The live and fallback rehearsal titles and accounts were distinct. Only the original file was submitted. The altered MP3 remained a local picker input. Recovery used the private mailbox of the reviewer-owned project and an offscreen in-memory link handoff with no traces, screenshots, clipboard or public transcript. [Fixture implementation](../../../dev-mock/make-fixtures.mjs) · [Classroom setup](DEMO_SETUP.md) · [Scenario privacy steps](DEMO_SCENARIOS.md#3-recovery-request-and-password-reset)

## F. Six Security Inspector Scenarios

The independent rehearsal used installed Chrome with isolated cookie/storage contexts, actual form submissions, the private Local mailbox, and genuine application requests against MySQL. The narrative order below follows the delivery package. Instructor controls were also rehearsed separately before live operations. [Runbook](PRESENTATION_RUNBOOK.md) · [Detailed scenario guide](DEMO_SCENARIOS.md)

| Scenario and initial state | Performed actions | Expected and actual outcome | Result and repetition |
|---|---|---|---|
| 1. Registration, fresh guest and unused synthetic address | Opened the registration Inspector, filled the form, submitted, stepped through salt, first PRF and fictional Identity record, replayed the capture and closed it. | Actual HTTP 201 and a browser-observed outcome. The configuration showed 220,000 iterations while synthetic parameters showed 2. The guest endpoint still returned 401 before sign-in. Replay made zero API calls, and close cleared the visible capture. | **PASS.** Use a new address for another real registration, or Restart for local replay. |
| 2. Sign-in, registered artist in guest context | Submitted an incorrect password, then the correct password. Opened the live capture and Instructor, replayed, and continued into the artist session. | HTTP 401 and the generic error, then HTTP 200 plus a real artist session. The observed status and session evidence appeared without fixture credentials, cookies or CSRF values. | **PASS.** Sign out or use a separate guest context before repeating. Keep wrong attempts below the rate-limit budget. |
| 3. Recovery, disposable artist already signed in in one context and a separate guest context | Requested recovery, observed the synthetic expiry clock, retrieved only the matching private mailbox entry in memory, cleared the recovery query by allowing the app to load, reset, refreshed the older context and signed in with the replacement. | Bodyless HTTP 202 and generic acknowledgement. The browser removed the query. Actual reset returned 204. The signed-in context became 401 and redirected to login, replacement sign-in returned 200, and no proof appeared in the Inspector or web storage. The synthetic clock advanced from 3599 to 3600 seconds and changed to expired. | **PASS.** Request a new link for a repeat. Retain the documented private handoff or show the example clock as fallback. |
| 4. CSRF, standalone Instructor and a stale pair on a validly formed sign-in | Selected CSRF protection, checked inner/outer HMAC cards, compared the public value with independent HMAC. In a live login rehearsed a stale pair, opened the live CSRF scenario in the same Inspector and selected the rejected protection record. | The synthetic tag matched RFC 4231, with educational labels and no API traffic. The protected browser request returned the exact `400 {"code":"csrf.invalid"}`. It refreshed once and retried the deliberately wrong credential as ordinary HTTP 401. A later correct sign-in succeeded. Switching the live scenario selector to CSRF showed the distinct 400 detail. | **PASS.** Replay the example locally. For the live rejection detail, switch from the sign-in lesson to CSRF before a new attempt replaces the capture. |
| 5. MP3 upload, signed-in owner with generated original file | Selected the valid MP3 and Rock, opened Inspector, submitted, stayed on the receipt, selected the browser HTTP outcome and inspected the server stages. Replayed, followed Continue, and operated Chrome’s playback control. | HTTP 201, a pending record with expected filename, size/type and SHA-256, source-separated timeline and four redacted server rows after one trace GET. Replay made zero API requests. The authorized full response matched the file, a 206 carried exact requested bytes, and Chrome advanced playback past 0.25 seconds. The latest lifecycle summary shows the digest result after completion. The 201 remains in the HTTP outcome row. | **PASS.** Use a unique title for the next live upload. Inspect the live receipt in its original session before continuing. Short loopback transfers can yield few progress observations. |
| 6. Local integrity, authorized detail for the exact original | Paused playback, opened Verify a file and its Inspector, chose the original then the altered fixture, verified displayed digests, and opened the one-bit demonstration. | The original displayed Match and the altered file displayed No match. Both digests equaled the independently calculated values. Each selection caused zero new application API requests. Chrome requested only the existing same-origin icon sprite in those windows. | **PASS.** Reuse the same two files, in either order. Keep the correct authorized detail open. |

The other tests independently preserve the Phase 5 malformed-ID contract, 100,000,000-byte inclusive upload boundary and one-byte rejection, private 200/206/416 semantics, and fault handling. The live demo evidence above is from a separate Chrome rehearsal. The disclosed runbook nuances relate to choosing a timeline or scenario row and do not affect the underlying operations.

## G. Instructor Mode and Keyboard Controls

I entered the standalone detailed dialog with Enter. Focus moved to Close. The Scenario combobox exposed exactly seven selections in the documented order. Step counts were Registration 4, Sign-in 5, Recovery request 2, Reset 5, CSRF 5, Upload 2 and File verification 2. Every step was labelled educational. The empty browser/server legend in the Instructor view accurately reports the absence of live results.

End, Left and Home advanced or reversed the selected timeline step and kept focus on it. Normal timed Play advanced, Pause held the position, and Play via Enter resumed. Previous/Next and Restart moved to the expected steps. At 390 px the document and dialog stayed within their horizontal bounds. Reduced motion disabled autoplay and allowed manual steps. Escape removed the dialog and returned focus to the launching button.

The standalone browser listener observed zero new API requests across initial lesson selections, playback and replay. The live registration, sign-in, reset, upload and integrity checks replayed captures locally. An already completed operation could be reviewed without submitting its form again. Opening Instructor from a live capture exposed no live rows. Replay did not send a new authentication mutation, upload or trace lookup. [Instructor regression](../../../tests/e2e-dotnet/presentation.spec.js) · [Inspector playback and source rendering](../../../web/js/inspector/panel.js)

## H. Educational Accuracy and TR/EN Localization

I read every changed string in both locales. The four pairs are semantically aligned.

| Changed copy | Technical assessment |
|---|---|
| Session-cookie description | Both now say SameSite=Lax limits cross-site use. That correctly leaves exceptions and independent request validation. HttpOnly protects the cookie from ordinary page-script reads. |
| CSRF description | Both explain that protected mutations carry a separate token, failing validation is rejected, and the token renews on sign-in/sign-out. The unchanged title “a separate token for every change” can sound like a unique token is minted per operation. The client actually caches the current token and the body describes rotation correctly. |
| Integrity match | Both say digest equality supports integrity against the reference. They do not claim proof of authorship, original provenance or a mathematically certain byte identity. Use the trusted stored reference in the classroom explanation. |
| Integrity mismatch and avalanche | Both identify different SHA-256 digests and say a one-bit alteration can change many digest bits. Neither presents an exact universal count. The 124 bits belong to the fixed `abc`/`abb` teaching vector. |

The live configuration is Identity V3 with PBKDF2-HMAC-SHA512, 220,000 iterations, 16 bytes of salt and a 32-byte subkey. A salt distinguishes records and is separate from the derivation operation. The password example and recovery replacement use fictional inputs and two iterations. I independently recomputed four sample derivations with Node `pbkdf2Sync`, verified that a changed salt altered the result, confirmed the recovery proof digest and SHA-256 compression output against native hashing, and recomputed the public HMAC vector. The one-bit `abc`/`abb` comparison independently produced 124 differing bits. `node ./review-educational-vectors.mjs` returned 0. [Configured record format](../../../src/Afterform.Web/Auth/PasswordRecords.cs) · [Educational vectors](../../../web/js/inspector/examples.js) · [PBKDF2](https://www.rfc-editor.org/rfc/rfc8018.html) · [RFC 4231 HMAC test vectors](https://www.rfc-editor.org/rfc/rfc4231.html)

The lesson meanings are sound. Hashing yields a one-way digest, while encryption can protect confidentiality and supports decryption with a key. The file SHA-256 is unkeyed, while HMAC-SHA256 authenticates signed data using a shared secret. The application separately validates the paired cookie/header, signed metadata and session binding, then applies role/ownership checks. Authenticating an account and authorizing a resource are explained separately. The Inspector’s browser and authorized redacted server sources represent observed outcomes, progress and upload stages. The derivation, recovery clock and compression rounds are teaching values. No claim of access to private Identity calculations is needed or observed in the package. [Request validation and MAC](../../../src/Afterform.Web/Auth/CsrfProtection.cs) · [Cookie specification, SameSite handling](https://datatracker.ietf.org/doc/html/draft-ietf-httpbis-rfc6265bis#section-5.6.7.1) · [HMAC construction](https://www.rfc-editor.org/rfc/rfc2104.html) · [NIST Secure Hash Standard](https://csrc.nist.gov/pubs/fips/180-4/upd1/final)

## I. Artist/Administrator Workflow

The owner uploaded a pending demo, played it and found it in My submissions. The administrator used a separate Chrome context, submitted the Admin title search, opened the matching record, and saved Accepted and the note `Classroom review complete.` The PATCH returned 200. After refresh the artist saw both values. The administrator received the same private MP3 bytes. A different authenticated artist received `404 {"code":"demo.not_found"}` on both the detail and audio endpoints. The artist’s and administrator’s sign-outs each returned 204, and the signed-out artist’s audio request returned 401. The artist also switched EN → TR → EN through the actual language buttons.

The prepared fallback was also exercised with a different disposable artist, a separately titled original-file upload, and an accepted administrator note. Neither the fallback preparation nor the complete live workflow relied on a restart mid-presentation. The later stop/resume check is independent of those interactions. [Classroom sequence](PRESENTATION_RUNBOOK.md#d-artist-and-administrator-workflow)

## J. SHA-256 MATCH/MISMATCH and Network Isolation

The request observer began after authorized playback was paused. In the completed rehearsal it recorded zero `/api/` requests during the Match selection and zero during the No match selection. Each comparison window had two same-origin `GET /assets/icons.svg` events from UI rendering. The tested file bytes and digests were not included in those static asset requests. I compared each displayed digest with a native SHA-256 computed from the corresponding disk file. The local Inspector replay likewise added no application API traffic.

The client-side check intentionally compares the picker’s SHA-256 against the persisted metadata for the authorized record. The application upload and audio responses used the generated original. The altered file was supplied only to the local picker. The independent MP3 digest values in E also exactly match the published result crops. The synthetic difference count is independent of both MP3s. [Browser file verifier](../../../web/js/components/verify-file.js) · [Integrity scenario](DEMO_SCENARIOS.md#6-local-file-integrity)

## K. Presentation Regression Test Quality

The new spec is a distinct 45th ASP.NET Chrome case. It uses the real standalone Security page and the existing Inspector dialog. It independently selects all seven lessons, checks expected first and last headings, moves keyboard focus with End, verifies the current step marker, and requires every row to be educational. It checks dialog reflow, focus on opening and closing, and zero captured API calls across lesson selection and playback. With Playwright’s virtual clock the test verifies timed advancement, pause and resume, keyboard activation, previous/next and restart. It emulates reduced motion and requires autoplay to be disabled while manual steps function. Its normal Playwright fixture owns and closes its browser context. No arbitrary real-time sleeps or modified inherited assertions were introduced.

There is overlap with existing privacy and keyboard tests. The added value is the complete seven-lesson catalog on the standalone page and the end-to-end transport-control assertions in one desktop flow. It checks the two ends of each lesson and counts its source markers. The independent browser rehearsal and inherited tests cover additional intermediate cards and live operations. [New presentation regression](../../../tests/e2e-dotnet/presentation.spec.js) · [Baseline Chrome configuration](../../../playwright.dotnet.config.js)

## L. Independent Build and Test Results

The tested final snapshot includes the final TR/EN edits. Environment was Windows 11 build 26200, PowerShell 7, Node 24.21.0/npm 11.19.0, Playwright 1.64.1, installed Chrome 158.0.8127.108, Docker Engine 29.8.0 Linux/amd64 and Compose 5.5.1. The pinned Linux SDK was 10.0.404. The observed app runtime was 10.0.15, and MySQL reported 8.4.13. The clean build reran `dotnet restore Afterform.slnx --locked-mode`, `dotnet build Afterform.slnx -c Release --no-restore` and `dotnet publish src/Afterform.Web -c Release --no-build --no-restore -o /out`. Compilation had zero warnings and errors. [Dockerfile](../../../Dockerfile) · [Compose profile](../../../compose.yaml)

Commands were run from `$snap=$root/source`. PowerShell defined `$compose=@('-f',"$snap/compose.yaml",'-p',$project)`, `AFTERFORM_PORT` and `AFTERFORM_DOTNET_URL` for the two scoped ports in D, `AFTERFORM_DOTNET_PROJECT=$project`, `AFTERFORM_SECRET_DIR` for that project’s private keys, and a private scratch TEMP/TMP. For the final classroom run, `AFTERFORM_CLASSROOM_MEDIA="$root/audio-classroom"`. The regression orchestrator is `$root/review-run.ps1`.

```powershell
# MYSQL <filter>
docker compose @compose --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter <filter>
# CHROME <specs> <stage>
node node_modules/@playwright/test/cli.js test -c playwright.dotnet.config.js <specs> --output "$root/results-<stage>"
# Before rate-sensitive cohorts, only on the reviewer regression project
docker compose @compose restart app
docker compose @compose up -d --no-build --wait --wait-timeout 100 app
```

| Check | Executed command or argument | Exit | Pass / fail / skip or result | Evidence under `$root` |
|---|---|---:|---|---|
| Secret creation and safe repeat | `./infra/New-FoundationSecrets.ps1 -Directory $env:AFTERFORM_SECRET_DIR`, then repeat on first reviewer directory | 0 initial; repeat refused | All four original file hashes unchanged | `secret-overwrite-control.log`, `runner.log` |
| Compose configuration | `docker compose @compose config --quiet` | 0 | Valid | `config.log` |
| Locked Release build/publish | `docker compose --progress plain @compose --profile verification build --no-cache app verify` | 0 | Clean restore, compile and publish | `build.log` |
| Fresh MySQL and app, migrations | `docker compose @compose up -d --no-build --wait --wait-timeout 150 app` and `docker compose @compose run --rm --no-deps migrate` | 0 / 0 | Health routes 200, one-shot migration 0, two migration IDs applied on repeat | `provision.log`, `migrations.log`, `runner.log` |
| Classroom-admin bootstrap | MYSQL `'FullyQualifiedName~ResourceIdsPreserveAuthorizedMissingAndErrorPrecedence'` on review-owned projects | 0 | One real HTTP/MySQL case per invocation. Repeats excluded from the 47 | `classroom-admin-fixture.log`, `demo-admin-fixture.log`, `fresh-demo-admin-fixture.log` |
| Locked Node dependencies | `npm.cmd ci` | 0 | Locked install | `npm-ci.log` |
| TypeScript | `npm.cmd run check` | 0 | Passed | `typescript.log` |
| Node | `npm.cmd test` | 0 | 231 / 0 / 0 | `node.log` |
| OpenAPI consistency | `npm.cmd run openapi` and before/after `Get-FileHash` | 0 | Byte matched, SHA-256 `17755b9bacea45cb75725ef20d0b90e3514d2391f1b8fa3feb0fbba96137f7f3` | `openapi.log`, `openapi-compare.log` |
| .NET unit | `docker run --rm --network none "${project}-verify:phase3" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 40 / 0 / 0 | `unit.log` |
| MySQL media | MYSQL `'FullyQualifiedName~MediaHttpTests\|FullyQualifiedName~MediaFailureTests'` | 0 | 5 / 0 / 0 | `mysql-media.log` |
| MySQL inherited | MYSQL `'FullyQualifiedName!~MediaHttpTests&FullyQualifiedName!~MediaFailureTests'` | 0 | 42 / 0 / 0 | `mysql-inherited.log` |
| Auth contracts | `node --test tests/contract/dotnet-auth-cases.mjs` | 0 | 20 HTTP cases / 0 / 0, aggregate parent excluded | `auth-cases.log` |
| Rate limit | `node --test tests/contract/dotnet-auth-rates.mjs` | 0 | 1 / 0 / 0 | `auth-rates.log` |
| Signed-in MySQL outage | `node --test tests/contract/dotnet-auth-outage.mjs` | 0 | 1 / 0 / 0, 19 expected HTTP observations and sanitized fault audit | `auth-outage.log` |
| Media durability/restart | `node --test tests/contract/dotnet-media-durability.mjs` | 0 | 1 / 0 / 0 | `media-durability.log` |
| ASP.NET media Chrome | CHROME `media.spec.js` `chrome-media` | 0 | 2 / 0 / 0 | `chrome-media.log` |
| ASP.NET auth/Inspector Chrome | CHROME `auth.spec.js inspector.spec.js` `chrome-auth` | 0 | 9 / 0 / 0 | `chrome-auth.log` |
| ASP.NET privacy Chrome | CHROME `inspector-remediation.spec.js` `chrome-privacy` | 0 | 15 / 0 / 0 | `chrome-privacy.log` |
| ASP.NET mount/focus Chrome | CHROME `inspector-mount.spec.js` `chrome-mount` | 0 | 18 / 0 / 0 | `chrome-mount.log` |
| ASP.NET presentation Chrome | CHROME `presentation.spec.js` `chrome-presentation` | 0 | 1 / 0 / 0 | `chrome-presentation.log` |
| Express reference Chrome | `npm.cmd run e2e -- --trace off --output "$root/express-results"` | 0 | 13 / 0 / 0. This is reference-backend evidence. | `express-chrome.log` |
| Direct classroom verification | `node ./review-classroom.mjs` with new database and audio files | 0 | All six scenarios, Instructor controls, artist/admin, privacy, and zero integrity API requests | `classroom-delivery.log` |
| Stop/resume | `docker compose @compose stop app db`, `docker compose @compose up -d --no-build --wait --wait-timeout 150 app`, `node ./review-classroom.mjs --resume` | 0 / 0 / 0 | Both health probes 200, status/note/digest survived | `demo-stop.log`, `demo-resume.log`, `demo-resume-browser.log` |
| Independent educational vectors | `node ./review-educational-vectors.mjs` | 0 | Four PBKDF2 derivations, HMAC, SHA-256 and recovery digest | `education-vectors.log` |
| Isolated cleanup | `docker compose @compose --profile verification down --volumes --remove-orphans` after ownership checks | 0 | All reviewer-owned stack objects removed, original inventory preserved | `cleanup-*.log`, `preservation.log` |

The 47 MySQL and 45 ASP.NET Chrome totals combine disjoint cohorts. The scoped admin fixture, supplemental direct browser rehearsal, and auth/outage observations are not extra cohort cases. Prior-phase results are separate. Seven early supplemental passes exited 1 while I corrected the scratch harness. `classroom.log` captured browser navigation before reading the fallback upload response. `classroom-final.log` and `classroom-verified.log` captured an attempt to find the CSRF detail in the sign-in lesson. `classroom-complete.log` captured an early explicit navigation during a registration redirect. `classroom-demonstrated.log` captured using the final digest summary to find the earlier upload 201. `classroom-observed.log` captured an assertion that included static icon requests. `classroom-evidence.log` captured an unsubmitted Admin search. The final run corrected those harness issues and completed every scenario with exit 0. The first resume probe, `demo-resume-browser-first.log`, exited 1 because the selected status radio also includes the localized current-state label. The corrected browser selector and real status query passed. Application source and existing tests were unchanged.

## M. Screenshots and Privacy Review

I opened and inspected all five PNGs. Their visible app copy agrees with the corresponding live views or deterministic educational examples. PNG inspection found no textual or EXIF metadata chunks. These are observations of the submitted images and a comparison with the independent runtime and generated fixtures.

| Submitted image | What it actually shows |
|---|---|
| [01 Instructor PBKDF2](evidence/01-instructor-pbkdf2.png) | The Registration Instructor lesson. The configured 220,000 profile and two-iteration synthetic example are separately captioned. The view explicitly says no browser observation is available. |
| [02 Instructor HMAC](evidence/02-instructor-hmac.png) | The synthetic RFC 4231 tag, educational labels, example pads, and formulas. The visible digest independently matched the public test vector. |
| [03 Upload redacted](evidence/03-upload-redacted.png) | A cropped authorized server projection labelled “SHA-256 finalized” and “Completed.” It contains no account or upload-identifier fields. The browser rehearsal independently observed the server stages. |
| [04 Local match](evidence/04-local-match.png) | The current English match wording and public original-tone digest, exactly matching the regenerated fixture. |
| [05 Local mismatch](evidence/05-local-mismatch.png) | The current English mismatch wording and public altered-tone digest, exactly matching the regenerated fixture. |

The final classroom harness also checked the rendered Inspector, web storage and scoped app log output against the tracked synthetic credential values, tokens, cookies and recovery proof. It found zero literal matches on those checked surfaces. No new screenshots, videos or traces were captured. None of the submitted crops exposes a real credential, cookie, CSRF secret, proof, private file path or private user record. Screenshots 01 and 02 are Instructor examples. They do not represent actual Identity internals or a real CSRF MAC. The redacted upload crop represents one approved server-report stage only. [Evidence index](FINAL_VALIDATION.md#screenshots-and-limits)

## N. Documentation and Delivery Audit

I read the seven Phase 7 documents together and checked all 37 local link targets across the package and README. All link paths resolved. Setup prerequisites, the project and port preflight, artist/admin split, generated demo data, migration checks, safe cleanup, reruns and private recovery are usable. The setup and runbook distinguish live execution from fallback lessons and screenshots. The presentation has a clear practical sequence and recovery instructions, and the case-specific limitations are visible.

The retained architecture header and early topology diagram still present ASP.NET Core as future work even though the same document, its backend section, the README and runbook document the live backend. That stale overview is the substantive documentation defect in Q. The sequence’s introductory sentence also credits Chrome with serving the frontend. ASP.NET Core serves the frontend, and Chrome renders it. The remainder of the runbook describes the correct same-origin relationship. [Runbook](PRESENTATION_RUNBOOK.md) · [Setup](DEMO_SETUP.md) · [Historical architecture headline](../../ARCHITECTURE.md#L4)

## O. Phase 6 Deferral and Deployment Limitations

The repository and delivery package consistently defer Phase 6. The applicable acceptance scope is loopback HTTP, Local recovery and exactly one active writer for a private media volume. Production TLS/reverse-proxy configuration, external email, distributed admission, multi-writer storage, operational monitoring and disaster recovery are unverified. Hosted CI, other browser engines, physical projectors and screen readers were outside this run. These are scope boundaries for the academic demonstration. [Phase 5 Local approval](../phase-05/PHASE_5_DECISION.md) · [Developer limitations](DEVELOPER_REPORT.md#q-deferred-phase-6-limitations)

## P. Data Preservation

I recorded the environment before creating the reviewer projects. After the checks I verified the original state at the file and Docker-object level. All 363 original file hashes, branch, HEAD, working-tree status and index matched. All 24 original containers retained their initial IDs, names and states. The 139 original named volumes, 11 networks and seven Compose project statuses matched. Port 5080 stayed occupied by its original deployment, and reviewer ports 5317 and 5319 were released. Label queries returned zero containers, volumes and networks for every reviewer project. Cleanup for an owned project ran only after comparing the app, database, migration, attached networks and named volume labels with the chosen project. The isolated synthetic records and recovery mailbox were retired with the reviewer volumes. Scratch logs and test-only files remain under `$root`. The sole addition to the original checkout is this report.

## Q. Findings and Risk Register

| Severity and disposition | Reproduction and actual behavior | Expected behavior, impact and proposed correction |
|---|---|---|
| **P2, documentation, nonblocking for the classroom scope** | Read the architecture header and early topology diagram. They say the backend is absent or future work while the same document’s body, Phase 7 README and genuine demo show a deployed ASP.NET Core/MySQL solution. | A student should find the current architecture immediately. The dedicated setup, runbook and final validation supply the correct workflow, so this does not block the six scenarios. Refresh the inherited header and early diagram and label Express as the reference runtime. [Stale header and topology](../../ARCHITECTURE.md#L4) |
| **P3, runbook precision** | The upload receipt can settle on the digest-comparison summary. HTTP 201 is shown by selecting the browser HTTP outcome row. After a rehearsal decision, the admin desk retains its previous results until a search is submitted. The fresh correct search returned the live upload. The live CSRF detail is under the CSRF scenario selector. | Add the exact UI gestures to the speaking notes. Select the browser HTTP outcome row, submit the admin search with Enter, and switch to CSRF when demonstrating the live protection result. Also say ASP.NET Core serves the frontend and Chrome renders it. All operations were reproducible. [Classroom sequence](PRESENTATION_RUNBOOK.md) · [Scenario instructions](DEMO_SCENARIOS.md) |
| **P3, educational wording** | The unchanged title describes “a separate token for every change” in EN and TR. Code can reuse the current CSRF token until it is refreshed or the auth state changes. The revised bodies accurately describe rejection and rotation. | Clarify that the token is separate from the cookie and accompanies protected changes. This avoids implying per-request token issuance. [English copy](../../../web/js/i18n/en.js#L467) · [Turkish copy](../../../web/js/i18n/tr.js#L467) · [Client token path](../../../web/js/core/api.js#L149) |
| **Inherited scope constraint** | The approved deployment and test each use one Local app writer and hold media privately. Prior review also found an Express/ASP.NET display normalization difference for interior C1 characters. | Continue with the approved single-writer topology and the fixed generated demo filenames. Production coordination and the residual reference parity issue stay outside the classroom gate. [Phase 5 decision](../phase-05/PHASE_5_DECISION.md) |

No unresolved P0 or P1 finding. The stale architecture overview can be deferred without affecting the classroom sequence. The screenshots and current delivery instructions identify the tested Local product and its limits.

## R. Coordinator Handoff

The coordinator can consider Phase 7 acceptance for the approved Local university demonstration. The delivery evidence is the independently completed six-scenario classroom run, the final-source suites, the private setup/resume and cleanup checks, and the five inspected screenshot crops. The architecture overview and wording issues above remain documented. Formal acceptance remains the coordinator’s decision.

## S. Final Independent Verdict

**APPROVED — READY FOR COORDINATOR PHASE 7 DECISION**
