# AFTER/FORM — PHASE 4 INDEPENDENT SECURITY INSPECTOR RE-REVIEW REPORT

## A. Executive Verdict

**The blocking closed-DOM retention defect is fixed on the reviewed Chrome host.** Closing the live Inspector removed the selected detail, status and both browser timeline rows for real HTTP 401 and HTTP 409 outcomes before the closing interaction completed. A separate deterministic Chrome test saw the live 401 at 29:59.999 and verified it was gone at 30:00.000. A closed disclosure remained clean after 31 minutes and reopening. Real back/forward-cache restoration, delayed completion, replacement and explicit disposal did not restore discarded observations.

The revised reset vectors recomputed independently byte for byte. The mobile Menu text and icon measured at least 14.02:1 against the rendered opaque button surface. Play and Pause kept the same focused element at 390 and 1365 px. The required suites each achieved a complete pass. An initial and a targeted inherited-browser run also hit local form validation before their intended auth POSTs.

**Phase 4 still requires changes.** Independent Chrome checks proved a separate, inherited Inspector mount issue. If the optional module arrives while a registration or sign-in input is focused, it reparents the existing form and drops focus to BODY. The next keystrokes miss the field, leaving local validation to prevent submission. A real throttled-browser run reproduced the focus loss without request interception. This breaks the requirement that the optional Inspector leave the ordinary authentication flow usable. The project coordinator owns formal advancement.

