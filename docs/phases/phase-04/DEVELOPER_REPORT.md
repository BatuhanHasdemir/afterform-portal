# AFTER/FORM — PHASE 4 LIVE CRYPTOGRAPHIC SECURITY INSPECTOR IMPLEMENTATION REPORT

## A. Executive Summary

Phase 4 adds a bilingual, interactive Security Inspector for registration, sign-in, recovery request and reset, and HMAC-SHA256 CSRF. The view combines the observed results of existing HTTP requests with separately sourced educational calculations. It offers step selection, play and pause, keyboard navigation, technical detail, and a synthetic-only enlarged Instructor view. The .NET authentication backend and its API contracts are preserved.

## B. Repository and Approved Scope

The starting branch was `main`, at `763da4424e3419d118454d1d319cb22d536baa81`, tracking `origin/main`. The starting index was empty, with 14 unstaged tracked paths and 89 untracked paths. All 296 file hashes in the Phase 3 independent re-review manifest matched. Only the re-review report was newer than that manifest. The 297-file starting manifest and subsequent isolated build copies included the actual working-tree contents of tracked and unignored untracked files. All prior reports, baseline changes, database definitions and existing project resources were preserved.

The final tree has 27 unstaged tracked modifications and 107 untracked paths at the original HEAD, with an empty index. Thirteen inherited frontend paths changed within scope and 284 inherited paths retained their hashes. Eighteen files were added, including the supplied Phase 3 decision and six Phase 4 reports. No Git history changes were made.

## C. Phase 3 Decision and Security Preservation

The coordinator supplied the Phase 3 decision and it was recorded at its canonical path, alongside the preserved independent re-review. All .NET source, migrations, Docker manifests, approved HTTP contracts, and previous security tests were preserved. The application continues to reject malformed CSRF before JSON and to return generic login and recovery errors. The actual signed-in MySQL outage regression still passed on the Phase 4 host. [Coordinator decision](../phase-03/PHASE_DECISION.md) · [Independent re-review](../phase-03/REVIEWER_RECHECK.md)

## D. Frontend Inspector Architecture

The feature uses native HTML, CSS and the existing JavaScript ES-module toolkit. The event validator clones approved records. A tab-local recorder groups auth and CSRF observations in separate streams. A pure playback model drives the panel. The synthetic catalog and trace renderer run independently of the auth callbacks. The page adapter loads the optional UI asynchronously with a failure boundary.

The auth API client reports coarse approved signals at existing request boundaries. It does not send an additional auth request for capture. Authentication pages integrate through optional observers, and the existing Security page offers an offline-style synthetic lesson chooser. [Implementation](INSPECTOR_IMPLEMENTATION.md)

## E. Visual Design and Responsive Layout

The established color and typography tokens apply to the panel and controls. The expanded desktop layout allocates 55% of its grid to the original form and 45% to the Inspector. The right pane scrolls independently on wide screens. At narrower widths, the Inspector follows the form as a disclosure. The selected detail is adjacent to playback rather than buried after the timeline. Live and example parameters have separate labeled rows.

Blank or synthetic visual checks used Chrome at 1365 px dark, 390 px light, and 680 px light widths. The checks found no horizontal overflow. The sampled provenance-label contrast against the panel background was at least 5.50:1 in dark mode and 6.06:1 in light mode. These measurements cover the sampled labels and themes.

## F. Timeline, Playback and Replay

The current auth capture and its companion CSRF view present ordered, immutable snapshots. Start and completion are bound to the existing browser request. A new operation invalidates late callbacks from its predecessor. A failure or interruption does not create success. Clearing the view, closing it or navigating away drops the live capture. The tab-local lifetime is at most 30 minutes.

Previous, Next, Play, Pause, Restart, step selection and the overview/detail control operate on the presentation. Local controls never resubmit an auth mutation. A successful form submitted with its Inspector open can show the result before navigation. The normal Continue destination is provided by the existing form. Closed or failed panels retain the existing immediate redirect.

## G. Runtime Observation vs. Educational Example Separation

The interface visibly distinguishes **MEASURED IN BROWSER**, **REPORTED BY SERVER**, and **EDUCATIONAL EXAMPLE**. Browser entries describe existing request starts, approved status classes and observed session success. The server source is labeled unavailable for auth. No new endpoint, correlation header, auth response field or timer feeds the Inspector. Synthetic material carries its own source label in the timeline, selected detail, replay and enlarged view.

The generic recovery acknowledgement establishes receipt of an HTTP response. It supplies no report of lookup or mail delivery. The CSRF lesson distinguishes successful requests and retries observed by the browser from the configured MAC and binding rules the browser cannot inspect. [Event schema](EVENT_SCHEMA_AND_PRIVACY.md)

## H. PBKDF2-HMAC-SHA512 Educational Implementation

