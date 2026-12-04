# AFTER/FORM — PHASE 5 INDEPENDENT REVIEW REPORT

## A. Executive Verdict

**Phase 5 requires a contract fix before advancement.** The pinned ASP.NET Core host accepted a 100,000,000-byte file and rejected 100,000,001 bytes. An independent generator, the private stored file, the MySQL binary value and a streamed authorized audio response agreed on SHA-256. The reviewer exercised role and owner isolation, audio range semantics, concurrent admin updates, session-bound projections, disconnect cleanup, restart, browser replay and Phase 4 regressions.

An independent malformed-ID check found a **P1 contract defect**. Four authorized detail, audio and administration routes returned sanitized 500 instead of the approved missing-demo 404. The .NET and Express runtimes also differ on two unusual MP3 names, a low-severity parity finding. Shared-volume multi-instance writes remain outside the exercised Local deployment, and the one-writer requirement must be retained until a separately reviewed coordination design exists. Formal phase advancement belongs to the coordinator.

Reviewed on **4 December 2026** by one independent Reviewer. [Approved Phase 4 decision](../phase-04/PHASE_DECISION.md) · [Phase 5 Developer report](DEVELOPER_REPORT.md)

## B. Repository Baseline and Reviewed Scope

| Baseline item | Independent observation |
|---|---|
| Branch and commit | `dev-alper`, `5c235c9333b2f5d893920b14129f9491e372c039` |
| Initial working tree | 36 modified tracked files, 24 untracked paths, zero staged changes. |
| Copied and checked | 346 tracked and non-ignored untracked files, SHA-256 checked after copy. |
| Compared with approved Phase 4 Reviewer input and report | 286 retained hashes, 36 changed paths, 24 additions, zero missing paths. |
| Scope of prior evidence | Prior Phase 3 and Phase 4 Reviewer/Developer artifacts and the original foundation migration files match the prior independent baseline. The Phase 4 coordinator decision is an addition to that baseline. |

The 36 changed paths comprise the contract generator, architecture and generated YAML, auth/body and HTTP composition changes, database configuration/model and snapshot, three adapted existing test files, and the affected frontend, Inspector, localization and portal pages. The additions are the Phase 4 decision, seven submitted Phase 5 documents, two files for the new queue migration, five media/trace implementation modules, a body-handling marker, seven new test or browser harness paths, and the optional digest illustration adapter. The actual test copy included all additions. Section X records preservation after publication. [Architecture](../../ARCHITECTURE.md) · [API contract](../../openapi.yaml)

## C. Developer Claims Verification Matrix

| Developer claim | Status | Independent evidence |
|---|---|---|
| Real streaming MP3 upload, 100,000,000 inclusive and 100,000,001 rejected | **VERIFIED** | Real Docker/Kestrel integration fixture and independent generated stream. HTTP 201 and 413. |
| SHA-256 incremental, private file and persistent metadata | **VERIFIED** | Independent full-byte stream comparison, authorized audio, raw binary digest and private file SHA-256. |
| Artist-filtered data and owner/admin access | **VERIFIED** | Existing real-MySQL contract plus dedicated guest, two artists and admin contexts. Foreign and unknown reads were equivalent. |
| Private audio HTTP 200/206/416/HEAD | **VERIFIED** | Byte comparisons, matching length/range headers, missing-blob error, OPTIONS, unsupported ranges and methods. |
| Administrator review, literal search and concurrency | **VERIFIED** | Two independent admin sessions, revision 1 to 3, UTF-8 values and UTC responses. |
| Durable restart and failed upload cleanup | **VERIFIED** | Fresh scoped service restart, staged permission and disconnect faults, transient trace loss and old orphan cleanup. Database save failure tested with a controlled EF interceptor against real MySQL. |
| One writer per volume and atomic local rename | **PARTIALLY VERIFIED** | The isolated Compose topology had one app writer and both directories inside its media volume. Lease is process-local. A shared production volume and abrupt disk loss are outside the Local execution. |
| Authorized session-bound projection and retention limits | **VERIFIED** | Real same-principal second-session denial, cross-role denial, restart loss and live per-session eviction. Fake-time unit checks cover exact five minutes and process-wide capacity. |
| Two Inspector scenarios and replay silence | **VERIFIED** | Actual Chrome/backend outcomes, server event shape, controlled hash failure, replay with no API mutation or trace fetch and privacy purge. |
| Numeric crypto teaching fixtures | **VERIFIED** | Reference SHA-256 compressor and native crypto, independent avalanche digests/XOR and DOM evidence. |
| Turkish and supplementary Unicode on .NET/MySQL | **VERIFIED** | HTTP, SQL UTF-8 hex and response values matched, including dotted capital İ. |
| Shared API parity | **PARTIALLY VERIFIED** | Frozen generated OpenAPI, original shared contract regressions, portable auth and private media headers passed. Two MP3 filename boundary cases differ between runtimes. |
| Unknown or malformed demo IDs use the approved missing response | **CONTRADICTED** | Valid absent UUIDs returned 404. Four authorized routes returned 500 for a malformed ID. See W. |
| Blocked decoration leaves essential navigation and forms available | **VERIFIED** | Controlled Chrome blockage in separate artist and administrator contexts, real sign-in, save and logout. |
| Phase 3 and Phase 4 regressions | **VERIFIED** | 42/42 inherited real-MySQL cases with fresh app rate state, 44 Chrome cases across four separate suites, and all 19 signed-in outage observations. |

