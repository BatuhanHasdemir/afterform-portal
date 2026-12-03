# AFTER/FORM — PHASE 4 SECURITY INSPECTOR REMEDIATION REPORT

### A. Executive Summary

The Security Inspector now removes a real observation from the DOM and recorder when its disclosure closes. The remediation also corrects the fictional password replacement, the mobile Menu contrast, playback focus, Turkish technical terminology and the explanation of CSRF key rotation.

### B. Repository and Remediation Scope

Work started on local `main` at `763da4424e3419d118454d1d319cb22d536baa81`, with 27 tracked changes and 108 untracked files. The initial snapshot included all 316 tracked or non-ignored untracked files. Its SHA-256 manifest matched the independent Reviewer's pre-review manifest for all 315 pre-existing paths. The only extra path was the Reviewer's report.

Verification used isolated copies of the actual working tree and disposable Compose projects. The old-code control used `afterform-p3-remp4b760f18a` on loopback port 5263. The corrected runtime used `afterform-p3-remp4f53a21c9` on loopback port 5265, with separate MySQL data, networks, credentials and test accounts. The application changes are confined to the frontend. The independent review and coordinator decision are separate deliverables.

The final 318-file snapshot was copied and hash-checked. The working tree ended at the same branch and commit with 31 unstaged tracked changes and 110 untracked files. There were no staged changes. The Phase 4 developer and reviewer reports and the earlier phase records match their initial snapshot.

### C. Original Privacy Retention Root Cause

The original `toggle` listener cleared the recorder when the browser reported the disclosure had closed. The recorder's change callback redrew only when `shell.open` was true. The live region, timeline buttons and selected detail therefore remained in the hidden subtree. Closing also cancelled the expiry timer. Reopening finally redrew that subtree from the empty recorder.

The old-code control reproduced a retained HTTP 401 with two live rows and one live detail card immediately after close and after 31 virtual minutes. A real HTTP 409 left the same three types of content immediately after close. The independent Reviewer also confirmed that reopening removed the stale content. [Original review](REVIEWER_REPORT.md)

### D. Corrected Recorder and DOM Lifecycle

Summary activation handles pointer and native keyboard-generated clicks and purges the view synchronously before changing `open`. Purging stops the playback interval, resets the selected step and operation reference, and removes the lifecycle text, timeline rows and detail content. Closing also removes the view subtree. A mutation observer reconciles external changes to the disclosure and disposes disconnected components at the next microtask.

The recorder announces capture replacement, observation and discard separately. Replacement and discard cancel the single deadline timer and purge rendered state even when the view is hidden. Explicit Clear and expiry use the same recorder path. With the view open they restore the synthetic timeline at its first step. The 30-minute deadline starts at capture creation, including time spent waiting for a response.

### E. Independent Browser Retention Tests

The following checks use installed Chrome against real .NET authentication. They are Developer verification for the independent re-review.

| Check | Old behavior | Corrected result |
|---|---|---|
| A. Synchronous close after 401 | Same-task read found the outcome, two browser rows and one live card. | The same-task read found no live outcome, zero browser rows and zero live cards. No operation ID attribute remained. |
| B. Closed for 31 virtual minutes | Hidden DOM still held the 401, two browser rows and one live card. | The hidden DOM stayed clear after 31 minutes. Reopening rebuilt the lesson without the prior observation. Clear was disabled. |
| C. Synchronous close after 409 | Same-task read found the conflict, two browser rows and one live card. | A genuine duplicate registration first showed 409. Closing synchronously removed the outcome, both rows and the live card. |
| D. Open expiry | The original review already verified open-view expiry. | At the 30-minute deadline the running view had no live outcome, rows or card. Selection returned to the first synthetic step and Clear was disabled. |
| E. Pending response after close | The original review saw no late repopulation once close took effect. | Closing while the actual 401 was held upstream removed the pending row immediately. Delivery still triggered the normal login error. The closed and reopened views stayed clear. |
| F. Replacement | The prior recorder rejected callbacks whose operation ID no longer matched. | Starting a second login removed the old 401 while the new result was pending. The successful response became the only outcome. In the unit test an old callback could not append to the new capture. |
| G. Instructor and replay | Synthetic-only Instructor and replay passed during the original review. | The modal had no browser rows, cards or status even when opened from a real 401. Escape restored focus. Replay and reopen made zero API requests. |
| H. Other surfaces | The earlier review checked privacy and identified hidden DOM as the retention failure. | The test checked fixture absence in DOM and attributes, the accessibility tree and local/session storage. Clear reset the selected step. Page exit and unmount purged the markup. |

