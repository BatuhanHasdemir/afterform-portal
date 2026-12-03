# AFTER/FORM — PHASE 3 AUTHENTICATION & SECURITY IMPLEMENTATION REPORT

## A. Executive Summary

Phase 3 implements the seven approved authentication operations on the ASP.NET Core 10 and MySQL foundation. The existing browser can register an artist, sign in, sign out, request local recovery and replace the password. MySQL holds the authoritative session and recovery state. The application uses Identity V3 PBKDF2-HMAC-SHA512 for passwords and a separate session-bound HMAC-SHA256 protocol for CSRF. The final verification project passed 21 .NET unit tests, 38 real MySQL and HTTP integration tests, 20 of 20 applicable portable contract requests, one dedicated rate test and two Chrome scenarios against ASP.NET Core. The Express regression baseline and TypeScript checks passed independently.

The phase is ready for independent review. External recovery delivery and production key-ring and TLS operations remain deployment work. Live Security Inspector, presentation mode, MP3 and administrator business APIs remain in their assigned phases.

## B. Repository Baseline and Scope

Work took place on local `main` tracking `origin/main`, at HEAD `763da4424e3419d118454d1d319cb22d536baa81`. The starting tree had 14 tracked unstaged modifications, 61 untracked paths and an empty index. It included the independent Phase 2 Reviewer report. The final tree has 14 tracked unstaged modifications and 85 untracked paths, with the same HEAD and empty index. There were 24 Phase 3 additions, including the missing Phase 2 coordinator decision. Ten inherited paths changed within scope. The other 259 of the 269 inherited files kept their SHA-256 hashes, including the static frontend, Express, Lab, approved project documents and Phase 2 migration artifacts.

The isolated verification copy enumerated tracked and unignored untracked paths with `git ls-files -z --cached --others --exclude-standard`, copied working-tree bytes and verified each by SHA-256. The build manifest recorded 287 inputs. The final portable and Chrome scripts were checked and run with their later changes from the separate isolated Node copy. Application and .NET test inputs matched the Docker build manifest. Git history, staging, original credentials and previously existing project databases and volumes were preserved.

## C. Phase 2 Decisions and Findings Addressed

The independent review and the coordinator's supplied approval authorized Phase 3. The expected decision file was absent at entry and was recorded using the supplied text. The older reports were preserved. Phase 3 retained the same migration and exact package pins. The verified database still reports the 768-byte title index prefix, the full UUID tie-break column and ASCII binary UUID mapping. Readiness checks connectivity and history. Direct catalog inspection established the physical details independently.

The Phase 2 findings carried into Phase 3 concerned the login/reset race, independent CSRF key provisioning, authenticated pair age, strict JSON encoding and accurate application claims. Phase 3 implements the common lock, signed pair creation and expiry, a private versioned key mount and the strict UTF-8 parsing boundary. [Coordinator decision](../phase-02/PHASE_DECISION.md) · [Independent Phase 2 report](../phase-02/REVIEWER_REPORT.md)

## D. ASP.NET Core Identity Implementation

Identity Core, EF stores and the existing `PortalUser` and role tables supply user management. The application assigns exactly the artist role on registration. The Administrator and Artist authorization policies are available to future role-protected endpoints. Session validation refreshes the current Identity principal, represents the role in the same public user shape as the mock, and rejects contradictory or missing application roles. The integration test exercised an artist, an ambiguous assigned state and a valid administrator. Browser verification confirmed that an artist opening the admin shell sees the existing no-access view.

The normalized address serves as both email and username. Case, trim and UTF-16 length are checked with the approved semantics. The 512-character MySQL columns, full normalized email and username unique indexes, binary no-pad comparison, and ICU contextual lowercase remain in place. A large dotted-I Unicode fixture and a concurrent case variant produced exactly one account and one artist membership in real MySQL.

## E. PBKDF2 and Password Verification

`PasswordRecords` delegates to the framework Identity V3 hasher. It checks the 61-byte serialized layout, V3 format marker, HMAC-SHA512 PRF, allowed iteration count, 16-byte salt and 32-byte derived key before calling the bounded verifier. The default accepts 220,000 iterations only. The process warms a randomly generated dummy record at startup. Unknown or malformed credentials do bounded dummy password work. Passwords retain whitespace and Unicode content.