## D. Independent Build and Dependency Verification

I built the complete working-tree snapshot with the digest-pinned Linux amd64 SDK and runtime, using `--no-cache`. The Dockerfile ran locked restore for all three projects, Release build with zero warnings and zero errors, and Release publish. Docker Engine was 29.8.0 and Compose 5.5.1. The tested version set was SDK 10.0.404, ASP.NET Core/.NET runtime and EF/Identity 10.0.15, Oracle EF provider 10.0.12, Connector/NET 26.10.0 and MySQL 8.4.13.

Windows Node 24.21.0 and npm 11.19.0 installed 78 locked packages. The actual direct dependencies were Playwright 1.64.1, Express 5.3.0, multer 2.5.0 and TypeScript 7.0.2. TypeScript emitted no diagnostics. The OpenAPI generator reproduced the checked-in bytes exactly in the isolated copy. Build output and app volumes were distinct from user data. [Pinned Docker stages](../../../Dockerfile) · [Central package versions](../../../Directory.Packages.props) · [Execution details](#v-independent-test-execution-matrix)

## E. MySQL Schema and Migration Review

The reviewer started with a fresh MySQL 8.4.13 database and independently repeated migration. The real history contains exactly `20261201191241_InitialFoundation` and `20261204090000_DemoReviewQueue`, both using EF 10.0.15. The real-MySQL inherited suite checked model drift and pending migrations. The new migration adds an index over Status, CreatedAt and Id. The original migration remains byte-identical.

The actual catalog confirmed the owner foreign key to AspNetUsers, `binary(32)` SHA-256 and session digests, ASCII binary UUIDs, unique opaque storage keys, a bigint revision, UTC-compatible `datetime(6)` columns, the review queue index, and the existing title-sort key with 768-byte prefix plus full UUID. The normalized email retains its existing binary-collated 512-unit column. The app user had schema-scoped SELECT/INSERT/UPDATE/DELETE and the inherited DDL negative probe passed. The migration user additionally held the expected schema-scoped DDL privileges. The grants were inspected without exposing their credentials. [Queue migration](../../../src/Afterform.Web/Data/Migrations/20261204090000_DemoReviewQueue.cs) · [Model mapping](../../../src/Afterform.Web/Data/PortalDbContext.cs) · [MySQL drift and privilege test](../../../tests/Afterform.IntegrationTests/MySqlTests.cs#L181)

## F. MP3 Upload Validation and Exact Size Boundaries

The root auth middleware resolves any live session and checks CSRF before the upload handler. Endpoint metadata skips generic JSON handling for this protected path. The artist endpoint filter runs before `MediaUpload.Receive` first reads a multipart section. Independent and repository HTTP checks returned 401 for a guest, 403 for an administrator on the artist upload route, 400 for missing/empty media and incomplete multipart, and 415 for nonaudio bytes or an incompatible extension. An advisory octet-stream MIME type with an approved MP3 prefix succeeded. A client-supplied owner field did not set ownership. The session’s authoritatively resolved identity supplied the stored owner. Source inspection confirmed bounded fields/sections, sanitized basename and separate UUID storage key. The approved format gate checks the existing ID3 or Layer III signature. Full frame decoding is outside that gate.

| Independently generated file | Actual outcome |
|---|---|
| 100,000,000 bytes, 100,000,435 bytes including framing | HTTP 201. DTO and SQL agree on the file size. |
| 100,000,001 bytes | HTTP 413 `upload.too_large`. Authorized list count was unchanged. |

The endpoint also sets a separate 101,000,000-byte Kestrel transport limit. The large valid request demonstrated that normal multipart framing does not count against the file limit. The handler hashes and writes 64-KiB chunks. During the maximum upload, an informal Linux app RSS sample moved from 181,372 to 184,348 KiB at midpoint. The rejected run moved from 188,616 to 193,336 KiB at midpoint. These samples support source-level boundedness for one staged upload. They are not peak measurements or a concurrency benchmark. [Upload reader](../../../src/Afterform.Web/Demos/MediaUpload.cs) · [Authorization routes](../../../src/Afterform.Web/Demos/DemoHttp.cs#L24) · [Approved upload contract](../phase-01/API_CONTRACT_DECISIONS.md)

## G. Streaming SHA-256 Correctness

An independent Node generator supplied a deterministic stream with a valid signature and 100,000,000 bytes. I computed its incremental reference SHA-256, streamed the authorized audio body back and hashed it, independently read the private final file through the test container’s SHA-256 tool, and compared the MySQL value and public DTO. All four storage/return readings matched the remote-independent reference. The same comparison was repeated for a small independently constructed fixture, including exact authorized range bytes. No raw fixture file hash or private path is required to reproduce the conclusion. [Incremental hash and stage write](../../../src/Afterform.Web/Demos/MediaUpload.cs#L59) · [Audio stream](../../../src/Afterform.Web/Demos/MediaAudio.cs)

## H. Private Storage and Crash Consistency

| Recovery boundary | Independently executed evidence |
|---|---|
| Staging opens unsuccessfully | Ownership-checked durability runner temporarily made only its staging directory unwritable. Upload returned sanitized 500, with no visible row. Permissions were restored. |
| Truncated multipart | Actual HTTP returned 400, with no visible row and empty staging. |
| Client disconnect | A real stream was observed in staging before the reviewer-owned socket disconnected. Staging emptied and no demo appeared. |
| Metadata save interrupted before commit | In-process integration used an EF save interceptor, real MySQL and a private scratch volume. No row or trace existed. The moved file remained an orphan until reconciliation found no row. |
| Active lease and abandoned stage | An older test stage with a live lease was preserved, then cleaned after release. Startup also removed an independent old stage and final orphan. |
| Completed upload/restart | After app and MySQL restart, the issued valid session still read its committed record and identical audio bytes. The prior transient trace was gone. |

The implementation flushes and disposes the staged stream, atomically renames within the media volume, then commits the row. A database acknowledgement can be ambiguous, so the final file is retained until reconciliation can use the durable SQL state. There is a crash window between rename and database commit. The observed recovery handles an orphan in that window, while keeping files referenced by committed rows. The tests exercise application and database restarts and an injected pre-commit failure. They do not establish machine power-loss persistence or recovery from loss of the underlying filesystem. [Reconciliation](../../../src/Afterform.Web/Demos/MediaReconciliation.cs) · [EF fault fixture](../../../tests/Afterform.IntegrationTests/MediaFailureTests.cs) · [Real durability test](../../../tests/contract/dotnet-media-durability.mjs)

## I. Single-Writer Assumption and Reconciliation Risks

The Local Compose configuration supplies one app service, one distinct media volume and a fixed loopback binding. The reviewer verified that topology. The app keeps an in-process active-key registry through the SQL write. The initial and hourly reconciliation sweeps check the one-hour last-write cutoff, canonical UUID names, stage suffix and reparse-point exclusion. The final-file sweep checks SQL before removing a file. On dependency failure it defers reconciliation rather than treating an unavailable database as an empty one.

The process-local registry has no cross-process lease or filesystem-wide lock. Two active app instances sharing the same private volume could make the second process treat an older active write as an orphan. Local’s supported topology is **one application writer per media volume**, including during replacement or restart. Existing Compose topology and fixed binding constrain the normal one-host setup. The app itself does not enforce a distributed single-writer guarantee. Shared-volume production deployment requires coordinated leases or a different durability design in Phase 6. No concurrent shared-volume destructive test was run. [Reconciliation lease and sweep](../../../src/Afterform.Web/Demos/MediaReconciliation.cs) · [Local durability scope](MEDIA_AND_STORAGE_IMPLEMENTATION.md)

## J. Artist Ownership and Authorization

The artist list begins under an authoritatively resolved current session and scopes both its count and rows to that artist before filtering. SQL count and page share a repeatable-read snapshot. I exercised guest 401, administrator artist-list 403, own access, foreign 404 matching the absent record, empty foreign count, invalid and duplicate page values, and out-of-result pagination. The authorized DTO has four documented file fields and omits the private storage key. Submitted extra owner data had no effect. An independent tie fixture with two identical titles confirmed canonical ascending UUID order. The malformed-ID comparison instead exposed the P1 recorded in W. [Ownership scope and list query](../../../src/Afterform.Web/Demos/DemoHttp.cs#L46) · [Canonical page policy](../phase-01/API_CONTRACT_DECISIONS.md)

## K. Private Audio HTTP Range Verification

| Tested operation | Independent result |
|---|---|
| Guest, foreign artist and unknown demo | Guest returned 401. Foreign and unknown resource reads returned 404. |
| Authorized app user and administrator | Full 200 returned the expected fixture. Both length and body were checked. No ETag or Last-Modified. |
| First byte, final byte, explicit, open-ended and suffix requests | 206, exact selected bytes, correct Content-Length and Content-Range. A range end past EOF was clamped. |
| EOF and zero suffix | Empty 416 with `Content-Range: bytes */total`. |
| Malformed/unsupported unit, multiple ranges and If-Range | Full 200 as the project’s approved fallback. |
| HEAD, OPTIONS and unsupported method | HEAD preserved full length and no body. OPTIONS and authenticated unsupported route/method returned the API fallback without Allow disclosure. |
| Authorized row temporarily missing its own test blob | Sanitized 500. The privately generated reviewer blob was restored in a finally block. |

The authorized audio path set `Cache-Control: private, no-store` and nosniff. The guessed static media path returned 404. The same private stream establishes length and transfers bytes, and is disposed on request exit. Request abort flows through its bounded read and write operations. Row permission is evaluated before opening the path. The approved Local writer governs path changes. There is no user media replacement or deletion route in Phase 5. [Audio handler](../../../src/Afterform.Web/Demos/MediaAudio.cs) · [Approved audio semantics](../phase-01/API_CONTRACT_DECISIONS.md) · [HTTP Range semantics](https://www.rfc-editor.org/rfc/rfc9110.html#name-range-requests)

## L. Administrator Review and Concurrency

I observed guest 401 and artist 403 on the administrator boundary. An administrator could read, search and save. A search for a literal percent/underscore plus the reviewer fixture prefix matched the intended row. Unicode-normalized search included the correct artist name. Oversize review notes were rejected. Two separately logged-in administrator contexts submitted two competing allowed decisions with different notes. Both received 200, and SQL revision advanced from 1 to 3. Their response timestamps were UTC and notes were trimmed. Subsequent blank-note update cleared the note, and no owner was changed. The repository fixture independently checks omitted-note clearing and paired state/note consistency.

The database uses revision as an optimistic concurrency token. On conflict the handler discards the stale entity and reloads before trying again. This preserves the approved last-completed-successful-update workflow. It does not merge notes or assure an exact order for concurrent client submissions. [Admin endpoint](../../../src/Afterform.Web/Demos/DemoHttp.cs#L126) · [Workflow policy](ADMIN_WORKFLOW_IMPLEMENTATION.md)

## M. Upload Trace Authorization and Retention

The actual 201 response optionally issued a projection locator. Four ordered events contain only the permitted source, schema, stage/state, sequence and operation fields, with fileBytes only on stream completion. An independent live response matched that shape and was below 16 KiB. It contained no tested filename, digest, private blob key or owner identifier. Code fixes the server sequence to four events, so it remains below the specified 32-event ceiling. The browser additionally validates source, stage, sequence, operation ID and size. The optional server publish catches faults after durable row commit, and client fetch failure keeps the projection unavailable.

| Request | Independent observation |
|---|---|
| Original live artist session | 200 with no-store and the four allowed events. |
| Same user with another session, different artist or unrelated administrator | Uniform authenticated 404 matching an unknown trace ID. |
| Guest or replay of a revoked authentication ticket | Established unauthenticated 401. A new live session for the original user received the uniform trace 404. |
| Current access changes | Directly changed only a reviewer-created row’s owner to a second reviewer fixture and restored it in a finally block. The original issuer and temporary new owner both got uniform 404 until the original authorization was restored. |
| Restart, expiration and eviction | Actual app restart lost the trace. Six live captures evicted the first for one session. The injected monotonic-clock unit verified last millisecond before five minutes and exact expiration, and the separate unit drove 101 entries to prove process-wide oldest eviction. |

Authentication middleware resolves a current role and credential version. Trace lookup checks original artist and issuing-session digest. The follow-up SQL query rechecks live session, applicable owner, credential version, absolute/idle expiry and current demo visibility before another store lifetime check. The public API provides no demo deletion workflow in this phase. The reviewer checked changing existing resource visibility on a disposable row. The first expired-read boundary is an independently executed fake-clock check, not a five-minute wall-clock soak. [Trace server](../../../src/Afterform.Web/Demos/UploadTraces.cs) · [Trace retention tests](../../../tests/Afterform.UnitTests/UploadTraceTests.cs) · [Approved extension](API_CONTRACT_EXTENSION.md)

## N. Inspector Upload Scenario

Installed Chrome recorded a real 415 with no server commit event, then a real 201. Under the reviewer’s throttled fixture it rendered four genuine multipart progress samples in the first run. Browser transfer total included framing and was larger than the actual server file-byte count. The live four-stage server sequence only appeared after the single authorized projection GET. The browser timeline, server timeline and synthetic exercise maintained distinct labels. No timestamps were compared across clocks. Synthetic Instructor had no runtime events. Restart, step selection, Instructor and closing caused no second upload or trace retrieval. The tested DOM never included the fixture email, password, private identifier, filename or digest. Closing removed the runtime subtree.

The source drops samples beyond 16, with negative unit coverage. A separate controlled failure at the optional renderer after HTTP 201 left one durable row and one POST. The page followed its normal detail navigation after the optional view failed. [XHR wrapper](../../../web/js/core/api.js#L62) · [Upload observer](../../../web/js/pages/portal-upload.js#L99) · [Trace cap and discard](../../../web/js/inspector/timeline.js#L99)

## O. Inspector Local Integrity Scenario

Chrome chose local synthetic files against the real authorized detail reference. The exact file yielded Match, a one-byte change yielded Mismatch, and an injected local digest failure yielded Unavailable without network activity. The existing media browser case held an earlier digest until a newer selection completed. The later mismatch stayed in place after release. Source aborts a superseded FileReader and discards stale native-digest results by generation. Inspector event payload remains categorical and distinct from the normal, authorized comparison widget’s metadata.

Replay sent no request, retrieved no trace and caused no further local file reads in the counted browser check. Closing removed the Inspector timeline without affecting the separate comparison form. The independent browser test compared DOM counts and fixture absence in the Inspector only. [Local FileReader and digest](../../../web/js/components/verify-file.js) · [Browser regression](../../../tests/e2e-dotnet/media.spec.js#L89)

## P. Cryptographic Educational Example Accuracy

An independent trace recomputed UTF-8 `abc`, its padded 512-bit block and 24-bit length encoding, all W/K, Ch, Maj, σ/Σ, T1/T2, register transitions and feed-forward through all 64 rounds. Native SHA-256 matched the final digest. First round T1 and T2 were `54da50e8` and `8909ae5`. The same synthetic Hash Lab example remained separate from server-stream observations and the actual uploaded file.

| Public synthetic avalanche value | Independent value |
|---|---|
| SHA-256 of `abc` | `ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad` |
| SHA-256 of `abb` | `715edf8ba8729420cd4d1ce85ed61954a9f531f8c548df728c407effe839296d` |
| Digest XOR | `cb26c93427735bca8c0c5c3603783b7719f6505b535fa5ee3850819e1a393cc0` |
| Hamming distances | One input bit and 124 of 256 output bits. |

Native reference calculations, shared implementation output, and the displayed Chrome detail values matched. Prior PBKDF2, reset vectors, HMAC-SHA256 and the six Hash Lab digests were rerun. The educational interpretation separates digest equality from attribution or file safety. [Synthetic details](../../../web/js/inspector/detail.js#L183) · [SHA-256 trace](../../../web/js/lab/sha256.js) · [NIST FIPS 180-4](https://nvlpubs.nist.gov/nistpubs/FIPS/NIST.FIPS.180-4.pdf)

## Q. Phase 3 Authentication and Session Regression

The original error/HTTPS/static/routing/auth/CSRF/authorization order remains in place. The additional metadata defers body parsing for upload/review until the endpoint role filter, while the CSRF decision remains before body reads. The original portable corpus returned 21 runner passes for 20 contract fixtures and their parent. The auth-rate suite passed. All 19 real signed-in outage observations matched, including signed-in public and liveness success, readiness 503, bodyless sensitive HEAD behavior, sanitized DB-dependent API errors, CSRF-before-malformed-JSON, original-session continuity and readiness recovery.

The outage runner saw **zero unhandled events, five sanitized errors, no raw fault signature and no fixture secret matches**. The clean inherited MySQL integration rerun passed the authoritative role, login/reset ordering, proof reuse, session revocation and CSRF checks. The initial integration order shared a populated IP budget with media tests and was corrected by an app-only restart. [Middleware](../../../src/Afterform.Web/Program.cs#L81) · [Deferred body check](../../../src/Afterform.Web/Auth/AuthHttp.cs#L38) · [Outage harness](../../../tests/contract/dotnet-auth-outage.mjs)

## R. Phase 4 Inspector Privacy and Mount Regression

The 15-case privacy/accessibility suite passed live 401/409 close, 30-minute expiry, stale callbacks, hidden markup cleanup, synthetic Instructor and replay guards. The 18 mount cases independently passed controlled late-module and failure handling across the auth forms, installed Chrome uncached throttling, IME, keyboard order and disposal. They confirmed stable form/input identity and preserved focus, input values, caret, scrolling and original submissions. The inherited auth browser suite and media hosts used stable sibling layouts. Auth and media events still have separate schema checks. The unchanged renderer fault case also preserved ordinary registration. [Phase 4 decision](../phase-04/PHASE_DECISION.md) · [Mount regression tests](../../../tests/e2e-dotnet/inspector-mount.spec.js) · [Privacy regression tests](../../../tests/e2e-dotnet/inspector-remediation.spec.js)

## S. Frontend Blocked-Module and Logout Regression

Chrome deliberately blocked only the decorative `/js/components/fingerprint.js` request, without changing browser security settings. Separate reviewer artist and admin profiles completed initialization, sign-in and session recognition. The artist uploaded, used the Inspector, read the demo, compared local data and signed out. Admin searched, focused the review form, saved a 200 decision and signed out. Both sessions returned 401 from /me after logout. The optional SVG loader catches import and drawing errors. A separate optional upload renderer fault after successful HTTP 201 preserved one durable submission and normal navigation. [Optional drawing adapter](../../../web/js/components/digest-art.js) · [Actual browser workflow](../../../tests/e2e-dotnet/media.spec.js)

## T. Unicode and HTTP Contract Parity

I sent Turkish dotted capital İ and supplementary Unicode (including emoji and a musical symbol) through the live API. The response title, note and associated artist name matched the original values, and the actual MySQL UTF-8 hex for text fields agreed. A literal wildcard search returned the targeted result, and Turkish numeric title sorting and equal-title UUID ordering passed. Connector/NET’s current `CharacterSet=utf8mb4` configuration matches the observed transport. The full checked-in OpenAPI regenerated byte-for-byte and the Node contract coverage retained all shared operations. API and health no-store, private media cache headers, session handling and original auth trace separation passed.

Two low-volume filename edge inputs exposed Express/.NET differences. Both accepted the ordinary ASCII and the Unicode name, preserving their displayed strings. ASP.NET Core accepted a basename consisting only of `.mp3` and a 256-unit basename ending in `.mp3`, capping the second display name at 255 units. Express rejected both with 415. The handler difference is suffix checking before display truncation versus extension extraction from the capped basename. W tracks this as a parity issue separate from format authorization or path safety.

Malformed demo IDs reproduced HTTP 500 in four authorized route shapes where the opaque-ID contract calls for `demo.not_found` 404. A well-formed absent UUID returned 404 on the same routes. W records the blocking defect. [Connector configuration](../../../src/Afterform.Web/Data/DatabaseConnection.cs#L37) · [Connector/NET connection options](https://dev.mysql.com/doc/connector-net/en/connector-net-8-0-connection-options.html) · [Canonical media API](../phase-01/API_CONTRACT_DECISIONS.md)

## U. Developer Failure Remediation Assessment

| Developer’s reported earlier failure | Independent disposition |
|---|---|
| Old host fallback and one-migration expectations | **Remediated.** The fallback test still checks unknown HTTP operations. Migration coverage now asserts both exact IDs, no pending migration and EF model consistency, and preserves the DDL privilege probe. |
| Turkish İ changed to `?` | **Remediated.** The final server and actual MySQL preserved exact Turkish and supplementary Unicode, including stored byte parity. |
| Auth and health response headers did not match prior behavior | **Remediated.** Real portable/auth/browser and outage evidence confirmed API/health no-store, while authorized audio retained private, no-store. |
| Upload disconnect and durability previously lacked live evidence | **Remediated for the tested Local scope.** Actual socket close happened after a staging file was observed, and cleanup, restart persistence, transient projection loss and age-gated reconciliation passed. |

These dispositions reflect current-code execution and independently inspected source. The Developer’s initial failed logs are historical evidence. The reviewer’s own initially shared rate-limit state and the auxiliary browser harness correction are recorded in V. [Developer evidence](TEST_EVIDENCE.md) · [Updated host tests](../../../tests/Afterform.IntegrationTests/HostTests.cs) · [Updated migration assertions](../../../tests/Afterform.IntegrationTests/MySqlTests.cs#L181)

## V. Independent Test Execution Matrix

The test-owned project was `afterform-p3-remp41c360271` at `127.0.0.1:5283`, with outside-checkout IPAM and fresh MySQL, media, keys, local recovery and secrets. In this table `@compose` denotes `-f <reviewer-snapshot>/compose.yaml -f <reviewer-ipam.yaml> -p afterform-p3-remp41c360271`. `PW` denotes `npx.cmd --no-install playwright test -c playwright.dotnet.config.js`. Exact output destinations are under reviewer scratch. No screenshots, traces or videos were enabled for credential-bearing flows. The paired Express checks ran separate Windows mock servers and fixture storage.

| Executed command | Environment | Exit | Pass / fail / skip | Evidence and limitations |
|---|---|---:|---|---|
| `docker compose @compose config --quiet` | Docker Compose | 0 | — | Fresh project configuration preflight. |
| `docker compose --progress plain @compose --profile verification build --no-cache app verify` | Linux amd64, pinned SDK/runtime | 0 | — | Locked restore, Release compile and publish. `build.log`. |
| `docker compose @compose up -d --no-build --wait --wait-timeout 100 app` | Fresh actual MySQL | 0 | — | Applied both migrations and app ready. `start.log`. |
| `docker compose @compose run --rm --no-deps migrate` | Actual MySQL | 0 | — | No migrations reapplied. `migrate.log`. |
| `docker run --rm --network none "$project-verify:phase3" list Afterform.slnx package --include-transitive --no-restore` | Pinned SDK | 0 | — | Resolved dependencies in `dotnet-package.log`. |
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache <prior reviewer package cache> --prefer-offline` | Windows Node 24.21/npm 11.19 | 0 | — | Installed 78 locked packages in scratch. `npm.log`. |
| `npm.cmd ls --depth=0` and `node dev-mock/openapi.mjs` | Windows Node | 0 | — | Dependency listing; exact OpenAPI bytes. |
| `npm.cmd run check` | Windows TypeScript | 0 | — | Clean. `ts.log`. |
| `npm.cmd test` | Windows Node/Express | 0 | 230 / 0 / 0 | `node.log`. |
| `npm.cmd run e2e -- --trace off --output "$root/express-results"` | Installed Chrome against Express | 0 | 13 / 0 / 0 | `express.log`. |
| `docker run --rm --network none "$project-verify:phase3" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | Pinned Linux SDK | 0 | 40 / 0 / 0 | `dotnet-unit.log`. |
| `docker compose @compose --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter 'FullyQualifiedName~MediaHttpTests\|FullyQualifiedName~MediaFailureTests'` | Linux, actual MySQL and HTTP | 0 | 3 / 0 / 0 | Media boundary, role/trace, and EF failure. `mysql-media.log`. |
| `docker compose @compose --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter 'FullyQualifiedName!~MediaHttpTests&FullyQualifiedName!~MediaFailureTests'` | Same host, first baseline attempt | 1 | 39 / 3 / 0 | Three auth checks observed 429 after the prior media run used the same app/IP budget. `mysql-baseline.log`. |
| Same inherited command after scoped app-only restart | Fresh reviewer app process, same independent MySQL | 0 | 42 / 0 / 0 | Removed test-order rate interference; same unmodified tests. `mysql-baseline-rerun.log`. |
| `PW media.spec.js --output "$root/media-chrome-results"` | Chrome 158.0.8127.89, actual ASP.NET Core | 0 | 2 / 0 / 0 | `media-chrome.log`. |
| `PW auth.spec.js inspector.spec.js --output "$root/auth-chrome-results"` | Installed .NET Chrome | 0 | 9 / 0 / 0 | `auth-chrome.log`. |
| `PW inspector-remediation.spec.js --output "$root/privacy-chrome-results"` | Installed .NET Chrome | 0 | 15 / 0 / 0 | `privacy-chrome.log`. |
| `PW inspector-mount.spec.js --output "$root/mount-chrome-results"` | Installed .NET Chrome | 0 | 18 / 0 / 0 | `mount-chrome.log`. |
| `node --test tests/contract/dotnet-auth-cases.mjs` | Windows Node, live .NET | 0 | 21 / 0 / 0 | 20 portable HTTP cases plus the parent. `dotnet-auth-cases.log`. |
| `node --test tests/contract/dotnet-auth-rates.mjs` | Windows Node, fresh reviewer app rate state | 0 | 1 / 0 / 0 | `dotnet-auth-rates.log`. |
| `node --test tests/contract/dotnet-auth-outage.mjs` | Real MySQL stop/start, signed-in HTTP | 0 | 1 / 0 / 0 | 19 HTTP observations. `dotnet-auth-outage.log`. |
| `node --test tests/contract/dotnet-media-durability.mjs` | Real MySQL/app restart, review-owned volume | 0 | 1 / 0 / 0 | Actual staging, disconnect, restart, orphan cleanup. `dotnet-media-durability.log`. |
| `node reviewer-media-http.mjs` | Windows Node, actual .NET/MySQL, reviewer scratch | 0 | — | Stream boundary, byte comparisons, authorization, Unicode, ranges, admin concurrency and trace capacity. `review-http.log`. |
| `node reviewer-media-browser.mjs` and `node reviewer-media-browser-local-replay.mjs` | Chrome, reviewer scratch | 0 each | — | Media, projection, comparison, avalanche DOM, read counts and separate role-based blocked-module checks. `review-browser.log` and `review-browser-replay.log`. |
| `node reviewer-upload-ui-fault.mjs` initial and corrected harness | Chrome, real receipt and durable row | 1, then 0 | — | Initial harness tried to read a response body after successful navigation. Corrected harness observed the optional render fault, normal redirect, one POST and one row. `review-ui-fault.log` and `review-ui-fault-rerun.log`. |
| `node reviewer-filename-parity.mjs` | Actual .NET and disposable Express | 0 | — | Recorded ordinary and boundary filename differences. `review-filename.log`. |
| `node reviewer-ownership.mjs` | Reviewer-owned .NET | 1 | — | Exact contract check expected 404 and observed 500 for malformed ID. `review-ownership.log`. |
| `node reviewer-ownership-after-id-finding.mjs`, then `node reviewer-ownership-verification.mjs` | Reviewer-owned app and MySQL | 1, then 0 | — | The first SQL fixture match returned zero rows. The corrected scratch filter used UTF-8/hex, successfully scoped the ownership change and restored it. `review-ownership-after-id.log` and `review-ownership-verification.log`. |
| `node reviewer-malformed-id.mjs` | Actual authorized .NET routes, reviewer scratch | 0, expected detector | — | All four returned 500 for malformed ID and 404 for an unknown UUID. Four class-only FormatException records. `review-malformed-id.log`. |
| `node reviewer-vectors.mjs`, `node reviewer-reset-vectors.mjs`, and independent native avalanche script | Windows Node | 0 each | — | Independent crypto and 15 negative event-envelope cases. |
| `git diff --check` | Original worktree | 0 | — | Whitespace checked with source hashes unchanged. |

The 45 passing integration cases are the two disjoint media and inherited cohorts on successful runs. The 44 ASP.NET Core Chrome cases are four distinct suite runs. Supplemental scripts, overlap, repetitions and synthetic checks are not counted as additional suite totals. Test artifacts are kept in `C:/Users/Windows11/AppData/Local/Temp/afterform-p5-review-1c360271`.

## W. Security Findings and Risk Register

| Severity | Finding and independently reproduced evidence | Impact and recommendation | Blocks Phase 6 |
|---|---|---|---|
| **P1 — High** | An authenticated caller’s ordinary malformed/typo demo ID returns sanitized **HTTP 500 `server.error`** instead of **404 `demo.not_found`**. This reproduced on shared detail, private audio, admin detail and a valid admin PATCH. A canonical absent UUID returned 404 on the same routes. [Detail and review handlers](../../../src/Afterform.Web/Demos/DemoHttp.cs) · [Audio handler](../../../src/Afterform.Web/Demos/MediaAudio.cs) · [EF UUID mapping](../../../src/Afterform.Web/Data/PortalDbContext.cs#L137) | The handlers pass unvalidated route strings into a mapped UUID comparison. The converter calls `Guid.ParseExact` and a format failure reaches the 500 boundary. This turns stale or mistyped bookmarks and invalid resource identifiers into server faults and violates the contracted missing-resource response. Validate or normalize the opaque ID in the shared authorized route boundary before EF, return the existing 404 envelope for invalid/missing/unowned IDs, and add real HTTP regression coverage for reads, audio and admin updates. Retain the existing role and CSRF precedence. | **Yes** |
| P3 — Low | The in-process parity test reproduced ASP.NET Core 201 versus Express 415 for an MP3 dot-basename and a 256-unit basename whose extension is truncated from the displayed form. [ASP.NET Core filename validation](../../../src/Afterform.Web/Demos/MediaUpload.cs#L48) · [Mock filename validation](../../../dev-mock/routes/demos.mjs#L171) | The same valid prefix receives inconsistent classification at name edges. Define a single rule for extension recognition and apply the display cap separately. No storage-path or permission effect was observed. | No |
| Deployment boundary | Local assumes a single application writer per private volume. Active leases are process-local. | Keep the tested topology. Phase 6 must supply cross-instance coordination or equivalent isolated storage before supporting multiple writers or a moving volume. | No within approved Local scope |

The malformed-ID responses exposed the generic public envelope. The sanitized diagnostic recorded FormatException for all four responses. The execution establishes a correctness and error-boundary defect. No credential or internal message disclosure was observed on those responses.

## X. Data Preservation and Verification Isolation

The checkout was read-only apart from this report. I compared all 346 starting hashes again after publication, including existing Developer/Reviewer reports, test sources, code, migration files and the existing phase decisions. Branch, HEAD and index remained unchanged. The command output and synthetic data were held outside the working tree. Existing Docker container IDs and volume names were present after testing. All faults, ownership tests, private storage rename/restore, restarts and outage operations were scoped to the reviewer’s uniquely named fixtures. No user database, secret or Docker project was reused or removed. No coordinator phase decision was created.

## Y. Deferred Work and Phase 6 Scope

The approved Local verification scope covers one application writer, configured private storage, loopback HTTP, test-owned MySQL and Local recovery. Production TLS, external recovery, credential/key custody, shared admission/throttling, multi-instance storage and operational monitoring remain phase work for a separate decision. Physical filesystem or machine failure and production-scale resource saturation were not tested. The contract-ID defect in W belongs to Phase 5 and requires remediation and re-review first. [Phase 6 readiness notes](PHASE_6_READINESS.md)

## Z. Final Independent Reviewer Verdict

The build, normal media lifecycle, browser and authentication regressions passed. A separate independent, legitimate malformed-route check demonstrated a blocking contract defect across four resource routes. Resolve the pre-EF ID validation and repeat those contract cases before advancing. This is the reviewer’s recommendation. Formal Phase 5 acceptance belongs to the coordinator.

**CHANGES REQUIRED — PHASE 5 NOT READY**
