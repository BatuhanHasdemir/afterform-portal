# AFTER/FORM — PHASE 4 FINAL ASYNC MOUNT INDEPENDENT RE-REVIEW REPORT

## A. Executive Verdict

**The asynchronous form-mount blocker is fixed.** Installed Chrome preserved the focused field, existing text, caret or selection, form connectivity and node identity when the optional Inspector arrived. Registration and valid sign-in each issued one intended POST and returned HTTP 201 and 200 respectively. The same delayed-input assertions failed twice against the byte-verified old runtime, at the point where editing state had to survive mount.

All 18 mount tests, nine focused repeat executions, 15 privacy/accessibility tests and both nine-case inherited ASP.NET Core Chrome runs passed on the corrected host. Three further cold, cache-disabled login attempts preserved the selected text and submitted successfully. The .NET/MySQL and Node/Express regressions passed. The original retention, synthetic-only Instructor and replay boundaries remained in effect. No blocking finding remains in the independently exercised scope. Formal advancement belongs to the project coordinator.

Reviewed on **3 December 2026** as a single independent Reviewer. [Previous independent blocker](REVIEWER_RECHECK.md#p-remaining-risks-and-assigned-phases) · [Developer mount remediation](MOUNT_REMEDIATION_REPORT.md)

## B. Repository Preservation and Change Inventory

I began on `main` at `763da4424e3419d118454d1d319cb22d536baa81`. Git showed **35 unstaged tracked modifications, 113 untracked paths and an empty index**. The isolated source copy included all **321 tracked and non-ignored untracked files** with verified SHA-256 hashes. Against the preceding independent 318-file input manifest plus its completed recheck report, **314 matched, five changed and two were added**. No baseline path was missing.

| Scope | Independently verified difference |
|---|---|
| HTML | `web/login.html`, `web/register.html`, `web/forgot-password.html` and `web/reset-password.html` wrap their existing content in a parser-created `.auth__primary`. Existing fields, labels and autocomplete attributes were preserved. |
| Inspector JavaScript | `web/js/inspector/panel.js` appends only its own disclosure to the host. The auth controllers, importer, privacy event guards, recorder and CSS are byte-identical to the independent baseline. |
| Added paths | `tests/e2e-dotnet/inspector-mount.spec.js` and `docs/phases/phase-04/MOUNT_REMEDIATION_REPORT.md`. |
| Preserved scope | Earlier reports and decisions, ASP.NET Core authentication, middleware, SQL and migrations, OpenAPI, Docker configuration and the existing regression suite all match the prior baseline. No Phase 5 API or auth telemetry change appeared. |

The Developer’s old manifest matched all 318 previous independent source inputs. The Developer’s retained final build manifest matched 319 current paths. The discrepancies were the final mount test file and current mount remediation report. I built and tested the exact 321-file working-tree snapshot, including the current test. The only new repository path from this re-review is this report. All 321 starting hashes, branch, HEAD and index were checked after writing it. [Developer scope](MOUNT_REMEDIATION_REPORT.md#b-repository-baseline-and-change-inventory) · [Canonical API contract](../../openapi.yaml)

## C. Original Focus-Loss Finding and Current Architecture

Previously, resolving the lazy import created a detached `.auth__primary`, moved all auth host children into it and reattached that wrapper. Chrome could move focus to BODY during the detachment even though the same input object survived. Characters typed afterward then missed the field. The current parser creates the wrapper before the import resolves. The mount does `host.append(shell)`, creating a sibling disclosure under the stable `.auth` host. Auth forms keep the same parents through mount, and there is no programmatic focus repair. The page controllers continue to own form validation, submission and response handling. [Optional importer](../../../web/js/inspector/mount.js#L9) · [Current sibling mount](../../../web/js/inspector/panel.js#L302)

| Finding | Status | Independent Evidence | Remaining Risk | Blocks Phase 5 |
|---|---|---|---|---|
| Late optional mount dropped auth focus and keystrokes. | **VERIFIED FIXED** | Stable source structure in all four pages, delayed real Chrome editing and outcomes, nine focused repeats, cold throttled input and selections, and an old-runtime negative control. | Native OS input, physical mobile keyboards and wider browser matrix remain outside the tested profile. | No |
| Optional mount could prevent ordinary form editing and submission. | **VERIFIED FIXED** | Five module-failure cases with expected responses and one POST each, plus native Tab and post-disposal editing. | Future entry points should create their stable page wrapper and keep ownership of their own form. | No |
| Previously fixed close/expiry privacy or replay behavior could regress with sibling mounting. | **VERIFIED FIXED** | Fifteen separate privacy/accessibility/browser checks, exact deadline and browser restoration checks, no API traffic during replay. | Future authorized server projections require the same rendering and retention controls. | No |

The current conditions are supported by independent runtime checks and source inspection. Developer findings were used to choose negative controls and provide historical context. Wider deployment or platform claims were not independently verified.

## D. Form Connectivity and DOM Stability

The four HTML documents contain the form in their initial primary wrapper. On the auth pages, mount appends the disclosure only. Inspector-local events attach to its summary, recorder, auxiliary controls and modal. The app’s existing form listeners stay on the untouched form. The browser check found one form and exactly two direct host children once mounted. In the delayed tests, Chrome matched the existing form and input handles, verified the input remained connected and focused, observed no blur, and compared ending values and scroll position. The additional cold run monitored form and field removal with a MutationObserver.

The stable wrapper also contains existing validation notices, auxiliary links and recovery success/error regions. In a separate delayed-load check, existing required-field errors and the focused invalid input survived mount. Disposal left the field editable. Invalid input issued zero auth POSTs. HTML attributes and controller behavior were preserved. The optional disposal path removes the Inspector shell and its own listeners. The Tab test removed the mounted Inspector while the original password field still held focus and accepted further typing. The prior lifecycle cleanups operate on the sibling view. [Login markup](../../../web/login.html#L23) · [Registration markup](../../../web/register.html#L23) · [Forgot-password markup](../../../web/forgot-password.html#L23) · [Reset markup](../../../web/reset-password.html#L25) · [Inspector disposal](../../../web/js/inspector/panel.js#L341)

## E. Deterministic Registration and Login Focus Tests

The focused tests hold only `/js/inspector/panel.js`. Actual keyboard input delivers four characters while the request is held, then the module is released. The expected assertions cover object identity, connectivity, same form, active element, blur count and scroll position. They compare the complete value after real keyboard input continues following mount. The password test also verifies both caret endpoints. Private fixture values are compared in memory. The submit step counts matching network POSTs and checks the actual response.

| Controlled module delay | Independently observed result |
|---|---|
| Registration email | Typing continued in the same field with no refocus after mounting, resulting in one registration POST and HTTP 201. |
| Invalid sign-in email | Complete input reached the existing form and one login POST returned HTTP 401. |
| Valid sign-in password | The existing seeded fixture’s caret and text survived loading. One login POST returned HTTP 200. |
| Focused repeats | Three additional executions of each of the above cases passed, for nine focused repeat runs. |

Each delayed case also compared the rendered HTTP status in the opened Inspector. The old runtime failed the same early editing-state assertion in both selected email cases. [Shared deterministic assertions](../../../tests/e2e-dotnet/inspector-mount.spec.js#L14) · [Old control evidence in J](#j-old-code-negative-control)

## F. Real Chrome Network Throttling

I used installed Chrome **158.0.8127.89**, new browser contexts, disabled cache and the CDP profile of **290 ms latency, 80,000 bytes/s download and 32,000 bytes/s upload**. The independent cold run used neither Playwright routing nor an artificial module hold. It waited for the real panel request to start, then delivered the initial password keystrokes and selected a middle range before the disclosure had mounted. All three attempts satisfied that precondition. The natural module request completed in each attempt.

The same input and form remained connected. The selection endpoints, active element and scroll position were unchanged. There was no blur and the removal observer found no detach. The next key replaced exactly the selected range without a refocus, the caret advanced correctly and the remainder of the credential reached the same field. Enter then submitted one login POST per attempt and each returned HTTP 200. The separately executed repository mount suite also passed its unintercepted cold-load test. No attempt completed the mount before the initial typing in the three supplemental executions. [Repository cold-load test](../../../tests/e2e-dotnet/inspector-mount.spec.js#L76)

## G. Recovery Forms and Optional Module Failure

The five aborted-module browser cases held the optional request while editing and then failed that request. The input remained active, the form handle was retained, complete keyboard input was accepted and each expected POST occurred once. The five controlled-delay cases exercised the same routes while the module resolved normally after release.

| Form and outcome | Controlled delay | Optional module deliberately failed |
|---|---:|---:|
| Register | 201, one POST | 201, one POST |
| Invalid sign-in | 401, one POST | 401, one POST |
| Valid sign-in | 200, one POST | 200, one POST |
| Forgot password | 202, one POST | 202, one POST |
| Reset with intentionally fictional proof | 400, one POST | 400, one POST |

The existing Chrome suite also completed a real Local recovery flow, cleared the reset query string immediately after parsing, accepted the new password and verified prior session revocation. It ran with private artifact capture disabled and passed twice. The normal success, validation and rejection outcomes still belong to the original forms. [Delayed and unavailable form cases](../../../tests/e2e-dotnet/inspector-mount.spec.js#L14) · [Inherited real recovery path](../../../tests/e2e-dotnet/auth.spec.js#L76)

## H. Caret, Selection, Keyboard and Composition

The password delay checks verified both caret endpoints immediately after mounting. The unintercepted cold run verified a noncollapsed selection and subsequent replacement without refocusing. The Chrome Tab/Shift+Tab case kept native email-to-password navigation and allowed continued typing after disposal of the optional panel. The supplemental cold check submitted by Enter. The focused-field and scroll checks passed at the as-mounted boundary.

Both the repository test and my separate CDP run exercised Japanese composition in Chrome. The independent run observed composition start before the delayed mount, then verified no blur or premature composition end after the Inspector appeared. The same input committed the expected characters. This establishes the exercised Chromium composition path. Native Windows IME candidate handling, operating-system autofill behavior, physical mobile keyboards and a full assistive-technology matrix remain unverified. [IME test](../../../tests/e2e-dotnet/inspector-mount.spec.js#L95) · [Tab and disposal test](../../../tests/e2e-dotnet/inspector-mount.spec.js#L131)

## I. Repeated Browser Runs and Intermittent Failure Assessment

| Corrected run | Pass / fail / skip | Timing and distinction |
|---|---:|---|
| Complete new mount suite | 18 / 0 / 0 | 21.3 s, controlled delay/failure, unintercepted throttling, IME, responsive layout and keyboard disposal. |
| Focused controlled-delay repeats | 9 / 0 / 0 | 14.2 s, three additional runs of registration email, login email and login password. |
| Previous privacy/accessibility suite | 15 / 0 / 0 | 16.4 s, real browser observations, retention, Instructor isolation, accessibility and language checks. |
| Inherited ASP.NET Core run 1 | 9 / 0 / 0 | 35.9 s, normal loading and existing targeted fault scenarios. |
| Inherited ASP.NET Core run 2 | 9 / 0 / 0 | 37.5 s, same files on the reviewer stack after a scoped app restart. |
| Independent cold loading | Three attempts succeeded | Chrome network shaping only. Three valid login POSTs total. |

No corrected authentication mount or inherited-browser execution failed. The previous review’s pre-POST failures were not reproduced on the corrected host. The old negative-control failures below were a separate run. [New mount tests](../../../tests/e2e-dotnet/inspector-mount.spec.js) · [Prior intermittent evidence](REVIEWER_RECHECK.md)

## J. Old-Code Negative Control

I created a second isolated source snapshot from the verified preceding reviewer manifest and copied in only the current regression spec as test input. Its separate Compose project `afterform-p3-remp46a716c89` on loopback 5275 used new disposable resources. Its image ID matched the previous independently built runtime image. Hashes of the actual HTTP-served login, registration and panel assets matched the preserved pre-fix files byte-for-byte.

The same focused delayed registration-email and login-email tests ran against that control with equivalent assertions and exit **1**. Both reported expected true and received false on the joint connected/identity/focused/no-blur/scroll-stability assertion, before their form submission. In this review, a separate unintercepted Chrome run on the old runtime again confirmed focus moving to BODY with cache disabled and 290 ms latency. This isolates the failed editing-state branch of the combined assertion. The two old-control failures are expected and separate from the zero failures on corrected code. [Current assertion](../../../tests/e2e-dotnet/inspector-mount.spec.js#L56) · [Previously isolated focus loss](REVIEWER_RECHECK.md#p-remaining-risks-and-assigned-phases)

## K. Privacy and Replay Regression

The 15-case suite passed real 401/409 same-task close, 31-minute closed retention, open expiry, delayed callbacks, replacement, Instructor isolation and replay, including privacy surface assertions on hidden and detached DOM. Module and test changes leave the recorder’s generation and expiry policy intact. A supplemental Chrome run observed the live status at 29:59.999, its removal at 30:00.000, and no return at 31 minutes or after a manual step. Native Space closed the disclosure and removed its existing live subtree in the same event. Real back/forward-cache restoration brought back the page without restoring the trace.

The separate Inspector activity observer found zero API requests during replay in the live-outcome scenario. The inherited reset case issued one real POST and kept that count through replay. Instructor remained synthetic-only. Disposal discarded the sibling subtree without touching the form, and overlapping callbacks did not restore earlier captures. [Privacy scenarios](../../../tests/e2e-dotnet/inspector-remediation.spec.js#L49) · [Recorder generation and expiry](../../../web/js/inspector/timeline.js#L38) · [Discard and disposal](../../../web/js/inspector/panel.js#L281)

## L. Cryptographic, Accessibility and Layout Preservation

Standard native primitives independently matched the two fictional reset keys and both full PBKDF2-HMAC-SHA512 U1/U2/XOR/truncation chains. Registration’s distinct salt results, HMAC-SHA256 RFC vector, SHA-256 schedule and all 64 compression rounds also matched the preserved reference computations. The inherited Hash Lab still displayed the six comparisons. The Inspector slider reached rounds 0 and 63 in Chrome. Stable source hashes also covered the event schema, disclosure calculations, teaching copy and source labels. The privacy/accessibility suite passed Play/Pause focus, timeline navigation, contrast, English/Turkish display and the distinction between CSRF pair renewal and HMAC key rollover. Its Mobile Menu text/icon contrast was **14.02:1 to 17.77:1** with **3.44:1 to 4.00:1** border-to-surface contrast across the recorded states. [Teaching fixtures](../../../web/js/inspector/examples.js) · [Accessibility and locale tests](../../../tests/e2e-dotnet/inspector-remediation.spec.js#L235) · [WCAG 2.2 text contrast](https://www.w3.org/TR/WCAG22/#contrast-minimum)

Installed Chrome synthetic-only layouts showed the sign-in form and Inspector side by side at 1365 px dark, with measured visual widths of 560 and 537 CSS pixels. At 390 px light/dark, 680 px light and 320 px light the Inspector remained below the form. Document width equaled viewport width at all five settings. Keyboard focus was visible, controls remained separate, technical detail expanded within the available width and Instructor Escape restored launcher focus. The browser geometry checks measured one form and the sibling disclosure. [Responsive grid](../../../web/css/pages/inspector.css#L145) · [Repository layout tests](../../../tests/e2e-dotnet/inspector-mount.spec.js#L111)

## M. Independent .NET/MySQL/Browser Test Results

The main reviewer project was `afterform-p3-remp4c4d5736c` on `127.0.0.1:5273`. The old control used `afterform-p3-remp46a716c89` on `127.0.0.1:5275`. Both used new test-owned credentials and named volumes. The main app/db labels, service labels, four volume labels and exact published port were verified before running the outage regression. The inspected Developer project was `afterform-p3-remp44db7c985`. Its resources and prior Reviewer projects were preserved. Network-pool limits called for scratch-only IPAM with unused /28 blocks in `10.227.244.0/24`.

Docker Engine 29.8.0 and Compose 5.5.1 ran on Linux amd64. The pinned build reported SDK 10.0.404, ASP.NET Core and runtime 10.0.15, and MySQL 8.4.13. Windows used Node 24.21.0, npm 11.19.0 and Chrome 158.0.8127.89. Browser screenshots, traces and videos were disabled for credential-bearing flows, with outside-checkout TEMP/TMP, runner outputs and fixture storage. Synthetic-only screenshot evidence from the blank login view was kept privately. Express trace was explicitly disabled.

Here `@compose` expands to `-f <current-snapshot>/compose.yaml -f <reviewer-IPAM> -p afterform-p3-remp4c4d5736c`. `PW` means `npx.cmd --no-install playwright test -c playwright.dotnet.config.js`. Each browser output flag selected a separate scratch path. The old row ran from its old source snapshot with its own project and base URL.

| Executed command | Environment | Exit | Pass / fail / skip | Independent result |
|---|---|---:|---|---|
| `docker compose @compose config --quiet` | Linux-backed Docker Compose | 0 | — | Valid isolated configuration. |
| `docker compose --progress plain @compose --profile verification build --no-cache app verify` | Pinned .NET images | 0 | — | Locked restore of all three projects, Release build with 0 warnings/errors, runtime publish. |
| `docker compose @compose up -d --no-build --wait --wait-timeout 100 app` | Fresh real MySQL and ASP.NET Core | 0 | — | One-shot migration succeeded, liveness and readiness both 200. |
| `docker compose @compose run --rm --no-deps migrate` | Same reviewer MySQL | 0 | — | Idempotent repeat. Actual history contained `20261201191241_InitialFoundation` from EF 10.0.15. |
| `dotnet tool restore && dotnet ef migrations has-pending-model-changes --project src/Afterform.Web --configuration Release --no-build` | Pinned SDK image, read-only manifest bind | 0 | — | Pinned EF tool 10.0.15, no model drift. |
| `docker run --rm --network none "$project-verify:phase3" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | Linux SDK | 0 | 22 / 0 / 0 | 2 s. |
| `docker compose @compose --profile verification run --rm --no-deps verify` | Linux SDK, real MySQL and ASP.NET Core HTTP | 0 | 42 / 0 / 0 | 10 s. |
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache <prior-review-npm-cache> --prefer-offline` | Windows | 0 | — | Installed 78 locked packages in the reviewer snapshot. |
| `npm.cmd test` | Windows Node/Express | 0 | 227 / 0 / 0 | 46 suites, 12.65 s. |
| `npm.cmd run check` | Windows TypeScript | 0 | — | No diagnostics. |
| `npm.cmd run e2e -- --trace off --output "$root/express-results"` | Express Chrome, local port 3200 | 0 | 13 / 0 / 0 | 23.6 s. |
| `PW inspector-mount.spec.js --output "$root/mount-results"` | ASP.NET Core Chrome | 0 | 18 / 0 / 0 | 21.3 s. |
| `PW inspector-mount.spec.js -g 'delayed register-email\|delayed login' --repeat-each=3 --output "$root/focused-repeat-results"` | ASP.NET Core Chrome | 0 | 9 / 0 / 0 | 14.2 s. Three additional runs per critical controlled-mount case. |
| `PW inspector-remediation.spec.js --output "$root/privacy-results"` | ASP.NET Core Chrome | 0 | 15 / 0 / 0 | 16.4 s. |
| `PW auth.spec.js inspector.spec.js --output "$root/existing-1-results"` | ASP.NET Core Chrome | 0 | 9 / 0 / 0 | 35.9 s. |
| `PW auth.spec.js inspector.spec.js --output "$root/existing-2-results"` | ASP.NET Core Chrome | 0 | 9 / 0 / 0 | 37.5 s on a fresh reviewer app process. Same nine scenarios rerun. |
| `PW inspector-mount.spec.js -g 'delayed register-email\|delayed login-email' --output "$root/old-negative-results"` | Byte-verified old runtime, separate old source snapshot | 1, expected | 0 / 2 / 0 | Both editing-state assertions failed as intended. |
| `node --test tests/contract/dotnet-auth-cases.mjs` | Windows Node and ASP.NET Core | 0 | 21 / 0 / 0 | 20 applicable HTTP cases and their parent, 2.53 s. |
| `node --test tests/contract/dotnet-auth-rates.mjs` | Windows Node and ASP.NET Core | 0 | 1 / 0 / 0 | 3.12 s. |
| `node --test tests/contract/dotnet-auth-outage.mjs` | Real isolated MySQL interruption | 0 | 1 / 0 / 0 | 19 independent HTTP observations inside one registered test, 35.97 s. |
| `node reviewer-cold-focus.mjs` | Installed Chrome/CDP, reviewer scratch | 0 | — | Three unintercepted cold passes plus controlled Japanese composition. |
| `node reviewer-validation.mjs` | Installed Chrome, reviewer scratch | 0 | — | Existing form errors and continued focused-field editing survived controlled mount and disposal. |
| `node reviewer-privacy.mjs` | Installed Chrome, reviewer scratch | 0 | — | Exact retention boundary, same-event keyboard close, real BFCache and stale-generation verification. |
| `node reviewer-layout.mjs` | Installed Chrome, reviewer scratch | 0 | — | Five real viewports; Inspector presentation, technical controls and focus. |
| `node reviewer-vectors.mjs` and `node reviewer-reset-vectors.mjs` | Windows Node, reviewer scratch | 0 | — | Independent crypto, 64 compression rounds and negative-envelope checks. |
| `node reviewer-old-throttled.mjs` | Installed Chrome/CDP, old runtime control | 0, expected detector | — | With the same uncached throttle, the old page lost the focused password input when the module mounted. |

The new 18-case, existing 9-case and privacy 15-case suites were separate executions. The focused and repeated runs intentionally overlap their relevant full suites and do not represent new cases. [Browser configuration](../../../playwright.dotnet.config.js) · [Pinned Docker stages](../../../Dockerfile) · [Integration suite](../../../tests/Afterform.IntegrationTests/Afterform.IntegrationTests.csproj)

## N. Security and Data Preservation

All 19 live outage observations matched. Both signed-in and guest public content, static JavaScript and liveness stayed available. Readiness reported 503 while the review-owned MySQL container was stopped, and database-dependent requests received sanitized errors. The harness found five sanitized fault events, zero unhandled events, no raw fault signature and no fixture secret matches. Restarting the reviewer database restored readiness and the original valid session. The inherited browser runs and integration suite separately checked revoked-session rejection, authoritative role assignment, recovery single use and CSRF behavior. [Signed-in MySQL test](../../../tests/contract/dotnet-auth-outage.mjs) · [Approved Phase 3 security baseline](../phase-03/PHASE_DECISION.md)

Only the two new review projects and their own disposable data were used. The original source, test files, previous Developer and Reviewer reports and prior decisions were preserved byte-for-byte. Existing Developer/Reviewer and unrelated project resources and data were left intact. No owned outage operation targeted a pre-existing database, volume or port.

## O. Remaining Risks and Deferred Work

| Severity or scope | Evidence and impact | Responsible phase | Blocks Phase 5 |
|---|---|---|---|
| P2 coverage. Native desktop IME, platform autofill, physical mobile input and broader assistive technology | Installed Chrome viewport emulation, keyboard and CDP composition passed. The native device and OS-specific integration paths require separate coverage. | Future platform QA and Phase 7 classroom/accessibility preparation. | No |
| Future scope. Deployment | External recovery delivery, production key custody, shared throttling and multi-instance deployment remain outside this Local review. | Phase 6. | No |
| Future scope. Larger Inspector projections | New browser or authorized server projections need explicit sizing, authorization, retention and source attribution. | Phase 5. | No |

There is no unresolved P0 or P1 finding in the independently exercised Phase 4 scope.

## P. Phase 5 Readiness

Static page wrappers provide a stable place for optional Inspector siblings. The page owns form interaction and authorization, and the Inspector owns trace capture, presentation and disposal. The existing mount, synthetic teaching content and browser observation can be extended without moving a live upload or integrity form. Any new server projection requires its own approved schema, ownership and bounds on size and lifetime. Phase 5 implementation and the coordinator’s formal decision remain separate. [Phase 5 handoff](PHASE_5_READINESS.md) · [Approved Inspector design](../phase-01/SECURITY_INSPECTOR_DESIGN.md)

## Q. Final Reviewer Verdict

Independent delayed-module and cold-network Chrome tests verified preserved focus, typing, selection, connectivity and submission. Optional failure and disposal preserved editing and normal auth outcomes. Both inherited browser runs and the security regressions passed, and the prior privacy and replay protections still hold. The prior mount blocker is resolved. Formal advancement belongs to the project coordinator.

**APPROVED — READY FOR PHASE 5**