Unit tests decoded the stored record, compared the subkey with an independent invocation of the platform PBKDF2 primitive, verified independent salts and correct and incorrect passwords, rejected malformed and oversized records and bounded hostile work-factor values. An explicit test profile verified the permitted upgrade path and the default profile's rejection of unapproved factors. The login path can substitute an upgraded hash only under the verified credential version and after rechecking the current hash. [Identity V3 source](https://raw.githubusercontent.com/dotnet/aspnetcore/v10.0.15/src/Identity/Extensions.Core/src/PasswordHasher.cs) · [Auth implementation](AUTH_IMPLEMENTATION.md)

## F. Registration and Login

Registration validates the approved display name, email and password, then creates the account and artist role in one transaction. The 201 response has an empty JSON object and leaves the browser signed out. Under concurrent registration, the unique store admits one record. Identity-level conflicts and duplicate-key errors map to the deliberate 409 `auth.email_taken` contract. The Chrome scenario registered a fresh synthetic artist and reached sign-in.

Login validates the login input, checks the socket-IP and account limits, verifies the password and rechecks the credential version under the row lock before creating a session. Unknown and known invalid credentials returned the same 401 envelope and no retry header. Both keys returned 429 and `Retry-After` 900 on the fifth failure. The eleventh request exceeded the shared socket-IP window even when the test varied `X-Forwarded-For`. Four local failure samples per group had min/median/max elapsed times of 137/177/214 ms for known and 125/150/174 ms for unknown accounts. These small local samples describe the observed request timing, with no claim of whole-request timing equivalence.

## G. Session Issuance, Expiry and Revocation

The HttpOnly nonpersistent cookie contains a Data Protection-protected 32-byte locator. MySQL stores its SHA-256 digest with the user and credential version. Session validation requires a live row, matching version, an eight-hour idle expiry and a 24-hour absolute limit. Login invalidates the caller's previous session. Logout revokes the active locator. Reset revokes all that account's sessions. The session cookie is SameSite=Lax. HTTPS uses the `__Host-` name plus Secure, HttpOnly, Path=/ and no Domain.

The HTTP suite verified anonymous and authenticated `/api/me`, old cookie rejection, two independent sessions, role changes and session revocation. The MySQL expiry test exercised exact idle, absolute and recovery expiry boundaries. Chrome exercised the same live session and signed cookie pair across both app and MySQL container restarts, then proved the second browser's session was revoked by reset. [Session security](SESSION_AND_CSRF_SECURITY.md)

## H. Password Recovery and Transactional Reset

Forgot-password returns a bodyless 202 after admitting bounded asynchronous work for valid addresses. Account lookup and one-hour recovery proof creation happen in the worker. MySQL stores the SHA-256 digest of the canonical decoded 32-byte proof, expiry, issued credential version and consumption state. A Local-only private volume receives synthetic demonstration messages. The reset link uses the configured loopback origin. The reset page removes the query immediately after reading it. The production startup probe rejected configuration that attempted to enable the Local sink outside Local.

Under a common user lock, reset revalidates the proof, replaces the password and stamps, increments the credential version, consumes the proof, invalidates other proofs and deletes existing sessions. The public contract returns the same error code for missing, wrong-account, expired, consumed or otherwise invalid proofs of the same shape. Success is bodyless 204. The browser independently requested, received and used a Local recovery link and then signed in with the replacement password. [Recovery and concurrency](RECOVERY_AND_CONCURRENCY.md)

## I. Concurrent Login/Reset Verification

- **Reset commits first.** A barrier held the tested login operation after verification of the old password. Reset committed on another MySQL context. The resumed issuance rejected the stale snapshot, wrote no session and left the new credential active. The HTTP adapter maps this issuance result to the same generic 401 envelope used for failed login.
- **Login commits first.** The test held delivery of the locator after session creation committed. Reset committed and the later-delivered locator failed live session validation. The consumed token stayed marked, and the second outstanding recovery proof was invalidated.
- **Failure and duplicate operations.** Tests paused simultaneous registration and reset callers. One registration and one reset consumption succeeded respectively. Separate intercepted SQL failures at the password update and the token consumption write each rolled back the prior password, credential version, original proof and session state. The undamaged proof could still be used after either injected failure.