### F. Stale Callback and Navigation Safety

A request observer captures a generation number. Discard advances the generation, releases the auth and CSRF streams, and removes the current operation ID. An observer from an older generation returns before appending or rendering. Captures time out at the retention deadline, including when an observation arrives after the deadline. Closing leaves the normal authentication promise and form handling active.

On `pagehide` the panel purges the recorder and markup and closes the Instructor dialog. On `pageshow` an open disclosure rebuilds from public material. Unmount also disconnects its listeners and mutation observer. Chrome checks exercise the delayed response, replacement, page lifecycle and detached markup. Node independently exercises stale callbacks for both streams after replacement and expiry.

### G. Password Reset Educational Vector Correction

The reset lesson uses a separate public recipe. Both rows use PBKDF2-HMAC-SHA512 with two iterations, a 16-byte salt and 32 output bytes. These values are fictional classroom data.

| Original or replacement | UTF-8 password | Salt (hex) | Derived key (hex) |
|---|---|---|---|
| Original | `classroom-original` | `202122232425262728292a2b2c2d2e2f` | `35c1814fd4ece72ae95860ed6d22d996301c66372a444f972a1d016ce1eb0a4c` |
| Replacement | `classroom-replacement` | `303132333435363738393a3b3c3d3e3f` | `784811db323d75f071a8dcf4b6a47ebbf53e3cacc7a0b7f22a8ee061c40f2d60` |

The displayed PRF input, U1/U2, XOR and truncation follow the replacement recipe through to the final key. The commit card identifies the old and new labels and shows the credential version advancing from 1 to 2, proof consumption and old-session revocation. The separate registration comparison continues to derive the same sample password under two salts. Every card carries the educational source label.

### H. Mobile Menu Contrast Correction

The button uses the existing theme's text, opaque control surface, and strong border tokens. The hamburger uses the same foreground as the label. Both colors resolve against the header's effective color scheme, including the hero's dark header. An open mobile menu changes theme without the full-page cross-fade so the former and new button colors cannot blend. Theme listeners update the pressed state when the choice is applied. Desktop theme animation is preserved.

