# AFTER/FORM — PHASE 3 INDEPENDENT SECURITY RE-REVIEW REPORT

## A. Executive Verdict

**The original P0 is resolved.** I independently ran the corrected host with a real signed-in session and stopped only the MySQL container belonging to this re-review. All **19 HTTP observations** passed. Public and static routes stayed available, liveness returned 200, readiness returned 503, and database-dependent requests returned sanitized errors. The log audit found **five sanitized failures and zero unhandled exceptions**. The same session worked once MySQL returned.

Real MySQL and HTTP tests also verified the role check before session issuance and the common lookup for equivalent invalid recovery proofs. The cryptographic, session, browser and Express regression results are in K. No P0 finding blocks entry into Phase 4. The project coordinator owns the formal decision.

Reviewed on **3 December 2026** as a single independent Reviewer. All required instructions, Phase 3 reports and supporting decisions were accessible. The original Reviewer report governs the findings in C. [Initial Reviewer report](REVIEWER_REPORT.md) · [Developer remediation](REMEDIATION_REPORT.md) · [Phase 2 decision](../phase-02/PHASE_DECISION.md)

## B. Repository Preservation and Remediation Inventory

The checkout was on `main` at `763da4424e3419d118454d1d319cb22d536baa81`. Before review, Git showed 14 inherited unstaged tracked modifications and 88 untracked files, with an empty index and no removals. I copied and hash-checked all **296** tracked and non-ignored untracked files into a disposable source snapshot. No HEAD-only export was used.

| Area | Independently identified remediation delta |
|---|---|
| Application | `src/Afterform.Web/Program.cs`, `src/Afterform.Web/Auth/{AuthCookies,AuthHttp,AuthState}.cs` and `src/Afterform.Web/Data/PortalPersistence.cs` changed. |
| Tests | `tests/Afterform.IntegrationTests/{AuthHttpTests,AuthStateTests}.cs` and `tests/Afterform.UnitTests/AuthSecurityTests.cs` changed. `tests/contract/dotnet-auth-outage.mjs` was added. |
| Documentation | `AUTH_IMPLEMENTATION.md` and `RECOVERY_AND_CONCURRENCY.md` changed. `REMEDIATION_REPORT.md` was added. The original `REVIEWER_REPORT.md` is new relative to the pre-report inventory and matches the delivered report byte for byte. |
| Preserved scope | Original Developer report, previously approved reports/decisions, migration source/designer/snapshot, lockfiles, Docker and Compose files, frontend and existing browser entry points. No Inspector event transport/UI or new Phase 5 API appeared. |

The retained old-control manifest matched all 293 entries of the independent initial snapshot. The retained corrected-build manifest differed on the two later-updated explanatory documents. The changed source and tests in that manifest matched the current checkout. The re-review rebuilt the current 296-file snapshot.

After saving, all 296 pre-existing file hashes matched, the branch and HEAD were unchanged, `git diff --check` passed, and Git showed only one additional path, `docs/phases/phase-03/REVIEWER_RECHECK.md`. No phase decision was added. Existing Developer and prior Reviewer Docker projects and volumes were preserved.

## C. Original Reviewer Findings vs. Current Implementation

| Original Finding | Current Status | Independent Evidence | Remaining Risk | Blocks Phase 4 |
|---|---|---|---|---|
| P0 authentication outside the intended error boundary | **VERIFIED FIXED** | Root registration and framework marker inspected. Signed-in MySQL stop and recovery produced 19 passing HTTP observations and zero unhandled events. | Future authentication pipeline changes require the outage regression. | No |
| P1 login could report success for invalid role state | **VERIFIED FIXED** | Real HTTP and MySQL tests showed unsupported role states received generic 401 with no new cookie/session and preserved the caller’s prior session. Source checks roles under the issuance lock. | Future role writers must coordinate on the same lock. | No |
| P1 account-dependent invalid recovery proof lookups | **VERIFIED FIXED** | Interceptor captured the same single executed query shape for both misses. HTTP statuses, bodies and relevant headers matched. | Equal query shape does not establish identical latency. | No |
| P2 additional negative/transaction coverage | **PARTIALLY FIXED** | Re-ran the added ticket, credential-version, delayed-cookie, CSRF and role-change cases along with inherited races and rollback. | A genuinely delayed HTTP response and live changed-key deployment remain separate tests. | No |
| External admission, throttling and credential operations | **INTENTIONALLY DEFERRED** | Source and unchanged Local boundaries reviewed. Actual HTTPS Local transport rechecked. | See M for owners and conditions before external exposure. | No |