Both critical orderings use real MySQL with independent contexts and explicit barriers at the service boundaries. HTTP tests separately cover the endpoint envelopes, and Chrome covers delivered cookie rejection after successful reset. [Concurrency tests](../../../tests/Afterform.IntegrationTests/AuthStateTests.cs) · [HTTP tests](../../../tests/Afterform.IntegrationTests/AuthHttpTests.cs)

## J. Live HMAC-SHA256 CSRF Implementation

`CsrfProtection` uses the platform's HMAC-SHA256 with a dedicated independently generated key. Its signed domains cover the cookie pair and header token. Their canonical inputs include version, key ID, authenticated pair creation and expiry, nonce, scope and the live session digest when authenticated. The cookie uses SameSite=Strict and HttpOnly, plus Secure and a `__Host-` name on HTTPS. A missing, malformed, expired or cross-session pair returns 400 `csrf.invalid` before JSON. Login, logout and password reset rotate the browser's pair. Existing frontend retries remain same-origin.

Tests checked an independently reconstructed MAC, invalid encodings, authenticated age, exact expiry, future/tampered timestamps, guest versus user scope, missing token or pair, a different session for the same user, stable pairs across tabs, authentication transitions and old-key retirement. The browser retained the pair across app and database restart with unchanged keys. Unit verification exercised current/previous-key acceptance and withdrawal. Planned operational rollover retains one previous key for at most the maximum token age. [Session and CSRF protocol](SESSION_AND_CSRF_SECURITY.md)

## K. Authentication and HTTP Contract Parity

The protocol retains the contract's case-sensitive JSON field names, bodyless results, no-store headers, common error envelopes and HEAD/OPTIONS behavior. The .NET parser uses a strict UTF-8 policy, rejects UTF-16LE and rejects escaped unpaired surrogate units. The latter difference from Express was specified for the target. Valid CSRF precedes JSON read, malformed JSON with valid CSRF yields `validation.failed`, and a forged mutation with malformed JSON yields `csrf.invalid`. The 20 portable requests concern the deployed authentication surface. The other 24 portable requests exercise Phase 5 demo, admin and media endpoints. [Contract verification](AUTH_CONTRACT_VERIFICATION.md)

## L. Frontend Integration and Chrome E2E

The existing pages and same-origin frontend API client worked on the .NET backend from the new browser scenario. Chrome verified registration, post-registration guest state, authenticated navigation, artist access denial at the administrator page, logout, isolated local recovery, replacement-password sign-in and old browser-session rejection. A separate Chrome scenario compared six digest outputs from the existing Hash Lab page against Node crypto. Trace, video and screenshots were disabled for the suite using recovery proofs. Existing Express Chrome tests ran separately with the original Express runner. [Browser suite](../../../tests/e2e-dotnet/auth.spec.js)

## M. MySQL and Docker Verification

The source built and published on Linux amd64 with SDK 10.0.404, runtime/EF/Identity 10.0.15, Oracle EF provider 10.0.12, MySql.Data 26.10.0, Engine 29.8.0 and Compose 5.5.1. The locked restore actually restored all three projects in the clean input copy, and the Release build reported zero warnings and errors. The final app image was `sha256:11dd86f0f7f23e05dc060c9f4342f7936835efc72b72f1bf0a8b65376ddd4ac3`.

The disposable project `afterform-p3-2046219e` started a fresh MySQL 8.4.13 database, applied `20261201191241_InitialFoundation` and became ready. Repeat migration said the database was up to date with the same single migration ID. An authenticated catalog probe returned `CHAR(36) ascii_bin` for the Identity UUID, the `TitleSortKey` prefix of 768 with full `Id` coverage, and `BINARY(32)` for both session and recovery digests. Runtime privileges remained restricted and the Phase 2 real MySQL integration checks remained in the suite. The pinned EF tool found no pending model changes.

App UID 1654 ran on the private database network and published HTTP to `127.0.0.1:5213` only. MySQL had no host port bindings. The app mounted its DML and CSRF credentials read-only and separate named media, key and private recovery volumes. The migration service exited 0 and kept its separate database credential. The final stack was left healthy on loopback. The provisional Phase 3 and HTTPS proof containers were stopped with volumes preserved. Earlier Phase 2 and unrelated projects were left in place.