Measured Chrome contrast used WCAG relative luminance with computed opaque foreground and background colors. The icon and border were measured against the button surface. The original review measured approximately 1.26:1 for Menu text on the light 390 px fragment by sampling screenshot pixels. The old-code control also rejected the former translucent surface. [Original review](REVIEWER_REPORT.md) · [WCAG 2.2 text contrast](https://www.w3.org/TR/WCAG22/#contrast-minimum) · [WCAG 2.2 non-text contrast](https://www.w3.org/TR/WCAG22/#non-text-contrast)

| Width and state on `/security.html#inspector` | Menu text | Icon | Boundary |
|---|---:|---:|---:|
| 320, 390 and 680 px light, collapsed | 17.77:1 | 17.77:1 | 4.00:1 |
| 320, 390 and 680 px light, expanded | 15.26:1 | 15.26:1 | 3.44:1 |
| 390 px dark, expanded at the fragment and after scrolling to the top | 14.02:1 | 14.02:1 | 3.47:1 |
| 390 px dark, collapsed at the top | 15.17:1 | 15.17:1 | 3.76:1 |
| 390 px light, expanded at the top with the dark hero header | 14.02:1 | 14.02:1 | 3.47:1 |
| 1365 px desktop | Desktop navigation visible | Mobile control hidden | — |

The 390 px test switches theme in both directions, scrolls between the fragment and top, and verifies that Escape closes the menu and returns focus to the toggle.

### I. Playback Keyboard Focus Correction

Play changes to Pause on the same focused button. The accessible label follows the available action and the control remains in its original tab position. The playback interval is stopped on pause, seek, restart, purge or when the timeline finishes. Manual controls continue to work with reduced motion.

Chrome reproduced missing focus on the old Pause control at 390 and 1365 px. It verified focus on the corrected control after Enter, after advancing playback, and after pressing Space to pause at both widths. The existing keyboard scenario covers timeline navigation, reduced motion, Instructor Escape and focus restoration.

### J. Turkish Localization and CSRF Rotation Explanation

Inspector UI, instructor notes, card text and technical labels are looked up by the existing Turkish and English i18n system under `security.inspectorCopy`. The dictionaries include stored salts and keys, recovery proof and clock, session ticket diagram, pair model, HMAC inputs, SHA-256 feed-forward and other technical labels. Algorithm names, variables, byte values and standard formula notation are shared.

The CSRF lesson now explains that successful sign-in, sign-out and password reset can issue a fresh nonce and the applicable guest or session-bound pair under the current key. Operational HMAC rotation sets a new current key and `kid`. One authorized previous key may verify unexpired pairs during a configured transition of at most one hour. The previous key stops being accepted at the cutoff or on earlier configuration withdrawal. The lesson uses public protocol concepts and synthetic inputs. [CSRF implementation](../../../src/Afterform.Web/Auth/CsrfProtection.cs) · [Authentication endpoint behavior](../../../src/Afterform.Web/Auth/AuthHttp.cs)

### K. Event Privacy and Instructor Mode Preservation

The event allowlist still carries only approved coarse outcomes and allowed HTTP status codes. Observation labels distinguish measured browser events, educational material and the unavailable server event stream. Replay uses in-memory data, and the Instructor dialog requests only the synthetic sequence. The direct Chrome inspections check hidden DOM text and attributes, the accessibility snapshot, browser storage and replay selection. Tests publish outcome codes and counts. Screenshot, video and trace capture were disabled for credential-bearing browser scenarios.

### L. Cryptographic Accuracy Verification

Independent Node `pbkdf2Sync` and HMAC check the reset inputs and salt assignment, both full 32-byte results, both U1/U2 chains and the replacement PRF. Chrome independently computes both expected keys with Node and verifies the exact visible values in each language. The existing tests also check registration and sign-in PBKDF2, Identity V3 sample layout, HMAC-SHA256 inner and outer calculations, the RFC 4231 case 1 tag, the proof digest and Hash Lab SHA-256. All 64 rounds and message-schedule words remain available. [PBKDF2](https://www.rfc-editor.org/rfc/rfc8018.html#section-5.2) · [RFC 4231 case 1](https://www.rfc-editor.org/rfc/rfc4231.html#section-4.2) · [SHA-256](https://csrc.nist.gov/pubs/fips/180-4/upd1/final)

### M. .NET/MySQL, Browser and Regression Test Results

Windows host with Chrome 158.0.8127.89, Node 24.21.0 and npm 11.19.0. Compose v5.5.1 used Docker Engine 29.8.0 on Linux amd64, .NET SDK 10.0.404, runtime 10.0.15 and MySQL 8.4.13 on the isolated Docker networks. Both browser runs used installed Chrome with one worker. The Express runner used port 3200 and disabled tracing explicitly.

Commands below run from the isolated snapshot. `$compose` is the PowerShell argument array for `-f compose.yaml -f <scratch>/final-ipam.json -p afterform-p3-remp4f53a21c9`. The matching private secret directory and port 5265 are passed via `AFTERFORM_SECRET_DIR` and `AFTERFORM_PORT`. The HTTP suites use `AFTERFORM_DOTNET_URL=http://127.0.0.1:5265` and `AFTERFORM_DOTNET_PROJECT=afterform-p3-remp4f53a21c9`. The Playwright output variables point to separate private scratch directories. The owned app was restarted between suites that exercise rate limits or outage handling.

| Command | Environment | Exit | Passed | Failed | Skipped | Observed result |
|---|---|---:|---:|---:|---:|---|
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache (Join-Path ([IO.Path]::GetTempPath()) 'afterform-p3-1e8746c2/npm-cache')` | Windows scratch | 0 | — | — | — | Installed 78 locked Node packages. |
| `npm.cmd run check` | Windows scratch | 0 | — | — | — | TypeScript check completed cleanly. |
| `node --test tests/unit/inspector.test.js` | Windows workspace | 0 | 12 | 0 | 0 | Recorder, playback, allowlist and vectors. |
| `node --test tests/unit/i18n.test.js tests/unit/inspector.test.js tests/unit/theme.test.js` | Windows scratch | 0 | 29 | 0 | 0 | Focused tests for the dictionaries, observer, crypto examples and theme change. |
| `npm.cmd test` | Windows scratch | 0 | 227 | 0 | 0 | All 224 baseline tests plus three new regressions. |
| `docker compose @compose config --quiet` | Compose | 0 | — | — | — | Configuration validated. |
| `docker compose --progress plain @compose --profile verification build --no-cache app verify` | Linux SDK, pinned Compose images | 0 | — | — | — | Locked restore, Release build with zero warnings and errors, and Release publish. Two transient NuGet download failures recovered on retry. |
| `docker compose --progress plain @compose --profile verification build app verify` | Linux SDK, final app source | 0 | — | — | — | Reused the locked dependency layer and built and published the verified final sources. HTTP SHA-256 matched all 10 edited frontend files. |
| `docker compose @compose up -d --no-build --wait --wait-timeout 100 app` | Fresh disposable MySQL and ASP.NET Core | 0 | — | — | — | Initial migration completed and both services became healthy. `/health/ready` returned 200. |
| `docker compose @compose run --rm --no-deps migrate` | Corrected Compose stack | 0 | — | — | — | EF Core reported an up-to-date database. `20261201191241_InitialFoundation` was already applied. |
| `docker run --rm afterform-p3-remp4f53a21c9-verify:phase3 test tests/Afterform.UnitTests -c Release --no-build --no-restore` | Linux verify image | 0 | 22 | 0 | 0 | Includes authentication crypto and CSRF key rotation. |
| `docker compose @compose --profile verification run --rm --no-deps verify` | Real isolated MySQL and ASP.NET Core | 0 | 42 | 0 | 0 | Database and authentication integration suite. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js inspector-remediation.spec.js --output $remediationResults` | Corrected Compose and Chrome | 0 | 15 | 0 | 0 | Cases A–H, contrast and theme switching, focus at two widths and both locales. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js auth.spec.js inspector.spec.js --output $baselineResults` | Corrected Compose and Chrome | 0 | 9 | 0 | 0 | Earlier real authentication, Inspector, Hash Lab and render-failure checks. |
| `node --test tests/contract/dotnet-auth-cases.mjs` | Corrected ASP.NET Core over HTTP | 0 | 20 | 0 | 0 | Twenty requests. Node reports 21 passes including the parent test. |
| `node --test tests/contract/dotnet-auth-rates.mjs` | Corrected ASP.NET Core over HTTP | 0 | 1 | 0 | 0 | Matching known and unknown lock behavior and socket IP budget. |
| `node --test tests/contract/dotnet-auth-outage.mjs` | Corrected ASP.NET Core and disposable MySQL | 0 | 1 | 0 | 0 | All 19 HTTP observations matched. Zero unhandled exceptions, five sanitized faults and no raw fault or fixture secret in the audit. Readiness recovered to 200. |
| `npm.cmd run e2e -- --trace off` | Express and Chrome | 0 | 13 | 0 | 0 | Existing artist, admin, lockout, Hash Lab, theme and language flows. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js inspector-remediation.spec.js --grep '^[ABC]:\|[ABC]:\|preserve the same keyboard focus\|legible at 390'` | Old-code control on loopback 5263 and Chrome | 1 | 0 | 6 | 0 | Expected failures for A–C, the translucent Menu backing and two Play focus cases. |
| `git diff --check` | Current working tree | 0 | — | — | — | No whitespace errors in tracked changes. |

The initial corrected-browser test run exited 1 with 9 passes and 6 failures. Its test expectations used the wrong synthetic starting step and login lesson index, and its replay counter also counted static asset requests. It additionally exposed that the header announced a theme before the deferred transition applied it. The regression tests now assert the first synthetic step, the intended login card and API-only traffic. The corrected theme switch announces the applied theme. The Node suite also exposed the existing i18n namespace and key contracts and the headless theme module contract during development. The final changes pass those existing checks.

### N. Files Added or Modified

| Paths | Remediation |
|---|---|
| `web/js/inspector/panel.js`, `timeline.js` | Rendered cleanup, recorder generation, deadline ownership, disposal and stable Play/Pause. |
| `web/js/inspector/examples.js`, `detail.js`, `copy.js` | Fixed fictional reset inputs, replacement derivation and existing i18n access. |
| `web/js/i18n/en.js`, `tr.js` | Localized copy, teaching labels and CSRF explanation. |
| `web/css/components.css`, `web/js/components/header.js`, `web/js/core/theme.js` | Header Menu contrast and synchronized theme switching. |
| `tests/unit/inspector.test.js`, `tests/unit/theme.test.js`, `tests/e2e-dotnet/inspector-remediation.spec.js` | Recorder, vectors, theme, DOM, keyboard, contrast and locale regressions. |
| `docs/phases/phase-04/EDUCATIONAL_CRYPTO_EXAMPLES.md`, `EVENT_SCHEMA_AND_PRIVACY.md`, `INSPECTOR_IMPLEMENTATION.md`, `REMEDIATION_REPORT.md` | Updated technical descriptions and current verification. |

### O. Remaining Risks and Deferred Work

Keyboard and contrast measurements are from the installed Chrome on Windows. The programmatic disclosure and unmount fallback follows browser mutation delivery, while the actual disclosure control is synchronous. As with other JavaScript timers, an actively suspended page can run its scheduled deadline only when the browser executes script again. Capture state is cleared on `pagehide`, and observer callbacks reject expired generations before publishing.

### P. Independent Re-Review Readiness

| Reviewer Finding | Corrective Change | Test Evidence | Result |
|---|---|---|---|
| P1. Live results remain in closed DOM | Synchronous DOM and recorder purge, one deadline and stale-generation guard. | Old-code red control and corrected Chrome A–H. Node recorder tests. | Pass |
| P1. Reset simulates only a salt change | Distinct original and replacement inputs and a consistent replacement derivation. | Independent Node PBKDF2/HMAC and exact displayed results in both locales. | Pass |
| P1. Light mobile Menu contrast | Matched theme tokens and no cross-fade while the mobile Menu is open. | Computed Chrome contrast at 320, 390 and 680 px and desktop navigation at 1365 px. | Pass |
| P2. Play drops keyboard focus | Single focus-stable Play/Pause control. | Chrome keyboard cases at 390 and 1365 px, plus the existing reduced-motion and keyboard scenario. | Pass |
| P2. Turkish technical labels are incomplete | Moved Inspector explanations to the existing dictionaries and localized technical labels. | Language parity tests and Chrome lesson checks in Turkish and English. | Pass |
| P2. CSRF rollover is unclear | Documented same-key pair reissue, the new current key and bounded previous-key retirement. | Both Chrome locale checks and unchanged .NET CSRF regression tests. | Pass |

The work is ready for the independent Reviewer. Phase acceptance requires the separate coordinator decision after that review.

**READY FOR INDEPENDENT PHASE 4 RE-REVIEW**
