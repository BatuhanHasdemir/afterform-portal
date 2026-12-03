# AFTER/FORM — PHASE 3 SECURITY REMEDIATION REPORT

## A. Executive Summary

The authentication boundary defect reproduced on the unchanged Phase 3 host and was corrected on the pinned ASP.NET Core 10.0.15 runtime. With a valid session cookie and real MySQL stopped, the old host returned 500 on the landing page, JavaScript, liveness, readiness and API OPTIONS. Its signed-in API failures bypassed the application JSON and header policy. The corrected host returned the approved sanitized JSON error for API requests requiring unavailable database state, left public routes and liveness available, and reported readiness 503. The outage test found nine unhandled request events on the old host. The corrected host logged five sanitized request failures and zero unhandled events. No checked credential values appeared in either test's logs or responses.

Login now enforces a single authoritative Identity application role before session writes. Invalid reset proofs use a common MySQL lookup for both known and unknown addresses. The complete verification ran against disposable Compose projects. [Independent review](REVIEWER_REPORT.md) · [Original Developer report](DEVELOPER_REPORT.md)

## B. Review Findings and Remediation Scope

| Reviewer Finding | Remediation | Evidence | Result |
|---|---|---|---|
| P0 authentication outside the error and routing boundary | Register authentication once on the root pipeline inside `FoundationHttp` and scope the cookie reader to the API. | Same 19-request test on old and corrected live hosts with valid cookie and stopped MySQL. | Reproduced before correction. Passed afterward. |
| P1 login can succeed with missing or conflicting application roles | Validate Identity role membership under the issuer's user-row lock before writing or rotating a session. Refresh uses the same rule. | Live HTTP role and session outcomes, real MySQL row assertions and a role-change barrier. | Passed. |
| P1 account-dependent invalid-reset reads | Use one joined proof and account query with an identical error envelope, then revalidate under the existing lock for a match. | Oracle/MySQL command interceptor and live HTTP parity tests. | Passed. Physical query timing can still vary. |
| P2 additional security cases | Cover malformed issued tickets, credential-version mismatch with row retained, client-side delayed cookie replay, and authenticated CSRF age and key IDs. | New unit and integration assertions alongside the inherited concurrency and crypto tests. | Passed. |
| P1 deployment resource limits and key custody | Retain the Local deployment and its approved public registration contract. Carry admission, shared limits and external key operations to deployment hardening. | Registration/limiter source and review of the Phase 1 response contract. | Deferred as described in section M. |

At entry the repository was on `main` tracking `origin/main` at `763da4424e3419d118454d1d319cb22d536baa81`, with 14 unstaged tracked modifications, 86 untracked files and an empty index. All 293 previously inventoried Reviewer files matched the Reviewer's hashes. The only additional path at entry was the independent Reviewer report. There were no post-review source changes.

Both hosts used byte-verified scratch copies of the actual working tree, including tracked and unignored untracked files listed by `git ls-files -z --cached --others --exclude-standard`. The old copy had 294 files. The clean corrected build copy had 295. The historical Developer and Reviewer reports and Phase 0–2 decisions, frontend, tracked changes and physical migration files were preserved.

## C. Root Cause of Authentication Middleware Ordering

The old root pipeline registered `FoundationHttp` and routing, then called `UseAuthentication` only on a `UseWhen` branch. `UseWhen` creates a new application builder with copy-on-write properties. `UseAuthentication` sets its registration marker on that builder. The marker did not reach the root. At build time, the pinned `WebApplicationBuilder` saw authentication services and the missing root marker, appended its own authentication to the outer pipeline and only then wired in the application pipeline.

The default authentication scheme is the Afterform cookie. The outer middleware tried to authenticate every request, including those outside the intended API branch. A valid ticket led to the database-backed session validator before `FoundationHttp` could set headers or catch a dependency exception. On API requests the configured branch followed later, with the framework's per-request cookie result caching available when the outer authentication had already run. If outer authentication threw, it never reached that branch or the app error handler.

