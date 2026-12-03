# AFTER/FORM — PHASE 4 ASYNCHRONOUS INSPECTOR MOUNT REMEDIATION REPORT

### A. Executive Summary

The authentication form and its layout wrapper now arrive together in the initial HTML. When the optional module resolves, the Inspector appends its disclosure beside the wrapper. Chrome preserved active editing across that insertion on all four authentication pages.

### B. Repository Baseline and Change Inventory

Local branch `main`, HEAD `763da4424e3419d118454d1d319cb22d536baa81`. The starting tree had 31 modified tracked files and 111 untracked files. All 318 paths in the independent review manifest matched by SHA-256. Its completed recheck report accounted for the 319th file. The before-state file listing and snapshot manifest are in the private scratch directory `%TEMP%/af-mount-4db7c985`. Final status was 35 modified tracked files and 113 untracked files, with zero staged changes. Historical reports were preserved.

### C. Independent Reviewer Finding

The Reviewer saw registration and sign-in lose active input when the optional module arrived, including on a throttled Chrome connection. A later successful run could coexist with the race. [Independent recheck](REVIEWER_RECHECK.md)

### D. Root Cause: Async Import and Live Form Reparenting

The auth page starts the dynamic panel import and continues installing the original form handlers. In the old mount, a new detached div received every child of the auth container, including the focused form. Reconnecting the same input node preserved its identity but Chrome had already moved focus to BODY. Subsequent keystrokes could miss the field and local validation could prevent a POST. Recovery pages used the same mount.

### E. Corrected Mount Architecture

Each HTML entry point owns its primary wrapper from parsing onward. The resolved panel appends only its own disclosure to the host. The existing grid still uses these two siblings. Cleanup owns the disclosure subtree. The page's form and its editing state require no focus-restoration callback.

### F. Form Connectivity and Focus Preservation

The regression holds only the optional module, starts actual keyboard entry, then releases the module. It compares the original input and form handles, connectivity, focus, blur count, scroll position and complete typed value. Subsequent characters are delivered using the keyboard without refocusing. The former implementation failed the registration and login assertions in the isolated control.

### G. Registration Browser Verification

Typing an email across module resolution preserved the prefix and suffix. The completed form issued one registration POST and the server returned 201. The open disclosure reported that status. Both repeated registration cases passed.

### H. Login Browser Verification

Invalid login preserved email editing, issued one POST and reported 401. Valid login preserved password editing and the caret, issued one POST and reported 200. Each case passed twice more under the repeat run. Private fixture values were compared inside the browser.

### I. Real Network Throttling Verification

A separate installed-Chrome test disabled the network cache and enabled 290 ms latency, 80,000 bytes/s download and 32,000 bytes/s upload via CDP. It used no interception. Four keystrokes arrived before the Inspector existed. A selected middle range and the active password field survived the Inspector's arrival. The next keystroke replaced exactly the selected range.

### J. Optional Module Failure Isolation

Aborting the panel import during editing preserved focus and values in all five form scenarios. Normal submit handling produced 201, 401, 200, 202 and 400 respectively. Each scenario observed exactly one intended POST.

### K. Recovery Forms and Other Affected Pages

Both recovery forms use the stable wrapper. Forgot-password accepted the submitted address with 202. Reset-password accepted typing and submitted its intentionally fictional proof to the normal rejection path with 400. Successful reset through private Local delivery remains covered by the inherited browser suite.

### L. Accessibility, Selection and Keyboard Behavior

The password test checked both caret endpoints. The cold-load test checked replacement of selected text. Chrome's CDP IME kept a Japanese composition active across module arrival and committed the expected characters. A separate Tab and Shift+Tab test exercised focus order, typing through mount, and typing after removing the Inspector. This verifies the tested Chromium input path. Native Windows IME candidates, autofill providers and assistive technologies were outside the measured coverage.

### M. Inspector Privacy and Replay Regression

The 15-case privacy, accessibility and localization suite exercises immediate close, expiry, stale responses, replay, Instructor isolation and safe event surfaces. The original browser suite also checks real auth, recovery, failure isolation and synthetic cryptographic material.

### N. Responsive Layout Verification

Installed Chrome captured synthetic-only views at 1365 px dark, 390 px light and dark, 680 px light and 320 px light. Visual inspection showed the form and timeline side by side on desktop and the timeline below the form at smaller widths. Browser geometry checks confirmed separation and absence of horizontal overflow. The Instructor dialog opened and Escape restored launcher focus at each width. The delayed and unavailable tests also compared the scroll offset around module completion.