## D. Authentication Middleware Root Cause and Corrected Order

The old `UseWhen` branch set the authentication registration marker on a copy-on-write child builder. ASP.NET Core 10.0.15 consulted the root marker, found it absent and inserted authentication ahead of the app pipeline. The amended `Program.cs` calls the standard `UseAuthentication()` extension on the root exactly once. This writes the marker the pinned framework checks, suppressing automatic outer insertion. The effective order is **FoundationHttp → HTTPS enforcement → default/static files → routing → authentication → API CSRF/JSON policy → authorization → endpoints**. [App startup](../../../src/Afterform.Web/Program.cs#L65) · [Pinned automatic insertion](https://github.com/dotnet/aspnetcore/blob/v10.0.15/src/DefaultBuilder/src/WebApplicationBuilder.cs#L383-L407) · [Root marker extension](https://github.com/dotnet/aspnetcore/blob/v10.0.15/src/Security/Authentication/Core/src/AuthAppBuilderExtensions.cs#L12-L22)

Public, static and health traffic skip ticket reading. The cookie manager restricts reads to the `/api` segment and excludes OPTIONS. Static files can terminate before authentication. Protected `/api/me` has endpoint authorization and still requires the feature set by SQL-backed validation. Authenticated CSRF mutations still resolve the authoritative session before validating the pair, and validate CSRF before reading JSON. Future protected endpoints outside `/api` would require explicit support for cookie reads. [Cookie manager](../../../src/Afterform.Web/Auth/AuthCookies.cs#L72) · [API scope and authorization](../../../src/Afterform.Web/Auth/AuthHttp.cs#L12)

Unavailable session SQL now propagates through `FoundationHttp`. The application returns the existing `server.error` envelope inside the security-header/no-store boundary and writes a class-only diagnostic. The targeted EF warning exclusions cover duplicate query-iteration and save-failure messages. The exceptions still propagate, and the outage run showed that operational diagnostics remain visible. [HTTP exception handling](../../../src/Afterform.Web/Http/FoundationHttp.cs#L26) · [EF options](../../../src/Afterform.Web/Data/PortalPersistence.cs#L9)

## E. Independent Signed-In MySQL Outage Verification

The corrected runtime was built from the current worktree snapshot. The final disposable stack was `afterform-p3-remrd6b21f5f`, bound to `127.0.0.1:5241`. I independently checked the app/DB project and service labels, the four named volume owners and the exact published port before invoking `node --test tests/contract/dotnet-auth-outage.mjs`. The test also performed its own ownership checks, registered a synthetic artist, logged in, checked `/api/me` 200, and carried the real session cookie and valid CSRF state into the outage. It stopped the freshly created MySQL container, verified Docker reported it stopped, issued the matrix with separate cookie jars and restarted that same DB in a `finally`. An HTTP 200 readiness check and successful /me on the original ticket confirmed recovery without an app rebuild.

The run exited **0**, with **one registered Node test and 19 HTTP observations**, all expected. There were **zero unhandled events, five class-only failure logs, no raw fault signature and no matches for the checked synthetic credentials**. HTTP body checks likewise found no fixture secret. The test collects response failures and asserts the final list is empty. No-response events are failures. The signed-in logout returned 500, and the original session remained authorized after MySQL returned. A supplementary independent run kept separate valid, revoked and guest cookie jars. The valid session returned 200 before and after interruption. The issued ticket revoked by successful logout returned 401 before and after interruption. Readiness returned 503 and then 200. Stale credential-version behavior is verified separately in I. [Outage harness](../../../tests/contract/dotnet-auth-outage.mjs)

**Pre-remediation evidence.** I verified the byte identity of the old-control manifest against the independently recorded 293 files and inspected the retained Developer failure log. The Developer’s old run showed nine unhandled events and boundary failures; the initial independent review separately observed four ordinary-lifecycle unhandled auth/MySQL events. The old control evidence is historical. The corrected stack was independently subjected to the full real outage.

## F. Public Route, Health and API Failure Isolation

| Requests during the actual outage | Observed response |
|---|---|
| Member GET `/api/me`, GET `/api/csrf` and POST logout with valid CSRF | 500, JSON `{"code":"server.error"}`, no-store and security headers. |
| Member HEAD `/api/me` | 500, empty body, no-store and security headers. |
| Guest login with valid CSRF and JSON needing MySQL | The same sanitized JSON 500. |
| Member and guest GET `/` | 200 HTML. |
| Member and guest GET `/js/lab/sha256.js` | 200 JavaScript. A supplementary real stop tested CSS and returned 200 for valid-session, revoked-ticket and guest browsers. Other static paths use the same short-circuit stage. |
| Member and guest GET `/health/live` | 200, `{"status":"Healthy"}`. |
| Member and guest GET `/health/ready` | 503, `{"status":"Unhealthy"}`. |
| Member and guest OPTIONS `/api/auth/login` | 404 `not_found` with no Allow or CORS discovery headers. |
| Guest /me and unknown API GET | 401 `auth.unauthenticated` and 404 `not_found` respectively. |
| Guest malformed JSON without CSRF, then with valid CSRF | 400 `csrf.invalid`, then 400 `validation.failed`. Neither path needed a user lookup. |

The exact status/envelope checks, independent guest and signed-in contexts and post-recovery identity assertion are sufficient to detect regression of the original failure order. The audit scans the defined test window, checked values and selected raw error signatures. It is scoped evidence for this scenario.

## G. Login Role Invariant and Session Issuance

`SessionPrincipal.CreateAsync` reads role memberships through `UserManager.GetRolesAsync`. It rejects both missing and contradictory supported roles. It replaces role and locator claims in the generated identity with values taken from the checked membership and proposed session. A synthetic stored role claim cannot stand in for membership. At issuance, `AuthState` locks the user row and rechecks credential version before obtaining the principal, and returns rejected before rehash or session mutation. Valid issuance uses that checked role for the ticket and public login response. Cookie refresh reloads the same authoritative membership rule for /me. [Principal and refresh](../../../src/Afterform.Web/Auth/AuthCookies.cs#L16) · [Issuance sequence](../../../src/Afterform.Web/Auth/AuthState.cs#L54)

The re-run integration suite verified real artist and administrator login and matching /me. An existing valid artist tried credentials for both a role-less and a conflicting-role account. Both returned generic 401, no Set-Cookie, no new active row, and left the caller’s ticket and role usable. A real MySQL barrier changed a target’s Identity roles in an independent scope after password verification, then resumed issuance. The invalid committed role was seen and issuance was rejected without losing the existing caller session. This tests the current lock/check order, including credential version. Future administrative writers must take the same user lock for an atomic policy across role updates and issuance. There is no current role-writing HTTP endpoint. [HTTP role assertions](../../../tests/Afterform.IntegrationTests/AuthHttpTests.cs) · [MySQL role barrier](../../../tests/Afterform.IntegrationTests/AuthStateTests.cs)

## H. Invalid Recovery-Proof Query and Response Parity

Malformed/noncanonical proofs are rejected consistently before SQL. Well-formed proof digests go through one parameterized joined lookup of proof and normalized account. It constrains digest, address, current credential version, time and unconsumed state. A miss does not hash the replacement. A match derives outside the lock, then reacquires the existing user lock and rechecks the address, version and proof before password replacement, consumption, delete-other-proofs and session revocation. [Reset HTTP boundary](../../../src/Afterform.Web/Auth/AuthHttp.cs#L135) · [Locked reset transaction](../../../src/Afterform.Web/Auth/AuthState.cs#L147)

The Oracle/EF interceptor captured one real asynchronous reader statement for each well-formed invalid case, observed both tables and compared the parameterized SQL text without printing parameter values. It invoked the original reader path with no mock or substitute. Separate live HTTP cases confirmed the exact generic 400 envelope, matching media/cache headers and no Set-Cookie or Retry-After for comparable failures. A valid proof submitted under another address was rejected, and the intended account still used it. The suite also verified exact expiry, consumed-proof rejection, at most one concurrent consumer, both login/reset commit orders and rollback at the password and proof writes. Shared logical statements and response parity constrain the old asymmetry. MySQL plans, caching and matched-proof work can still vary in time. [Parity and concurrency tests](../../../tests/Afterform.IntegrationTests/AuthStateTests.cs) · [HTTP reset tests](../../../tests/Afterform.IntegrationTests/AuthHttpTests.cs)

## I. Additional Security Regression Coverage

| Check | Test boundary and independent result |
|---|---|
| Changed credential version with old row still present | Live HTTP /me rejected the old ticket after a test-owned SQL version change. The row was verified still present. |
| Tampered issued session | Live HTTP rejected a modified synthetic ticket. |
| Delayed old credential after reset | Live HTTP presented an already-issued cookie after successful reset and received 401. The separate real-MySQL barrier pauses before service locator delivery. A separate transport delay remains unverified. |
| Unknown CSRF key ID, altered age, exact authenticated expiry | New crypto unit case rejected the unknown key and modified authenticated timestamp pair, accepted immediately before expiry and rejected at the boundary. |
| Competing login/reset and rollback | Four live/service components covered both transaction orders and two injected writes, with real MySQL and fresh state reads. Concurrent recovery single use remained verified. |
| Healthy HTTP and login outcomes | Portable and .NET integration ran against live ASP.NET. Correct artist/admin roles and rejection of invalid role states were confirmed. |
| Signed-in MySQL interruption | Real stop/start in E, separate guest context, successful readiness recovery and original session usable. |

The observed .NET counts rose from **21 to 22 unit cases** and from **38 to 42 integration cases**. Delayed-ticket HTTP and several additional assertions extend existing registered cases. [Security unit cases](../../../tests/Afterform.UnitTests/AuthSecurityTests.cs) · [HTTP and state tests](../../../tests/Afterform.IntegrationTests/AuthHttpTests.cs)

## J. Preserved Cryptographic and Session Guarantees

The production Identity password formatter, HMAC protocol, locator construction, cookie flags, duration policy, migration files and package locks were unchanged from the initial independent snapshot. Re-run coverage preserved Identity V3 PBKDF2-HMAC-SHA512 at 220,000 iterations with 16-byte salts and 32-byte output, parameter and verification bounds, signed HMAC cookie-pair age/scope, and UTF-8/parser protections. The previous independent MySQL-record and HMAC reference calculations continue to apply to the unchanged implementation. This re-review independently repeated focused format and boundary tests. The prior review supplies the raw record and HMAC reference evidence.

Real MySQL and HTTP tests retained transactional registration, authoritative session/credential checks, logout and reset revocation, and both login/reset transaction orderings. CSRF still precedes malformed JSON when no session-state error is required. The later review confirmed the real HTTPS transport with Secure, HttpOnly, Path=/ and for each cookie no Domain. Session Lax and CSRF Strict behavior held, including login pair rotation. [Cookie policy](SESSION_AND_CSRF_SECURITY.md) · [Pinned password formatter](../../../src/Afterform.Web/Auth/PasswordRecords.cs) · [HMAC implementation](../../../src/Afterform.Web/Auth/CsrfProtection.cs)

## K. Independent Build, MySQL and Browser Test Results

I used the Docker Linux amd64 engine 29.8.0 and Compose 5.5.1. Independent image and package queries found SDK 10.0.404, runtime/ASP.NET Core 10.0.15, Identity/EF 10.0.15, Oracle EF 10.0.12 and MySql.Data 26.10.0. Windows runs used PowerShell 7.6.9, Node 24.21.0, npm 11.19.0 and installed Chrome 158.0.8127.89. Browser scratch `TEMP`/`TMP` was outside Playwright-managed output. Port 3200 was checked for Express. The ASP.NET profile targeted only the isolated reviewer app on 5241. Rate-window conflicts were avoided by restarting this app between applicable suites.

The automatic Docker subnet pool was already occupied. Scratch-only Compose override files assigned unused project networks. The no-cache build from the current copied source used `$buildProject=afterform-p3-recheckd6b21f5f`. Its new images were tagged for `$review=afterform-p3-remrd6b21f5f` to satisfy the existing outage harness's disposable project-name guard. The final stack used its own freshly generated secrets and named volumes. The source Compose, Docker and tests stayed byte-identical. Earlier reviewer and developer services were not restarted.

| Executed command | Exit | Passed | Failed | Skipped | Evidence |
|---|---:|---:|---:|---:|---|
| `docker compose -p $buildProject --profile verification build --no-cache app verify` | 0 | Build | — | — | Locked restore of three projects, Release build and publish. 0 compiler warnings and errors. |
| `docker compose -p $review config --quiet` and `docker compose -p $review up -d --no-build --wait --wait-timeout 100 app` | 0 | Startup | — | — | New MySQL DB, one-shot migration and healthy app. |
| `docker compose -p $review run --rm --no-deps migrate` | 0 | Migration | — | — | Database already up to date with `20261201191241_InitialFoundation`. |
| `dotnet tool restore && dotnet ef migrations has-pending-model-changes --project src/Afterform.Web --configuration Release --no-build` | 0 | Model check | — | — | In exact Linux SDK image, pinned dotnet-ef 10.0.15, no drift. |
| `docker run --rm --network none "${review}-verify:phase3" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 22 | 0 | 0 | Runner time about 2 s. |
| `docker compose -p $review --profile verification run --rm --no-deps verify` | 0 | 42 | 0 | 0 | Runner time about 7 s. Real MySQL and live HTTP. |
| `node --test tests/contract/dotnet-auth-outage.mjs` | 0 | 1 | 0 | 0 | 19 HTTP observations within one test, 36.34 s. Actual DB interruption. |
| `node --test tests/contract/dotnet-auth-cases.mjs` | 0 | 21 | 0 | 0 | 20 literal portable cases and their parent, 1.98 s. |
| `node --test tests/contract/dotnet-auth-rates.mjs` | 0 | 1 | 0 | 0 | 2.29 s. Expected generic failures, lockout, retry and socket-IP boundaries. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js` | 0 | 2 | 0 | 0 | Chrome, 15.2 s, actual ASP.NET Core. |
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache (Join-Path $root 'npm-cache')` | 0 | Install | — | — | Installed 78 packages in isolated scratch. |
| `npm.cmd test` | 0 | 214 | 0 | 0 | 46 suites, 20.70 s. |
| `npm.cmd run e2e` | 0 | 13 | 0 | 0 | **Express** Chrome, 30.1 s. |
| `npm.cmd run check` | 0 | TypeScript | — | — | No diagnostics. |
| `node --input-type=module -` with revoked-ticket recovery and CSS assertions | 0 | Targeted check | — | — | Second ownership-checked stop/start. A pre-outage logout remained effective. |
| `node --input-type=module -` with certificate-trusting HTTPS check | 0 | Targeted check | — | — | Real Kestrel TLS on isolated loopback 5242, 201/200/200 and expected cookie attributes. |

Actual MySQL reported 8.4.13, one migration row with EF 10.0.15, ASCII-binary UUID mapping, full normalized unique indexes, four 512-character binary-collated Identity fields and a nonunique 768-byte title-sort prefix plus full UUID. Model-drift checks supplement the physical catalog evidence. Browser assets, installed dependencies, private outputs and generated files remained outside the original checkout.

## L. Security and Privacy Assessment

The reviewed app still treats MySQL as the authority for sessions, credential versions and supported role membership. Public files, liveness and OPTIONS need no session SQL. Readiness still probes the real dependency. Protected APIs fail closed during database unavailability and distinguish that outage from invalid authentication. The five class-only outage events preserved operational evidence within the reviewed case. The recovery parity comparator captured executed parameterized SQL text and did not store or print parameter values. [Session authority](../../../src/Afterform.Web/Auth/AuthCookies.cs) · [HTTP failure handling](../../../src/Afterform.Web/Http/FoundationHttp.cs) · [Recovery consistency](RECOVERY_AND_CONCURRENCY.md)

The tested Local app exposed only reviewer-owned loopback ports. It used separately mounted key material and dedicated MySQL and Data Protection storage. The HTTPS check used a reviewer-only certificate trusted by the test client. The review kept fixture credentials, tokens, links, key material and raw diagnostic output out of the report. The Local settings and existing deployment documentation describe instance-scoped limits and separate key custody. Published logs and Inspector data still need the boundary in N. [Local deployment configuration](../../../compose.yaml) · [Session and CSRF security](SESSION_AND_CSRF_SECURITY.md)

No Inspector transport or UI was added by the remediation. The changed files provide no new exposure of a recovery proof, account lookup branch, session locator or timing. The reviewed browser currently sees generic public outcomes for invalid login and recovery proofs. Equivalent response shapes and single-query invalid-proof work reduce disclosure, with latency guarantees still unverified. [Phase 4 handoff](PHASE_4_READINESS.md) · [Approved Inspector design](../phase-01/SECURITY_INSPECTOR_DESIGN.md)

## M. Remaining Risks and Assigned Phases

| Severity and issue | Evidence and impact | Responsible phase and follow-up | Blocks Phase 4 |
|---|---|---|---|
| P1. Registration admission and shared throttling | Registration can admit expensive password derivation. Login and recovery limits are bounded and process local. The portable test confirmed the current socket-IP behavior. | Phase 6 security hardening before external exposure. Define admission budgets, shared counters for multi-instance deployment and trusted-proxy addressing. Exercise them under load. | No |
| P1. External identity deployment and key operations | Local restart and actual HTTPS passed. External recovery delivery, externally trusted TLS and MySQL certificates, production Data Protection key-ring encryption and operational CSRF rotation remain unverified. | Phase 6. Verify the delivery provider, certificate and proxy chain, key-ring encryption/access, and key rollover and retirement with dedicated infrastructure. | No |
| P2. Physical recovery timing | Real SQL and public response parity passed. Index matches, storage/cache state, contention and network path can affect the time taken. | Phase 6 security hardening. Assess privately under representative deployment conditions and keep measurements out of Inspector output. | No |
| P2. Maintain the role lock invariant | The current issuance and session checks use the same authoritative role rule. The race regression committed the conflicting role before issuance acquired the user lock. This phase has no supported role-administration route. | Any phase introducing a role writer. Make the writer coordinate on the user row and add a competing writer regression with the same lock contract. | No |
| P2. Regression and platform coverage | The delayed old ticket case reinjects an issued ticket after reset. The outage log count assumes this specific request matrix. Application runtime verification covered Linux amd64. | Future security regression and Phase 6. Add actual delayed-response transport coverage if useful, keep outage counts aligned with the request matrix, and verify native Windows and ARM64 when supported deployment requires them. | No |

These deferred items apply to future deployment or coverage. The review found no unresolved security blocker in the exercised Local profile. [Developer deployment limitations](DEVELOPER_REPORT.md) · [Local rollover procedure](SESSION_AND_CSRF_SECURITY.md#provisioning-and-rollover) · [Live auth rate test](../../../tests/contract/dotnet-auth-rates.mjs)

## N. Phase 4 Readiness

Phase 4 can use approved browser observations for registration, login, password recovery and HMAC-SHA256 CSRF. A browser-observed login success should follow the actual approved response from the authoritative issuance path. Guest, expiry or invalid proof outcomes should use the approved generic response. A sanitized `server.error` means the browser observed a server failure. During a dependency outage, it provides no evidence of valid credentials, an invalid account or a completed mutation.

The Inspector must label what the browser actually observed, any separately approved and redacted server event, and synthetic educational examples distinctly. Leave passwords, password records, derived keys, real linked salts, session credentials, recovery tokens, CSRF values, HMAC keys, account existence, sensitive authentication timings and internal exception traces out of every surface. Limit any future server event projection to explicitly allowed fields, with a separate review before enabling it. Replay should read previously approved observations or synthetic inputs without submitting login, reset or other sensitive mutations. [Inspector design](../phase-01/SECURITY_INSPECTOR_DESIGN.md) · [Phase 4 readiness handoff](PHASE_4_READINESS.md)

## O. Final Re-Review Verdict

The corrected pipeline kept the live MySQL fault within the application boundary, preserved signed-in public and health behavior, and returned sanitized errors for dependent API requests. The role check prevented invalid session issuance. The reset proof tests preserved the common invalid lookup, account and credential binding, one-time consumption and transaction behavior. All mandatory suites passed. No blocking Phase 3 finding remains. Formal advancement belongs to the project coordinator.

**APPROVED — READY FOR PHASE 4**