The fixed teaching recipe uses UTF-8 bytes, a fictional salt, two native HMAC-SHA512 calls, a 64-byte XOR block and a 32-byte derived key. It shows how U1 appends the big-endian block counter and U2 takes U1 as input. The detail renderer exposes the SHA-512 PRF key block and pads, the salts and the fictional Identity V3 fields. A second salt and recomputation with the original parameters illustrate salt separation and verification. The separately labeled live Identity profile is 220,000 iterations, 16-byte salt and 32-byte subkey. The browser does not run or inspect that live derivation.

Node crypto agreed with U1, U2, XOR, the derived key and the changed-salt result. Negative tests rejected a tampered expected key or iteration count. [Fixture details](EDUCATIONAL_CRYPTO_EXAMPLES.md) · [RFC 8018](https://www.rfc-editor.org/rfc/rfc8018.html#section-5.2)

## I. HMAC-SHA256 and SHA-256 Educational Implementation

The HMAC view expands the RFC 4231 case 1 key block, ipad and opad, both inner and outer inputs and outputs, and the final MAC. The binding lesson uses two fictional context messages with distinct MACs. The cryptographic output and the recovery digest were checked against independent Node primitives.

The SHA-256 stage reuses the existing Hash Lab trace for UTF-8 `abc`. It includes the 512-bit block, padding, 64-word schedule, initial registers, Ch, Maj, sigma transformations, T1/T2, selected round registers, feed-forward and final digest. A keyboard-operable slider treats all 64 rounds as inspectable example data. Node SHA-256 and known first-round words verified the trace. [Fixture details](EDUCATIONAL_CRYPTO_EXAMPLES.md) · [RFC 4231](https://www.rfc-editor.org/rfc/rfc4231.html#section-4.2) · [FIPS 180-4](https://csrc.nist.gov/pubs/fips/180-4/upd1/final)

## J. Registration Inspector

Registration uses the original form and one original POST. Client-side validation can create a safe no-request observation without field values. The server outcome displays the actual approved 201, validation or duplicate status. Success remains a guest state. Instructor notes connect the salt comparison and fictional Identity V3 record to the live profile without attributing those values to an account.

## K. Login Inspector

The panel distinguishes the successful HTTP response and the normal application's acceptance of the resulting session. Invalid credentials stay generic. A sanitized 500 displays an unavailable operation with an unknown outcome. The source never labels a missing account, real salt, work branch or verifier duration. The lesson explains reuse of registered parameters, fixed-time comparison and server-authoritative session creation conceptually.

## L. Password Recovery Inspector

Forgot-password and reset have separate lessons and captures. The existing generic bodyless 202 is labeled an acknowledgement. Reset displays the real 204 or safe rejection and keeps the original URL cleanup. The synthetic proof digest, adjustable expiry explanation, consumed state and new-salt/session-revocation lesson use public fixtures. No proof from Local delivery enters a timeline or the projector.

## M. CSRF Inspector

The auth pages expose the CSRF view for the same captured interaction. It can show a real token fetch, an accepted response, a CSRF rejection and the existing one-time refresh. The test removes a disposable browser's paired cookie to exercise the existing rejection and refresh. The standalone Security page offers the same concept offline without initiating an auth or CSRF request. Nonce, scope, session binding, creation and expiry authentication, key IDs and bounded rotation are explained with public protocol facts and a separate MAC example.

## N. Event Privacy and Security

The strict versioned allowlist rejects extra properties, getters, unsupported versions, timing fields, raw response bodies, credentials, secrets and unsupported provenance. Events are constructed from fixed categories and vetted status numbers. Browser histories are memory-only. Inspector replay and the synthetic Instructor view use no live credentials. There is no export or browser storage of the capture.

The browser suite checks visible Inspector DOM and storage against the synthetic inputs and the private fixture message without printing them. Credential tests use no browser screenshot, video or trace capture. Rendering exceptions remain contained and the normal registration redirect was exercised after injecting one. [Privacy contract](EVENT_SCHEMA_AND_PRIVACY.md)

## O. Accessibility and Instructor Usability

The panel uses labeled controls, native disclosure and dialog, semantic headings, visible focus and textual source badges. The timeline supports Left/Right/Up/Down and Home/End. The enlarged Instructor view always uses synthetic entries and restores focus after Escape. Reduced-motion preferences disable timed playback and preserve every manual step and formula. HTML descriptions provide a text equivalent for the mathematical displays. The browser checks cover responsive layout, keyboard operation and focus restoration. A full assistive-technology matrix and classroom rehearsal remain separate.

## P. .NET/MySQL and Browser Verification

The .NET checks ran on Linux amd64 with SDK 10.0.404, ASP.NET Core 10.0.15, the approved Oracle EF implementation, and actual MySQL 8.4.13. Docker Engine 29.8.0 and Compose 5.5.1 used a dedicated project, `afterform-p3-remp4a91f427`, published on loopback port 5253. A temporary outside-repository IPAM override supplied unused subnets. The project used separate generated credentials and named volumes. The existing user and Reviewer stacks were left in place.

In the verified copies below, `@compose` expands to `-f compose.yaml -f <scratch-ipam.json> -p afterform-p3-remp4a91f427`, with absolute paths when invoked from the Node copy. The first build performed cold locked restore, compiled with zero warnings and errors and published. The final verified source copy rebuilt with the locked dependency layer and published the final assets. The only subsequent executable change was a Playwright fixture ownership check. Its SHA-256-verified source was copied into the isolated Browser runner before the rerun.

| Executed command | Exit | Passed / failed / skipped | Observation |
|---|---:|---|---|
| `docker compose @compose config --quiet` | 0 | Configuration | Dedicated compose profiles validated. |
| `docker compose --progress plain @compose --profile verification build --no-cache app verify` | 0 | Build | Cold locked restore for all three projects, zero warnings/errors, publish. |
| `docker compose --progress plain @compose --profile verification build app verify` | 0 | Build | Final source verified and frontend republished. |
| `docker compose @compose up -d --no-build --wait --wait-timeout 100 app` | 0 | Lifecycle | Disposable MySQL, healthy app and one-shot migrator. |
| `docker compose @compose run --rm --no-deps migrate` | 0 | Migration | Idempotent, only `20261201191241_InitialFoundation`. |
| `docker run --rm afterform-p3-remp4a91f427-verify:phase3 test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 22 / 0 / 0 | Final image, 3 s. |
| `docker compose @compose --profile verification run --rm --no-deps verify` | 0 | 42 / 0 / 0 | Final image, live HTTP and MySQL, 16 s. |
| `node --test tests/contract/dotnet-auth-cases.mjs` | 0 | 21 / 0 / 0 | 20 portable HTTP cases plus their test parent. |
| `node --test tests/contract/dotnet-auth-rates.mjs` | 0 | 1 / 0 / 0 | Existing per-account and socket-IP behavior. |
| `node --test tests/contract/dotnet-auth-outage.mjs` | 0 | 1 / 0 / 0 | 19 HTTP observations, zero unhandled events and five sanitized failures. |
| `npx.cmd --no-install playwright test -c playwright.dotnet.config.js` | 0 | 9 / 0 / 0 | Two inherited scenarios and seven Inspector scenarios, including Local recovery and live MySQL failure. |

The actual browser execution uses installed Chrome 158.0.8127.89 on Windows. Its dedicated TEMP and TMP were outside Playwright's output directory. Express and ASP.NET Core used different commands and ports. [Evidence and coverage](INSPECTOR_TEST_EVIDENCE.md)

## Q. Existing Regression Results

| Executed command | Environment | Exit | Passed / failed / skipped |
|---|---|---:|---|
| `npm.cmd ci --ignore-scripts --no-audit --no-fund --cache $cache` | Isolated Windows copy, npm 11.19.0 | 0 | Setup, 78 packages |
| `node --test tests/unit/inspector.test.js` | Windows Node 24.21.0 | 0 | 10 / 0 / 0 |
| `npm.cmd test` | Final Windows Node copy | 0 | 224 / 0 / 0, including the 214 previous tests |
| `npm.cmd run check` | Final Windows TypeScript copy | 0 | No diagnostics |
| `npm.cmd run e2e` | Express on isolated port 3200, Chrome | 0 | 13 / 0 / 0 |
| `git diff --check` | Original working tree | 0 | Whitespace check |

The initial .NET Chrome run reached seven successful cases. Two stopped at the fixture name preflight before accessing the private Local volume or stopping MySQL. The final runner verifies the project's name, label and published loopback port. Its results are counted separately from that first run.

## R. Files Added or Modified

- Added the coordinator's `docs/phases/phase-03/PHASE_DECISION.md`. Added the six requested `docs/phases/phase-04/` artifacts.
- Added `web/js/inspector/{copy,detail,events,examples,mount,observe,panel,timeline}.js` and `web/css/pages/inspector.css`.
- Updated `web/js/{core/api,services/auth,components/form}.js`, the five page modules for registration, login, forgot-password, reset-password and Security, `web/js/i18n/{en,tr}.js`, `web/css/pages/{auth,security}.css`, and `web/security.html`.
- Added `tests/unit/inspector.test.js` and `tests/e2e-dotnet/inspector.spec.js`. Existing .NET, Express and portable test files were preserved.

## S. Deferred Work and Known Limitations

The remaining upload and file-integrity Inspector scenarios and their authorized server projections belong to Phase 5. Production telemetry transport, shared admission, certificate and key operations and external recovery delivery remain outside this scope. Instructor mode is a browser modal with synthetic lessons. Final classroom presentation packaging and curated export belong to Phase 7. Accessibility evidence covers the exercised keyboard, focus, viewport, theme contrast and reduced-motion behavior.

## T. Phase 5 Readiness

The four authorized Inspector scenarios are implemented. Independent Phase 4 review and a separate coordinator decision are required before Phase 5. [Phase 5 handoff](PHASE_5_READINESS.md)

**READY FOR INDEPENDENT PHASE 4 REVIEW**