**Old order on the affected path** → implicit outer authentication → `FoundationHttp` → HTTPS and static handling → routing → conditional authentication registration → CSRF and JSON middleware → authorization → endpoint. [Pinned WebApplicationBuilder](https://github.com/dotnet/aspnetcore/blob/v10.0.15/src/DefaultBuilder/src/WebApplicationBuilder.cs#L383-L407) · [Authentication registration](https://github.com/dotnet/aspnetcore/blob/v10.0.15/src/Security/Authentication/Core/src/AuthAppBuilderExtensions.cs#L12-L22) · [UseWhen branch](https://github.com/dotnet/aspnetcore/blob/v10.0.15/src/Http/Http.Abstractions/src/Extensions/UseWhenExtensions.cs#L25-L35) · [Builder copy](https://github.com/dotnet/aspnetcore/blob/v10.0.15/src/Http/Http/src/Builder/ApplicationBuilder.cs#L53-L56)

## D. Corrected Middleware Execution Order

**Corrected order** → `FoundationHttp` → HTTPS policy → default and static files → routing → one explicit root `UseAuthentication` → API OPTIONS/CSRF/JSON middleware → authorization → endpoint.

The root registration uses the standard framework extension. It sets the marker on the root and prevents automatic outer insertion. Static-file requests can terminate before authentication. For requests that pass routing, the cookie manager reads the session ticket only on API methods other than OPTIONS. General HTML and health requests skip ticket decoding and session validation. `/api/me` explicitly requires authorization. The API still resolves the current session before checking the HMAC scope and checks CSRF before reading JSON. Anonymous protected reads use the existing coded 401 challenge.

An unavailable database during session validation propagates into `FoundationHttp`. It returns the approved JSON 500 `server.error` and emits a single class-only diagnostic for the failed request. EF's query-iteration and save-failure diagnostic events are suppressed to prevent a second raw exception log. Exceptions still propagate to the existing request, startup or background boundary. Readiness independently returns an unhealthy 503. [Root pipeline](../../../src/Afterform.Web/Program.cs) · [Cookie scope](../../../src/Afterform.Web/Auth/AuthCookies.cs) · [Error boundary](../../../src/Afterform.Web/Http/FoundationHttp.cs) · [EF diagnostics](../../../src/Afterform.Web/Data/PortalPersistence.cs)

## E. Signed-In Database Failure Verification

The outage test registered a synthetic artist, performed real login and observed `/api/me` 200. It verified the exact Compose owner labels, services and loopback port before stopping its own MySQL container. The test waited for Docker to report it stopped, issued the request matrix with separate member and guest cookie jars, and restored the same database container in a `finally` block. The original ticket worked again after readiness returned to 200. There was no mocked database, synthetic server failure or reliance on incidental restart timing.

| Signed-in request while MySQL was stopped | Old host | Corrected host |
|---|---|---|
| GET `/api/me` | 500 without the coded envelope or application security headers | 500 JSON `server.error`, no-store and security headers |
| HEAD `/api/me` | 500 without application headers | 500 with security headers and empty body |
| GET `/api/csrf` | 500 outside the app boundary | 500 JSON `server.error` with application headers |
| POST `/api/auth/logout` with the valid pair | 500 outside the app boundary | 500 JSON `server.error`, with the session still valid after DB recovery |

An unauthenticated login with a valid guest pair and valid JSON also yielded a sanitized 500 because the account lookup required MySQL. Neither guest nor signed-in dependency failure was returned as invalid credentials. The test checked exact coded bodies, status, security/cache headers and in-memory comparisons against synthetic credential values without printing them. The old control failed with exit 1. The same source test on the corrected image exited 0. [Outage test](../../../tests/contract/dotnet-auth-outage.mjs)

## F. Public Route and Liveness Isolation

| Public or health request during the outage | Old host with valid cookie | Corrected host with valid cookie | Corrected guest |
|---|---:|---:|---:|
| Landing page `/` | 500 | 200 HTML | 200 HTML |
| `/js/lab/sha256.js` | 500 | 200 JavaScript | 200 JavaScript |
| `/health/live` | 500 | 200 `Healthy` | 200 `Healthy` |
| `/health/ready` | 500 before health handling | 503 `Unhealthy` | 503 `Unhealthy` |
| OPTIONS `/api/auth/login` | 500 | 404 `not_found` | 404 `not_found` |

Both corrected OPTIONS responses omitted Allow and CORS headers. The guest `/api/me` remained 401 `auth.unauthenticated` and a guest unknown API route stayed JSON 404. For guest login with malformed JSON, the missing CSRF header gave 400 `csrf.invalid` and the valid CSRF header gave 400 `validation.failed`, including during the database outage. No endpoint or CSRF contract needed a new error code.

## G. Login Role Consistency Fix

`SessionPrincipal.CreateAsync` reads actual Identity role memberships and requires exactly one supported application role, artist or admin. For issuance, the check and ticket construction happen while the existing user row lock is held and after the credential version is checked. The role and locator in the principal are set from the checked application role and the proposed locator, so additional Identity claims cannot substitute for missing membership. An invalid state returns the generic login error before revoking the previous session, updating the hash or inserting a new session. `/api/me` and cookie refresh use the same principal-and-role rule.

The HTTP test exercised valid artist and administrator logins. The login response, issued cookie and subsequent `/api/me` agreed. Attempts to log in to the role-less and conflicting account while signed in as a different artist returned 401 with no Set-Cookie, kept the old session alive, and left no session row for the rejected account. A synthetic role claim on the role-less account did not count as membership. The real-MySQL barrier test changed roles after password verification and before issuance, then checked that no session was written and the prior locator still worked. Future role-writing operations should acquire the same user row lock. [Login state](../../../src/Afterform.Web/Auth/AuthState.cs) · [Shared principal](../../../src/Afterform.Web/Auth/AuthCookies.cs)

## H. Invalid Recovery-Proof Failure Behavior

Malformed proofs fail before a database lookup, independently of the supplied account. Canonical proofs go through one parameterized join matching digest, normalized email, current credential version, expiry and consumption state. A missed join produces the same generic 400 for known and unknown addresses. Only a matched proof derives a replacement password and enters the existing transaction. It rechecks the locked user and proof before changing credentials, consuming the token and revoking sessions.

A real MySQL interceptor observed exactly one reader statement in both equivalent well-formed invalid cases and compared the parameterized SQL text without logging parameters. The live HTTP tests compared status, error code, exact envelope, content type, cache behavior and absence of Set-Cookie and Retry-After. A valid token submitted for the wrong address failed, and the actual account could still use it. The test establishes one shared statement and equivalent wire behavior. Cache, execution plans, network and matched-proof work can still affect request latency. [Recovery implementation](RECOVERY_AND_CONCURRENCY.md)

## I. Additional Security Regression Tests

| New test or extended assertion | Expected failure that it detects |
|---|---|
| `dotnet-auth-outage.mjs` | Automatic outer authentication leaks the error boundary, forces public routes to depend on MySQL or emits raw provider failure details. The same test made the old build fail. |
| `OnlyAnAuthoritativeSingleRoleCanReplaceAValidSession` | Role-less or conflicting accounts get false login success, a cookie or a committed session. Covers tampered tickets and a changed credential version with the original session row retained. |
| `RoleChangedAfterCredentialVerificationIsReadUnderIssuanceLock` | Login accepts the role state that preceded verification, rotates the valid caller session or writes a new session despite the conflicting committed role change. |
| `InvalidRecoveryProofUsesTheSameSingleMySqlStatementForKnownAndUnknownAddresses` | A canonical invalid proof causes an account-dependent extra query or a different SQL statement. |
| `InvalidResetProofsShareStatusBodyAndHeadersForKnownAndUnknownEmail` | Malformed or canonical invalid proofs produce distinguishable account-dependent wire outcomes or a token can be used for another account. |
| `AuthenticatedPairRejectsUnknownKeyAndTamperedAgeAndExpiresExactly` | An authenticated pair accepts an unknown key, a coherently altered timestamp without a valid MAC, or a pair at the exact expiry second. |
| Extended `ResetEndpointValidatesProofAndRevokesAllSessions` | A browser that adopts a previously issued cookie after a successful reset can still access `/api/me`. This extends the existing service barrier which pauses after commit and before locator delivery. The HTTP check defers client-side presentation of a cookie the server already emitted. |

The inherited two-order MySQL race and both rollback cases passed in the full suite. The production HMAC construction, Identity password hasher, cookie transport settings and session duration policies were preserved.

## J. Security and Privacy Assessment

The corrected outage log contained five class-only failures for the five requests that needed MySQL to complete. It contained zero unhandled exceptions, raw provider/stack matches or inspected credential values. The old host had nine unhandled entries and raw provider failure evidence. Its response bodies and logs did not yield the test's checked synthetic credentials. Both log scans emitted aggregate results only.

The remediation retains local loopback binding, private MySQL networking, credential mounts and private volumes. An actual Kestrel HTTPS connection with a temporary self-signed test certificate returned 201/200/200 for registration, login and `/api/me`. Both cookies retained their `__Host-` prefixes, Secure, HttpOnly and Path=/, omitted Domain and carried their expected Lax and Strict policies. The HTTPS logs had zero matches for the checked synthetic credentials. No Inspector endpoints or traces were introduced.

## K. Independent Build and Test Results

Verification used Windows 11 x64 for Node and Chrome and Linux amd64 with the pinned .NET SDK 10.0.404, ASP.NET Core 10.0.15, Oracle EF provider 10.0.12, Engine 29.8.0, Compose 5.5.1 and actual MySQL 8.4.13 for the app and integration suite. The old disposable control was `afterform-p3-remold4c9a5e21` on 5233 and the corrected disposable project was `afterform-p3-rem7e61c4a2` on 5234. Each used distinct credentials and volumes. Because the daemon's automatic address ranges were occupied, a scratch-only Compose override assigned unused private database/frontend subnets. No existing application, reviewer, database or volume was changed.

The Compose commands below use `$compose = @('-f', 'compose.yaml', '-f', $ipamOverride, '-p', $project)` for the corresponding scratch project, or equivalent absolute paths in the browser runner. The final no-cache build restored all three dependency graphs in locked mode, compiled in Release mode with zero warnings or errors and published. Fresh migration and idempotent rerun both applied only `20261201191241_InitialFoundation`. Direct authenticated catalog inspection confirmed `CHAR(36) ascii_bin` identifiers and a 768-byte title key prefix followed by the full UUID. The pinned EF tool found no model changes.

| Executed command | Exit | Passed / failed / skipped | Evidence |
|---|---:|---|---|
| `docker compose @compose config --quiet` | 0 | Configuration | Old and corrected projects. |
| `docker compose --progress plain @compose build app` | 0 | Control build | Unchanged pre-remediation source. |
| `docker compose --progress plain @compose --profile verification build --no-cache app verify` | 0 | Clean build | Locked restore, Release build and publish. |
| `docker compose @compose up -d --no-build --wait --wait-timeout 100 app` | 0 | Lifecycle | Fresh DBs, migrators exit 0, healthy apps. |
| `docker compose @compose run --rm --no-deps migrate` | 0 | Lifecycle | Corrected database was already up to date. |
| `dotnet tool restore && dotnet ef migrations has-pending-model-changes --project src/Afterform.Web --configuration Release --no-build` | 0 | Model check | Corrected verification image, read-only pinned tool manifest. |
| `docker run --rm afterform-p3-rem7e61c4a2-verify:phase3 test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 22 / 0 / 0 | Existing 21 plus one new case, 2 s. |
| `docker compose @compose --profile verification run --rm --no-deps verify` | 0 | 42 / 0 / 0 | Live .NET and MySQL, existing 38 plus four new cases, 7 s. |
| `node --test tests/contract/dotnet-auth-outage.mjs` with old loopback target | 1, expected | 0 / 1 / 0 | 19 observations, 9 unhandled failures, 1 sanitized diagnostic. |
| `node --test tests/contract/dotnet-auth-outage.mjs` with corrected loopback target | 0 | 1 / 0 / 0 | Same 19 observations, 0 unhandled failures, 5 sanitized diagnostics, about 35 s. |
| `node --test tests/contract/dotnet-auth-cases.mjs` | 0 | 21 / 0 / 0 | 20 portable HTTP cases plus one parent. |
| `node --test tests/contract/dotnet-auth-rates.mjs` | 0 | 1 / 0 / 0 | Existing known/unknown and IP lockout test. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js` | 0 | 2 / 0 / 0 | Existing .NET Chrome auth and restart flow and six Hash Lab digests. |
| `docker compose @compose run -d --no-deps --name $oneOff -p 127.0.0.1:5235:8443` with a read-only temporary certificate, `ASPNETCORE_URLS=http://+:8080;https://+:8443` and the Local HTTPS origin, then `Invoke-WebRequest -SkipCertificateCheck` on the three auth operations | 0 | HTTPS probe | 201/200/200, expected cookie flags and zero sampled credential matches in logs. The one-off was stopped afterward. |
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache $cache` | 0 | Dependency setup | 78 packages in the scratch copies. |
| `npm.cmd test` | 0 | 214 / 0 / 0 | 46 existing suites, 12.736 s. |
| `npm.cmd run check` | 0 | Static check | TypeScript emitted no diagnostics. |
| `npm.cmd run e2e` | 0 | 13 / 0 / 0 | Existing Express Chrome suite on free port 3200, 22.0 s. |
| `git diff --check` | 0 | Repository check | No tracked diff diagnostics. |

Browser scratch TEMP/TMP was outside Playwright's managed result tree. The corrected app was restarted between suites sharing IP-rate windows. The additional outage isolates MySQL intentionally even when a healthy browser flow would otherwise wait to recover. An initial clean compile caught a range-variable name conflict that was corrected before the successful final no-cache build.

## L. Files Added or Modified

- Authentication and logging updated `src/Afterform.Web/Program.cs`, `src/Afterform.Web/Auth/{AuthCookies,AuthHttp,AuthState}.cs` and `src/Afterform.Web/Data/PortalPersistence.cs`.
- Security verification added `tests/contract/dotnet-auth-outage.mjs` and extended `tests/Afterform.IntegrationTests/{AuthHttpTests,AuthStateTests}.cs` and `tests/Afterform.UnitTests/AuthSecurityTests.cs`.
- Documentation updated `AUTH_IMPLEMENTATION.md` and `RECOVERY_AND_CONCURRENCY.md` in this directory and added this report. The original Developer report and independent Reviewer report remained byte-identical.

Final Git state was `main...origin/main` at the original HEAD, 14 unstaged tracked modifications, 88 untracked files and no staged entries. Ten inherited files changed within scope and 284 inherited files matched their original hashes. No branch switch, Git history or index mutation, or repository cleanup was performed.

## M. Remaining Risks and Deferred Work

- The Local instance still permits unauthenticated registration to perform PBKDF2. The scoped fix preserves the approved registration responses and loopback trust assumptions. Registration admission, proxy-aware limits and multi-instance state require deployment hardening and contract review before external exposure. Current rate handling remains scoped to login and recovery.
- Production key-ring encryption at rest, managed HMAC rollover, externally trusted TLS and production proxy configuration need separate operational verification. External recovery delivery remains pending. Local cookie transport and browser recovery evidence apply to the isolated test profile.
- Query shape and HTTP error parity reduce invalid-proof work asymmetry. Physical database timing, contention and deployment latency remain variable. Native Windows and ARM64 app execution remain outside this verification.

## N. Readiness for Independent Re-Review

The reproduced P0 behavior is resolved on the pinned ASP.NET Core host. The signed-in API error boundary, public-route isolation, readiness and diagnostics passed under a controlled MySQL stop and recovery. Role issuance and recovery proof parity passed, with the verified Phase 3 cryptography, real database concurrency, browser and Express regressions preserved. Advancement requires independent Phase 3 re-review and a separate coordinator decision.

**READY FOR INDEPENDENT PHASE 3 RE-REVIEW**