## N. Security and Privacy Assessment

The actual Local HTTPS probe returned 201/200/200 for register, login and session lookup. Both HTTPS cookies had the correct prefix, Secure and HttpOnly, Path=/, no Domain, and their expected SameSite settings. The probe used an isolated self-signed certificate with a scoped test client trust override. It verified transport cookie behavior. External certificate veracity and MySQL server trust remain production concerns.

The HTTPS audit found no sampled password, address, cookie values or CSRF token in app logs. A separate browser recovery audit checked three private fixture messages and found zero matching raw proofs or links in the app logs. No development outbox/reset HTTP route was exposed. The credential and recovery payloads remain outside static files and shared logs. Recovery and password test errors were checked by coded status without collecting raw secrets.

## O. Tests Executed and Results

All listed success rows are observed command results. Windows tests used Windows 11 x64, PowerShell 7.6.9, Node 24.21.0, npm 11.19.0 and installed Chrome. `TEMP` and `TMP` for Playwright pointed to a standalone scratch directory outside the runner output. The Express runner used free port 3200, and the .NET browser runner used the actual disposable ASP.NET Core host on 5213.

| Command | Environment | Exit | Passed / failed / skipped | Evidence |
|---|---|---|---|---|
| `docker compose --progress plain -p afterform-p3-2046219e --profile verification build app verify` | Verified source copy, Linux amd64 Docker | 0 | Build | Docker ran locked restore, Release build and publish. Zero warnings and errors. |
| `docker compose -p afterform-p3-2046219e config --quiet` | Linux-backed Compose on Windows | 0 | Configuration | Scoped Compose configuration accepted. |
| `docker compose -p afterform-p3-2046219e up -d --no-build --wait --wait-timeout 60 app` | Fresh MySQL 8.4.13 | 0 | Startup | DB ready, migrator exited 0 and app healthy. |
| `docker compose -p afterform-p3-2046219e run --rm --no-deps migrate` | Same real MySQL | 0 | Migration | Existing migration reapplied no changes. |
| `docker run --rm --entrypoint sh -v "${manifestDirectory}:/source/.config:ro" afterform-p3-2046219e-verify:phase3 -c 'dotnet tool restore && dotnet ef migrations has-pending-model-changes --project src/Afterform.Web --configuration Release --no-build'` | Pinned Linux SDK, read-only copied tool manifest | 0 | Model comparison | Restored `dotnet-ef` 10.0.15 and found no changes since the migration. |
| `docker run --rm afterform-p3-2046219e-verify:phase3 test tests/Afterform.UnitTests -c Release --no-build --no-restore` | Pinned Linux SDK | 0 | 21 / 0 / 0 | About 1 s. Includes 12 inherited tests and nine Phase 3 cases. |
| `docker compose -p afterform-p3-2046219e --profile verification run --rm --no-deps verify` | .NET Release, live private MySQL and HTTP | 0 | 38 / 0 / 0 | About 5 s. Includes 27 foundation cases and 11 new Phase 3 cases. |
| `node --test tests/contract/dotnet-auth-cases.mjs` | Windows, live ASP.NET Core | 0 | 21 / 0 / 0 | Node counts 20 portable HTTP subtests and their parent. 1.725 s. |
| `node --test tests/contract/dotnet-auth-rates.mjs` | Windows, app restarted before run | 0 | 1 / 0 / 0 | 2.56 s overall. Public error, lockout, socket-IP and retry boundaries passed. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js` | Windows Chrome and live .NET | 0 | 2 / 0 / 0 | 15.8 s. The final run includes artist role navigation, both restarts, recovery and the six Hash Lab digests. |
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache <isolated-cache>` | Windows isolated Node copy | 0 | Dependency setup | 78 packages. |
| `npm.cmd test` | Windows Node, Express and frontend regressions | 0 | 214 / 0 / 0 | 46 suites, 15.392 s. |
| `npm.cmd run check` | Windows TypeScript | 0 | No test counter | `tsc -p tsconfig.json` produced no diagnostics. |
| `npm.cmd run e2e` | Windows Chrome and Express | 0 | 13 / 0 / 0 | 21.8 s. |
| `docker compose -p afterform-p3-2046219e run --rm --no-deps -e ASPNETCORE_ENVIRONMENT=Production -e Foundation__AllowLoopbackHttp=false -e Database__TlsMode=VerifyFull -e Security__PublicOrigin=https://example.invalid app` | Disposable non-Local container configuration | 1, expected | Startup refusal | Safely rejected Local sink configuration. |
| `git diff --check` | Original working tree | 0 | Whitespace | No tracked diff diagnostics. |