### O. Independent Build, MySQL and Test Results

The actual tracked and untracked source was copied and hash-verified outside the checkout. The isolated Compose project was `afterform-p3-remp44db7c985` at `127.0.0.1:5271`. The old-code control and the corrected run used this new project's private volume. Before outage testing the harness verified the app and database service and project labels, the mounted MySQL volume's project label, and the loopback port. A scratch Compose override selected unused /28 networks. The host used Windows with installed Chrome 158, Node 24, Linux amd64 Docker, .NET SDK 10.0.404, ASP.NET Core 10.0.15 and MySQL 8.4.13.

In the commands below, `@c` supplies `-f compose.yaml -f $w/ipam.json -p afterform-p3-remp44db7c985`. The browser command prefix `PW` denotes `npx.cmd --no-install playwright test -c playwright.dotnet.config.js`. Each browser run used a distinct external `--output` directory. The runner restarted only its own app between rate-sensitive suites. Counts are passed/failed/skipped.

| Command | Exit | Result |
|---|---:|---|
| `PW inspector-mount.spec.js -g 'delayed register-email\|delayed login-email'` on old code | 1 | 0/2/0, both lost editing state at mount |
| `docker compose @c --profile verification build app verify` | 0 | Release build and publish using pinned images |
| `docker run --rm afterform-p3-remp44db7c985-verify:phase3 restore Afterform.slnx --locked-mode --force` | 0 | All three projects restored with locked dependencies |
| `docker compose @c up -d --wait app`, then `docker compose @c run --rm --no-deps migrate` | 0 | New database migrated and became ready, repeat was up to date |
| `docker run --rm afterform-p3-remp44db7c985-verify:phase3 test tests/Afterform.UnitTests -c Release --no-build --no-restore` | 0 | 22/0/0 |
| `docker compose @c --profile verification run --rm --no-deps verify` | 0 | 42/0/0 against MySQL |
| `npm.cmd ci --ignore-scripts --no-audit --no-fund`, `npm.cmd run check`, `npm.cmd test` | 0 | Clean TypeScript, 227/0/0 Node |
| `npm.cmd run e2e -- --trace off` | 0 | 13/0/0 Express Chrome |
| `PW inspector-mount.spec.js` first run | 0 | 17/0/0 |
| `PW inspector-mount.spec.js -g 'delayed register-email\|delayed login' --repeat-each=2` | 0 | 6/0/0 |
| `PW inspector-mount.spec.js -g 'Tab across'` | 0 | 1/0/0 additional navigation and disposal case |

| `PW inspector-mount.spec.js` final complete run | 0 | 18/0/0, includes the additional keyboard and disposal case |
| `PW inspector-remediation.spec.js` | 0 | 15/0/0 |
| `PW auth.spec.js inspector.spec.js` first run and separate repeat | 0, 0 | 9/0/0 then 9/0/0 |
| `node --test tests/contract/dotnet-auth-cases.mjs` | 0 | 20/0/0 HTTP cases, 21 including the parent |
| `node --test tests/contract/dotnet-auth-rates.mjs` | 0 | 1/0/0 |
| `node --test tests/contract/dotnet-auth-outage.mjs` | 0 | 1/0/0, all 19 HTTP observations matched, zero unhandled faults, five sanitized errors |

The old control was the only run that failed. The corrected first run, focused repeats, complete mount suite and both inherited browser runs showed no intermittent focus or submission failure.

### P. Files Changed

The four HTML entry points are `web/login.html`, `web/register.html`, `web/forgot-password.html` and `web/reset-password.html`. The common mount lives in `web/js/inspector/panel.js`. New deliverables are `tests/e2e-dotnet/inspector-mount.spec.js` and this report.

### Q. Remaining Risks and Deferred Work

The execution evidence covers installed desktop Chrome on Windows. Mobile widths used desktop Chrome viewports. The keyboard and IME checks do not establish behavior for other browsers, physical phones or native screen readers.

### R. Readiness for Independent Re-Review

| Original failure | Source-level cause | Correction | Old-code detector | Corrected result | Limitation |
|---|---|---|---|---|---|
| Active input lost focus during optional startup | Live form moved into a detached wrapper | Parser creates the stable wrapper and mount appends the Inspector sibling | Delayed registration and login failed 2/2 | Keystrokes, selection and expected HTTP outcomes preserved in controlled and cold-network checks | Chrome coverage as described above |

**READY FOR INDEPENDENT PHASE 4 MOUNT RE-REVIEW**