Reviewed on **3 December 2026** by a single independent Reviewer. [Original finding register](REVIEWER_REPORT.md#r-findings-and-risk-register) · [Developer remediation](REMEDIATION_REPORT.md)

## B. Repository and Remediation Inventory

The starting branch was `main` at `763da4424e3419d118454d1d319cb22d536baa81` with **31 unstaged tracked changes, 110 untracked paths and an empty index**. The isolated source copy contains all **318 tracked and non-ignored untracked files** with verified SHA-256 hashes. The preceding independent 315-file manifest and the saved original Reviewer report identify the complete 316-file baseline. **301 files matched, 15 changed and 2 were added.** No inherited path was missing.

| Area | Delta against the independent Phase 4 baseline |
|---|---|
| Inspector | `web/js/inspector/{panel,timeline,examples,detail,copy}.js` changed. The protocol allowlist, observer and optional mount adapter were preserved. |
| Shared frontend | `web/css/components.css`, `web/js/components/header.js`, `web/js/core/theme.js` and `web/js/i18n/{en,tr}.js` changed. |
| Test sources | `tests/unit/inspector.test.js` and `tests/unit/theme.test.js` changed. `tests/e2e-dotnet/inspector-remediation.spec.js` was added. |
| Documentation | `EDUCATIONAL_CRYPTO_EXAMPLES.md`, `EVENT_SCHEMA_AND_PRIVACY.md` and `INSPECTOR_IMPLEMENTATION.md` changed. `REMEDIATION_REPORT.md` was added. |
| Preserved and out of scope | The original Reviewer report, original Developer report, prior decisions, API contract, ASP.NET Core application and migrations, Docker files and previous Playwright suites matched the old baseline. No Phase 5 upload, integrity, media, administration or authentication telemetry functionality appeared. |

The Developer’s retained original manifest matched all 315 old input hashes. Its corrected manifest matched 317 of 318 current files. The only differing file was the remediation Markdown report. The independent build used the current 318-file snapshot, including the exact current executable inputs. Existing Developer and previous Reviewer containers and volumes were preserved. The only new Git path is this report. All 318 starting hashes, the branch, HEAD and index were checked after writing it. [Architecture](../../ARCHITECTURE.md) · [OpenAPI](../../openapi.yaml) · [Original scope evidence](REVIEWER_REPORT.md#b-repository-and-scope-preservation)

## C. Original Findings vs. Current Results

| Original Finding | Current Status | Independent Evidence | Remaining Risk | Blocks Phase 5 |
|---|---|---|---|---|
| P1, blocking. Closed DOM kept live data and outlasted the lifetime. | **VERIFIED FIXED** | Same-task DOM reads after real 401/409 close, active 30-minute boundary, 31-minute closed DOM, stale callback, history restore and disposal. | Follow the same lifetime and render disposal contract for Phase 5 projections. Browser timers execute when the page is scheduled. | No |
| P1. Reset fixture changed only the salt. | **VERIFIED FIXED** | Distinct old/new UTF-8 passwords and 16-byte salts independently recomputed with native HMAC and PBKDF2. Both locales rendered the matching keys and the replacement PRF input. | Keep the public fictional inputs and live parameter profile distinct. | No |
| P1. Mobile Menu was approximately 1.26:1. | **VERIFIED FIXED** | 320/390/680 px installed Chrome contrast, direct fragment, scroll and in-place theme changes. Opaque rendered background matched sampled pixels. | Broader browser/platform contrast coverage is deferred. | No |
| P2. Activating Play sent focus to BODY. | **VERIFIED FIXED** | 390/1365 px keyboard, same node through name changes, playback completion, no viewport shift during Play/Pause and working reduced-motion regression. | Wider assistive-technology matrix remains Phase 7. | No |
| P2. Incomplete Turkish copy and unclear CSRF rotation. | **VERIFIED FIXED** | Two Chrome locale scenarios, both live language switches, translated detail and Instructor checks. Source matched the approved bounded rollover. | Classroom terminology refinement remains Phase 7 work if requested. | No |

All five original findings are fixed within the verified scope. The separate form-mount finding in P blocks Phase 5. Runtime status in this table comes from independent execution. The middleware and extension scope were also checked by source/hash inspection. The Developer old-code run is historical evidence. Cookie/key custody and broad browser/platform behavior were outside current independent verification.

## D. Rendered DOM Privacy Lifecycle

The disclosure’s normal activation now discards the previous view before setting `open` to false. A native keyboard-generated click follows the same listener. The view stops playback and resets its player/index and live ID. It empties the live region, timeline and selected detail, then removes the subtree. Recorder discard clears both auth and companion CSRF streams and invalidates their generation. This closes the original gap where the recorder cleared behind an open-only render check. [View purge](../../../web/js/inspector/panel.js#L84) · [Discard and disclosure activation](../../../web/js/inspector/panel.js#L281)

The single scheduled expiry belongs to the current recorder capture. Any replacement or discard cancels that schedule and purges rendered trace state. The monotonic recorder deadline also gates both observation publishing and view reads, including callbacks arriving at or after expiry. When an open view expires, it starts over with public educational steps. Closed and detached markup are scrubbed. The programmatic open/remove fallback runs on MutationObserver delivery. The direct disclosure path is synchronous. Disposal disconnects the observer, aborts registered event listeners, unsubscribes from locale changes, removes the view and closes the modal. [Recorder](../../../web/js/inspector/timeline.js#L38) · [Expiry and disposal](../../../web/js/inspector/panel.js#L337)

## E. Independent 401/409 and 31-Minute Chrome Tests

| Test | Executed result |
|---|---|
| A. Real 401, immediate close | Chrome first saw HTTP 401, two browser rows and one live detail. After synchronous pointer-style activation, the next read in the same JavaScript task saw zero. My separate native Space test sampled the closed subtree during the same keyboard-generated click. It was already detached and had no live result. |
| B. Closed for 31 virtual minutes | Hidden DOM stayed clear, and keyboard reopening showed no old capture. Clear was disabled in the repository scenario. |
| C. Real 409, immediate close | A genuine duplicate registration first produced 409, two browser rows and one live card. Same-task inspection found no status, browser row, live card or attributed operation ID after close. |
| D. Deadline while open | The repository test passed at its configured duration. My independent paused-clock test anchored a real 401 to a fixed start and found the status at 29:59.999, an empty live surface at 30:00.000 and no live content at 31 minutes or after a subsequent step click. The synthetic first step and disabled Clear were also verified. |

The test helper extracts text and counts matching elements and attributes, so a collapsed or invisible subtree does not satisfy the assertion by itself. This was independent Chrome execution with disposable accounts and no credential captures. [Chrome retention cases](../../../tests/e2e-dotnet/inspector-remediation.spec.js#L49)

The preserved old snapshot matched the byte-identified input manifest. The original independent review had already observed old 401 and 409 retention, the light mobile contrast error and lost Play focus. I inspected the Developer’s historical control output and the current assertions. Three retention cases detected the old markup, the contrast case detected the former nonopaque surface, and the two focus cases detected loss of the active control. The affected historical build was not executed again during this review. [Prior independent report](REVIEWER_REPORT.md) · [Developer old-control record](REMEDIATION_REPORT.md)

## F. Expiry, Stale Callbacks and Navigation Safety

In Chrome E held an actual upstream 401 until after close. The normal login error still reached the form, while both the closed and reopened Inspector stayed clear. F showed an older 401 disappearing when the next real login started. Only the newer 200 and its session observation then rendered. The inherited form guard serializes real submissions. To verify the narrower renderer race, I independently exercised two callbacks in a real Chrome-mounted view without additional auth requests: the stale generation could not append before or after the newer result, and explicit disposal cleared even the held DOM element. The pure recorder tests also exercised stale callbacks and invalidation of both auth and CSRF streams. [Delayed and replacement scenarios](../../../tests/e2e-dotnet/inspector-remediation.spec.js#L119) · [Discard and expiry unit cases](../../../tests/unit/inspector.test.js#L100)

Chrome history navigation restored the actual page from its back/forward cache, confirmed by `pageshow.persisted`. The prior capture was absent. The repository test separately exercised page-hide/restore events, removal of the element and explicit clearing. A fully suspended renderer cannot run timers. An elapsed capture is rejected on the next recorder read or observation once execution resumes. Page exit drops the view before restoration, and the open active timer enforces the tested boundary. I did not wait through a physical machine sleep or independently qualify other engines’ scheduling behavior. [Page transition cleanup](../../../web/js/inspector/panel.js#L337) · [Expiry checks](../../../web/js/inspector/timeline.js#L63)

## G. Instructor Mode and Replay Isolation

After a real 401, the Instructor opened with only synthetic timeline entries, no browser card or status and no operation ID. Keyboard Escape restored focus to its opener. Closing and reopening the disclosure rebuilt a synthetic timeline. The isolated Chrome observer counted **zero API requests** while exercising direct step selection, previous/next, Play/Pause, Restart, Instructor activation and dismissal, and disclosure close/reopen on the standalone lesson. The repository test separately counted all API requests after a real browser outcome. The inherited Chrome regression preserved one intended reset POST through subsequent replay. [Instructor and replay checks](../../../tests/e2e-dotnet/inspector-remediation.spec.js#L178) · [Example-only recorder view](../../../web/js/inspector/timeline.js#L96)

The live CSRF refresh remained part of the original request client. The Chrome regression exercised rejection and one retry. The Inspector did not cancel or resubmit the delayed auth request, and the ordinary login form still reported its failure. The inherited renderer-fault case redirected a genuine successful registration through the normal path. The optional mount adapter and backend boundaries are unchanged by hash. A separate late-mount issue affects input before the first request. When the async module arrives, the panel moves existing form nodes into an initially detached wrapper. This dropped focus and intercepted users’ ability to finish typing in registration and sign-in. Section P includes the browser evidence and remediation gate. [Lazy Inspector load](../../../web/js/inspector/mount.js#L9) · [Form reparenting](../../../web/js/inspector/panel.js#L302) [Existing Chrome regressions](../../../tests/e2e-dotnet/inspector.spec.js) · [Optional mount adapter](../../../web/js/inspector/mount.js)

## H. Reset PBKDF2 Teaching Accuracy

I independently computed HMAC-SHA512 with the public fictional UTF-8 inputs and salts. For each example, the comparison covered `S || INT32_BE(1)`, all 64 bytes of U1 and U2, the complete XOR block and its first 32 bytes. Native `pbkdf2Sync` separately agreed with both complete outputs. The UTF-8 inputs were 18 and 21 bytes. The salts were both 16 bytes and the counter was the four-byte big-endian value `00000001`.

| Fictional vector | Salt (hex) | U1 and U2 prefixes | Independently verified 32-byte output |
|---|---|---|---|
| `classroom-original` | `202122232425262728292a2b2c2d2e2f` | `fdb9eed140d31b6c` / `c8786f9e943ffc46` | `35c1814fd4ece72ae95860ed6d22d996301c66372a444f972a1d016ce1eb0a4c` |
| `classroom-replacement` | `303132333435363738393a3b3c3d3e3f` | `5ca0a0afe2759f6b` / `24e8b174d048ea9b` | `784811db323d75f071a8dcf4b6a47ebbf53e3cacc7a0b7f22a8ee061c40f2d60` |

Both Chrome locales displayed the correct replacement block input and derived key before the commit step and the correct old/new keys at that step. The reset lesson explains the new password, fresh salt and new key, and illustrates proof consumption, the credential-version increment and revocation of earlier sessions. The state is labeled educational. Two iterations belong to the fictional examples. The separate public Identity configuration specifies 220,000 iterations with a 16-byte salt and 32-byte key. The registration same-password/different-salt fixture still recomputed to its two established outputs. [Reset fixture and calculator](../../../web/js/inspector/examples.js#L18) · [Rendered reset details](../../../web/js/inspector/detail.js#L103) · [PBKDF2 definition](https://www.rfc-editor.org/rfc/rfc8018.html#section-5.2)

## I. Mobile Menu Contrast

I measured computed foreground, icon and border colors in installed Chrome 158.0.8127.89 and sampled button-background pixels in synthetic-only screenshots. The opaque button surface matched its rendered pixels. These measurements compare text, icon and border to the button surface, including the formerly failing Security fragment and hero backdrop.

| State | Text / icon | Border against button |
|---|---:|---:|
| 320, 390 and 680 px light, fragment collapsed | 17.77:1 | 4.00:1 |
| 320, 390 and 680 px light, fragment expanded | 15.26:1 | 3.44:1 |
| 390 px dark, fragment or top expanded | 14.02:1 | 3.47:1 |
| 390 px dark, collapsed | 15.17:1 | 3.76:1 |
| 390 px light theme switch while the hero styling applies | 14.02:1 | 3.47:1 |
| 1365 px | Desktop navigation visible | Mobile Menu hidden |

The sampled local focus indicator and the text were visibly legible at the formerly failing state. Escape restored focus to the Menu button. Both theme changes in the open mobile Menu were applied as opaque foreground/background pairs. The changed theme code bypasses the view-transition cross-fade only in that open mobile state, with the pressed theme state updated after application. The boundary comparisons concern the enabled button and icon across the measured states. [Control styling](../../../web/css/components.css#L99) · [Theme switch](../../../web/js/components/header.js#L234) · [WCAG 2.2 text contrast](https://www.w3.org/TR/WCAG22/#contrast-minimum) · [WCAG 2.2 non-text contrast](https://www.w3.org/TR/WCAG22/#non-text-contrast)

## J. Keyboard Playback Focus

I reached Play with Tab at 390 and 1365 px, pressed Enter and tested element identity, actual active element, focus-visible outline and the accessible name Pause. Space paused on the same element with the name Play. Resuming and letting playback finish kept focus on the control. The keyboard playback actions preserved the viewport position. Restart, previous/next and the first/last timeline navigation remained available. The unchanged browser case independently passed the reduced-motion, keyboard, disclosure and modal checks. [Playback mode and render](../../../web/js/inspector/panel.js#L54) · [Remediation keyboard cases](../../../tests/e2e-dotnet/inspector-remediation.spec.js#L283)

## K. Turkish/English Localization

Both locale runs exercised registration, sign-in, recovery request, password reset, CSRF, the selected technical step and Instructor. The tests read localized Identity record, ticket model, sample clock, replacement key, CSRF pair and SHA-256 labels, then switched the live language while preserving the selected CSRF step and replacing its explanatory copy. Source inspection also checked the bilingual HMAC detail labels and shared formula notation. The unchanged Phase 4 contract continues to identify an unavailable server source, measured browser data and educational material. [English Inspector copy](../../../web/js/i18n/en.js#L212) · [Turkish Inspector copy](../../../web/js/i18n/tr.js#L212) · [Localised lesson checks](../../../tests/e2e-dotnet/inspector-remediation.spec.js#L322)

## L. CSRF Pair Renewal and Key Rotation Explanation

Both language versions and the Chrome lesson distinguish pair reissue after sign-in, sign-out and reset from operational HMAC key replacement. An authentication transition issues a new nonce and the applicable guest or live-session scope under the active key. Operational rotation changes the current key and its identifier. One previous key can verify an unexpired pair during the configured transition of at most one hour. Verification stops at cutoff or earlier withdrawal. This agrees with the unchanged server’s scope binding, bounded key ring and public protocol policy. The lesson displays only public fields and fictional values. This review exercised the prior CSRF integration regressions. Production rollout was outside scope. [Bilingual CSRF explanation](../../../web/js/i18n/en.js#L383) · [Turkish explanation](../../../web/js/i18n/tr.js#L383) · [Approved CSRF key policy](../phase-03/SESSION_AND_CSRF_SECURITY.md#provisioning-and-rollover)

## M. Cryptographic and Security Regression Preservation

I reran the original independent standard-vector checks against the current calculator, including both registration outputs, the login matching and wrong examples, Identity V3 layout, SHA-512 PRF, HMAC-SHA256 ipad/opad and intermediate/final RFC 4231 results, recovery digest, and the full SHA-256 message schedule, all 64 round states and feed-forward. Installed Chrome reached both endpoints of the SHA-256 round slider and the inherited Hash Lab browser scenario retained all six digest comparisons. Native expected outputs matched the educational recipes. The independently retested event validator rejected 15 bad envelopes and retained frozen approved snapshots. [Examples](../../../web/js/inspector/examples.js) · [Validator](../../../web/js/inspector/events.js) · [RFC 4231 test case 1](https://www.rfc-editor.org/rfc/rfc4231.html#section-4.2) · [FIPS 180-4](https://nvlpubs.nist.gov/nistpubs/FIPS/NIST.FIPS.180-4.pdf)

The covered ASP.NET Core authentication and database source, event metadata shape, HTTP contract and absence of server-auth projection all matched the independent baseline. The integration suite retained real role, session revocation, guard, CSRF and recovery checks. The reviewer-owned real MySQL outage produced 19 correct observations with five sanitized diagnostic events and zero unhandled exceptions. Guest and member availability, readiness failure and recovery, sanitized dependent requests and valid session continuity were verified. A separate scoped stop/start verified stylesheet service and that a genuinely revoked ticket returned 401 both before and after recovery. [Phase 3 approval](../phase-03/PHASE_DECISION.md) · [Real outage harness](../../../tests/contract/dotnet-auth-outage.mjs)

## N. Independent Build, MySQL and Browser Test Results

The fresh reviewer stack was `afterform-p3-remp4931a0b40` on `127.0.0.1:5267`. I verified the app and database project/service labels, loopback port and four separate volume labels before interruption. Its freshly generated secrets, networks and MySQL, key, media and recovery volumes were isolated. An outside-checkout IPAM override used checked unused subnets `10.227.243.64/28` and `10.227.243.80/28`. Existing projects, including the Developer’s `afterform-p3-remp4f53a21c9`, were preserved.

Docker 29.8.0 and Compose 5.5.1 ran on Linux amd64 using SDK 10.0.404, ASP.NET Core and .NET 10.0.15, and actual MySQL 8.4.13. Windows test runners used Node 24.21.0, npm 11.19.0 and Chrome 158.0.8127.89. Credential-bearing .NET tests ran with screenshot, video and trace disabled. Express tracing was explicitly disabled, and TEMP/TMP, output and the supplemental synthetic-only evidence were outside the original checkout.

In the commands below, `@compose` supplies the original snapshot Compose file, the outside-checkout IPAM override and the unique project name. A dash indicates a command without registered suite counters. The portable and outage rows give both the runner count and the number of actual fixtures or HTTP observations.

| Command | Environment | Exit | Passed / failed / skipped | Evidence |
|---|---|---:|---|---|
| `docker compose @compose config --quiet` | Docker Compose | 0 | — | Configuration preflight for the isolated project. |
| `docker compose --progress plain @compose --profile verification build --no-cache app verify` | Pinned Linux images | 0 | — | Cold locked restore, Release build with 0 warnings/errors and publish. |
| `docker compose @compose up -d --no-build --wait --wait-timeout 100 app` | Real fresh MySQL | 0 | — | One-shot migration and healthy app. Initial live and readiness were both HTTP 200. |
| `docker compose @compose run --rm --no-deps migrate` | Real MySQL | 0 | — | Repeat was idempotent. Actual history held `20261201191241_InitialFoundation` from EF 10.0.15. |
| `dotnet tool restore && dotnet ef migrations has-pending-model-changes --project src/Afterform.Web --configuration Release --no-build` | Pinned SDK image, read-only manifest mount | 0 | — | dotnet-ef 10.0.15, no model drift. |
| `docker run --rm --network none "$project-verify:phase3" test tests/Afterform.UnitTests -c Release --no-build --no-restore` | Pinned Linux | 0 | 22 / 0 / 0 | 2 s. |
| `docker compose @compose --profile verification run --rm --no-deps verify` | Pinned Linux, real MySQL and HTTP | 0 | 42 / 0 / 0 | 7 s. |
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache <prior reviewer npm cache> --prefer-offline` | Windows | 0 | — | Locked install added 78 packages to fresh scratch snapshot. |
| `node --test tests/unit/inspector.test.js` | Windows Node | 0 | 12 / 0 / 0 | Focused Inspector cases, 0.16 s. |
| `node --test tests/unit/i18n.test.js tests/unit/inspector.test.js tests/unit/theme.test.js` | Windows Node | 0 | 29 / 0 / 0 | 0.19 s. Both focused rows overlap the full Node suite. |
| `npm.cmd test` | Windows Node/Express | 0 | 227 / 0 / 0 | 46 suites, 12.21 s. |
| `npm.cmd run check` | Windows TypeScript | 0 | — | No diagnostics. |
| `npm.cmd run e2e -- --trace off --output "$root/express-results"` | Express Chrome on port 3200 | 0 | 13 / 0 / 0 | 19.9 s. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js inspector-remediation.spec.js --output "$root/remediation-chrome-results"` | ASP.NET Core Chrome | 0 | 15 / 0 / 0 | 13.9 s. Live DOM, keyboard, theme and locales. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js auth.spec.js inspector.spec.js --output "$root/existing-chrome-results"` | ASP.NET Core Chrome | 1 | 8 / 1 / 0 | Initial run timed out waiting for the final sign-in POST after password reset. The accessibility snapshot showed local required-password validation. No authentication response was observed for that step. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js auth.spec.js inspector.spec.js --output "$root/existing-chrome-rerun-results"` | ASP.NET Core Chrome on a fresh app process | 0 | 9 / 0 / 0 | 36.5 s. Complete existing suite, with the final sign-in passing. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js auth.spec.js -g 'artist registration' --repeat-each 2 --output "$root/auth-repeat-results"` | ASP.NET Core Chrome targeted repeat | 1 | 1 / 1 / 0 | First repeat passed. The second stopped before the registration POST, with the email field marked invalid. |
| `node --test tests/contract/dotnet-auth-cases.mjs` | Windows Node and ASP.NET Core | 0 | 21 / 0 / 0 | 20 portable HTTP cases and their parent, 1.51 s. |
| `node --test tests/contract/dotnet-auth-rates.mjs` | Windows Node and ASP.NET Core | 0 | 1 / 0 / 0 | 2.65 s. |
| `node --test tests/contract/dotnet-auth-outage.mjs` | Live MySQL and ASP.NET Core | 0 | 1 / 0 / 0 | 19 HTTP observations in one test, 35.40 s. |
| `node --input-type=module -`, reviewer revocation check | Same test-owned real MySQL and app | 0 | — | Second stop/start. Signed-in and guest CSS 200, readiness 503/200, useful live session stayed valid, revoked ticket remained 401. |
| `node reviewer-vectors.mjs` and `node reviewer-reset-vectors.mjs` | Windows Node, reviewer scratch | 0 | — | Independent crypto and envelope probes, both reset vectors and complete HMAC chains. |
| `node reviewer-accessibility.mjs` | Installed Chrome, reviewer scratch | 0 | — | Rendered contrast, focus at Play/Pause and end, no API calls during replay. |
| `node reviewer-privacy.mjs` | Installed Chrome, reviewer scratch | 0 | — | Exact boundary, same-event Space close, real BFCache restoration, overlapping callbacks and disposal. An initial harness wait for a fresh DOM event on BFCache restoration was corrected to synchronize on restored navigation. |
| `node reviewer-auth-focus.mjs` and `node reviewer-auth-focus-throttled.mjs` | Installed Chrome, reviewer scratch | 0 | — | Independently reproduced the form-mount focus loss. Confirmed missed keystrokes for registration and sign-in under controlled module delay and reproduced loss of focus under actual browser network throttling. |

The remediation and existing Chrome suites were executed separately. A full nine-scenario rerun passed without application, test or configuration changes. The focused repeat then produced a second client-side validation timeout. The two failed-suite snapshots showed different required fields marked invalid. The separate, controlled Chrome checks reproduced a concrete form-focus and input failure tied to Inspector initialization. They establish that failure path. The original failed-run logs do not identify the exact triggering browser event in either run. [Playwright profiles](../../../playwright.dotnet.config.js) · [Existing auth browser test](../../../tests/e2e-dotnet/auth.spec.js#L94)

## O. Privacy and Accessibility Assessment

The native tests inspect raw Inspector DOM and attributes, the accessibility tree, local/session storage and detached content before and after clear. Checked fixture credentials were never copied into them. Source still confines observer events to fixed coarse public fields and keeps approved auth server telemetry unavailable. The view’s real-status data, synthetic cards and source legend are distinct. The combined active timer, generation checks and DOM cleanup prevent the previously demonstrated retention and stale repopulation in the tested interactions.

The corrected Menu text/icon contrast clears the applicable thresholds in every measured state, including the previously failing fragment. The button background is opaque across theme changes. Playback’s visible focus remains in the logical keyboard order and its label follows the action. Modal close, Escape and reduced motion work in the tested states. The playback correction is separate from the form-focus failure during asynchronous mount. Current evidence covers Chrome desktop/mobile profiles on Windows and does not claim a full platform or assistive-technology audit. [Privacy contract](EVENT_SCHEMA_AND_PRIVACY.md) · [Lifecycle test H](../../../tests/e2e-dotnet/inspector-remediation.spec.js#L202)

## P. Remaining Risks and Assigned Phases

| Severity | Evidence and residual scope | Responsibility | Blocks Phase 5 |
|---|---|---|---|
| **P1. Async Inspector mount drops active auth-form focus.** | Separate real Chrome checks proved the existing form is moved on lazy load, the focused email or password input loses focus to BODY, subsequent keystrokes miss the field, and local validation prevents the auth POST. The complete existing suite passed once, with two other runs hitting client-side validation timeouts. | Phase 4 frontend remediation. Keep the form connected and focused while mounting. Define the layout wrapper before inputs become interactive or attach the Inspector as a sibling without reparenting the live form. Add a delayed-module regression for both forms. | **Yes** |
| P2. Browser lifecycle and accessibility breadth | Chrome verified the exact active deadline and real BFCache return. Browser-engine scheduling during physical sleep and a full assistive-technology matrix remain unverified. | Continue normal browser QA as coverage expands. Final classroom/presentation assessment remains Phase 7. | No |
| Future scope. Production security and deployment | External recovery delivery, production key custody, shared throttling and multi-instance operations were carried forward from Phase 3. | Phase 6. | No |
| Future scope. Larger approved projections | The current authentication recorder carries bounded public observations. Future file integrity and upload work must retain authorization, strict limits, clear source labelling and DOM disposal. | Phase 5. | No |

**Reproduction and impact.** On the genuine registration or login page, hold only the optional Inspector module response. Focus the email or password input while the form is available, then release the module and continue typing. Chrome retains the same input node, now inside the new wrapper, and moves focus to BODY. The field stays empty, its validation fails and there is no auth POST. Refocusing and retyping produced the expected real registration 201 or test-invalid login 401. Blocking the optional module preserved keyboard focus and typing. Independently, Chrome with cache disabled and 290 ms service latency reproduced the sign-in focus loss without intercepting requests. The reparenting is present in the original Phase 4 source as well as the remediation. Phase 4 sign-off requires the optional view to preserve the base auth forms. [Lazy mount](../../../web/js/inspector/mount.js#L9) · [Existing form node move](../../../web/js/inspector/panel.js#L302)

## Q. Phase 5 Readiness

The corrected Inspector privacy lifecycle and teacher-facing controls can serve as the Phase 5 frontend foundation after the auth-form mount issue is corrected. Closed and disposed views purge retained rendered observations, Instructor stays synthetic and replay remains free of authentication requests. Any future upload or file-integrity projection needs separate authorization, bounded bytes/schema, non-sensitive data selection, retention, and distinct browser/server/example labels. Media and admin APIs remain assigned to Phase 5. The coordinator decides formal entry. [Phase 5 handoff](PHASE_5_READINESS.md) · [Approved projection and retention design](../phase-01/SECURITY_INSPECTOR_DESIGN.md#transport-privacy-and-retention)

## R. Final Re-Review Verdict

Independent browser tests verified immediate DOM purge, active expiry and stale-callback safety, including actual history restoration. The reset computation, original accessibility corrections and both language versions passed. The optional module still drops focus during ordinary auth-form input on a slow load, and the affected forms can fail locally before sending their requests. This Phase 4 frontend finding blocks Phase 5. Formal acceptance belongs to the project coordinator.

**CHANGES REQUIRED — PHASE 4 STILL NOT APPROVED**