The loopback HTTPS proof used a private test certificate mounted into a dedicated one-off service via `docker compose run -d --no-deps` with `ASPNETCORE_URLS=http://+:8080;https://+:8443` and a loopback mapping to 5214. The HTTPS check, recovery log audit and catalog probe all exited 0. During implementation, the initial compile found two API signature adjustments. An early integration run caught an exact-idle-boundary fixture error and the adjusted test passed in the full verification run. These intermediate runs are separate from the final counts.

## P. Files Added or Modified

| Area | Repository paths |
|---|---|
| Coordinator and Phase 3 artifacts | Added `docs/phases/phase-02/PHASE_DECISION.md`, `docs/phases/phase-03/DEVELOPER_REPORT.md`, `AUTH_IMPLEMENTATION.md`, `SESSION_AND_CSRF_SECURITY.md`, `RECOVERY_AND_CONCURRENCY.md`, `AUTH_CONTRACT_VERIFICATION.md` and `PHASE_4_READINESS.md` in the Phase 3 directory. |
| Auth and security | Added `src/Afterform.Web/Auth/{AuthCookies,AuthHttp,AuthInput,AuthServices,AuthState,AuthThrottle,AuthTokens,CsrfProtection,PasswordRecords,RecoveryQueue}.cs`. |
| Host and persistence wiring | Modified `src/Afterform.Web/Afterform.Web.csproj`, `src/Afterform.Web/Program.cs`, `src/Afterform.Web/Data/PortalPersistence.cs`, `src/Afterform.Web/Data/PortalText.cs` and `src/Afterform.Web/Storage/PrivateStorage.cs`. |
| Runtime and deployment | Modified `Dockerfile`, `compose.yaml` and `infra/New-FoundationSecrets.ps1`. |
| .NET validation | Added `tests/Afterform.UnitTests/AuthSecurityTests.cs` and `tests/Afterform.IntegrationTests/{AuthHttpTests,AuthStateTests}.cs`. Modified `tests/Afterform.IntegrationTests/{FoundationFixture,HostTests}.cs` to support test services and keep fallback cases applicable. |
| Wire and browser validation | Added `tests/contract/dotnet-auth-cases.mjs`, `tests/contract/dotnet-auth-rates.mjs`, `tests/e2e-dotnet/auth.spec.js` and `playwright.dotnet.config.js`. |

## Q. Remaining Risks and Deferred Work

- Full production TLS, MySQL certificate trust, persistent Data Protection key-ring encryption, external recovery delivery and live production key rollover need deployment-specific verification. The Local HTTPS proof validates cookie attributes under an actual TLS connection. The project still uses a single application instance with bounded in-memory throttles and recovery queue.
- Local delivery is intentionally best effort. Pending delivery work and throttle counters reset with the process. Successfully persisted sessions and recovery proofs survive the intended restart policies. Multi-instance limiting and external delivery require separate policies and evidence.
- The academic password parameters and crypto vectors were exercised on Linux amd64. Native Windows and ARM64 executions of the application and broader latency measurements are outside the verification corpus.
- Security Inspector and presentation implementation belong to Phase 4. Demo upload, audio delivery and business administration belong to Phase 5 along with their portable contract cases.

## R. Phase 4 Readiness

The implemented host and real MySQL evidence cover registration, login, logout, authoritative sessions, transactional reset, the two concurrency orderings and live HMAC-SHA256 CSRF. The local demonstration workflow and the Express, Hash Lab and Phase 2 regressions passed. This verdict submits Phase 3 for independent review. Phase 4 requires the separate Reviewer report and coordinator decision. [Phase 4 handoff](PHASE_4_READINESS.md)

**READY FOR INDEPENDENT PHASE 3 REVIEW**
