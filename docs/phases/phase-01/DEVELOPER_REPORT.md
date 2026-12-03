# AFTER/FORM — PHASE 1 IMPLEMENTATION & ARCHITECTURE REPORT

**Date** 2026-12-01 · **Branch** `main` · **HEAD** `763da4424e3419d118454d1d319cb22d536baa81`

## A. Executive Summary

Phase 1 stabilizes the 14-operation API, updates the Express reference where necessary, and specifies the ASP.NET Core, Identity, EF Core, MySQL and Compose target. It also defines the Security Inspector's interface, redacted event policy, replay and six instructor storyboards. The final run passed 214 Node tests and 13 installed Chrome tests. The frontend TypeScript check, OpenAPI regeneration and repository whitespace check succeeded. The source tree contains no Phase 2 backend implementation and no Inspector instrumentation or UI.

The Phase 0 Developer and independent Reviewer reports and the approved phase decision were available. I read the workflow, verified the canonical interim PDF and worked in the named local checkout as a single Developer. The supplied AGENTS workflow was already present in the root file. [Phase workflow](../README.md) · [Phase 0 Developer](../phase-00/DEVELOPER_REPORT.md) · [Phase 0 Reviewer](../phase-00/REVIEWER_REPORT.md) · [Phase 0 decision](../phase-00/PHASE_DECISION.md) · [Interim report](../../reference/PROJECT_INTERIM_REPORT.pdf)

## B. Phase 0 Findings Addressed

| Finding | Phase 1 resolution and evidence |
|---|---|
| Malformed JSON at forgot-password, logout and reset | Documented code-only 400 `validation.failed` with valid CSRF. Retained empty logout 204 and precedence for `csrf.invalid`. The reset code was already allowed. Existing conformance and independent fixtures exercise the parser branches. |
| Forgot accepted missing or malformed email | Validated the shared email rule before lookup. Kept the IP limiter and identical empty 202 for valid known and unknown addresses under equivalent limit state. Fixtures cover absence, wrong type, invalid format, accepted parity and 429. Public response timing still needs target assessment. |
| Pagination ceiling and duplicate/blank values | Made page 1–999,999 explicit in the Express parser and OpenAPI. Retained existing six ASCII digit limit and single-empty default. Duplicates are field errors. Defined UUID tie-break and target Turkish numeric title sort parity. |
| Standard JSON Schema length differs from JavaScript | Preserved UTF-16, including trim semantics, using an annotated extension and independent boundary fixtures. The schema helper now counts code points for standard JSON Schema keywords. |
| Artist upload role gap | Artist-only list and upload now enforced by the API. Owner-or-admin shared detail and playback are explicit. Admin business routes retain administrator authorization. |
| Media metadata and implicit methods | Media documents 206, 416 and Content-Range with private cache and nosniff headers. Supports a single case-insensitive bytes range, ignores unsupported/multi-range and If-Range, and applies authorization before serving. HEAD follows GET policy without a body and ignores Range. OPTIONS returns the same JSON 404 across API paths. |
| Derived key-width coverage | Existing storage test now asserts exactly 32 bytes and derives its expected 32-byte value independently of the stored record length. |
| Reset/login race, data durability and Lab accuracy | Designed credential-version gating, transactional reset and media staging/reconciliation, with deterministic tests planned. The runtime mock race, file-failure hardening and the reviewed stale avalanche UI issue remain assigned to later phases. |

## C. API Contract Decisions

[API contract decisions](API_CONTRACT_DECISIONS.md) contain the complete operation matrix, auth/role/ownership and CSRF rules, request and error semantics, status/body handling, headers, Unicode, query serialization, sorting and media policy. [Machine-readable contract](../../openapi.yaml)

The chosen alternatives preserve existing valid frontend requests and clamp implicit behavior that offered no same-origin client value. Parsing is limited to JSON presented on POST/PATCH and follows CSRF. Malformed parser responses stay coded rather than becoming framework-specific errors. A valid recovery address always produces empty 202 within the limit. Duplicate registration remains a deliberate, documented 409 trade-off. Artist pages and staff review maintain dedicated lists. Administrators keep explicitly authorized single-record and playback access. Media uses the server's existing single-range sender with a bounded compatibility policy. The Express baseline and Phase 1 fixtures establish parity for these choices. Target acceptance uses the same fixtures and additional cases.

Important frontend expectations preserved include same-origin cookies and `/api`, localized error codes, upload 201 with Location, accepted 202, empty 204, the 401/403/404 distinction, partial-content bytes and the current 416 total-length header.

## D. Contract Changes and Regression Tests

The updated generator supplies role/ownership annotations, a method/query policy, exact UTF-16 length semantics, new 403 branches, malformed JSON code enums, and private media headers. The checked-in YAML is the generated output. Since the generator and Express share some values, a separate fixture file specifies 44 literal request/response expectations in six groups with no constants imported from production. The loopback test adapter arranges synthetic accounts, CSRF cookies and a private media fixture. A future .NET adapter can exercise the same JSON cases over HTTP.

The existing conformance suite now exercises malformed JSON on the three named endpoints, verifies the two new 403s and validates the values of documented response headers. The store assertion pins the 32-byte derived length. The final Node count is 214, an increase of six registered tests over the reviewed 208-test baseline. [Independent fixtures](../../../tests/contract/phase-01-cases.json) · [Loopback runner](../../../tests/integration/contract-policy.test.js) · [Conformance tests](../../../tests/integration/contract.test.js)

## E. ASP.NET Core Target Architecture

Select one ASP.NET Core web project with feature folders, a clear HTTP policy layer, Identity, one EF DbContext and a private file adapter. A distinct test boundary runs real MySQL checks and HTTP compatibility fixtures. Static files and the current API remain on the same origin. Compose uses private MySQL, a one-shot migration task and an app that waits for migrations. Credentials, HMAC keys and protection keys are injected separately and kept out of deployment logs and images.

Phase 2 pins SDK 10.0.404, the ASP.NET Core runtime and EF Core/Identity 10.0.15, Oracle MySQL EF provider 10.0.12 with MySql.Data 26.10.0, MySQL 8.4.13.1 and Compose 5.5.1. Published package metadata and official image tags support the selection. Lock graph, Linux/platform digest mapping, actual restore/build, MySQL migrations and running stack remain unverified and are explicit exit gates. [Target architecture and primary version sources](TARGET_ARCHITECTURE.md)

## F. MySQL and EF Core Data Model

Use normalized-email uniqueness, required relationships and optimistic status revision, explicit owner and storage constraints, binary SHA-256 digests and UTC times. Apply canonical UUID tie-breaks. Specify distinct Turkish search folding and numeric ICU title ordering with a verified provider implementation. Session state and reset state live in relational tables. Credential version coordinates their transactions. Volume writes use staging, commit visibility and reconciliation. Start with fresh synthetic fixture accounts and media. An import of mock format credentials would need a separately verified conversion or rehash plan. [Data model](DATA_MODEL.md)

## G. Authentication, Password, Session and CSRF Design

Select Identity V3 using PBKDF2-HMAC-SHA512, 220,000 iterations, 16-byte fresh random salt and a 32-byte subkey. The verifier reuses stored validated parameters and delegates comparison to Identity. Preserve the current password wire policy and define work-factor upgrades, bounded invalid-record handling and separate NIST alignment considerations.

Use the current throttle semantics and generic failure response with warmed unknown-account work. Sessions use opaque protected cookies, server-side expiry and revocation checks, and a credential version verified under the same user lock as reset. Reset consumption, password update and all old session revocation commit atomically. Both reset/login commit orders are covered by explicit barrier-based test designs.

Compared with framework antiforgery, the selected live session-bound HMAC-SHA256 approach has more validation and key management work but directly preserves the university project's keyed hashing use. It uses standard cryptographic primitives, paired cookies, fixed-time validation and explicit lifecycle tests. The public header and JSON contract are unchanged. [Authentication and CSRF decision record](AUTH_SECURITY_DECISIONS.md)

## H. Live Cryptographic Security Inspector Architecture

Define a reusable timeline and replay UI with the three visible source labels, expandable detail panels, keyboard stepping, and an instructor mode. Use browser lifecycle observation for short/anonymous actions, authorized redacted server milestones for completed uploads, and fixed, versioned synthetic examples for algorithm internals. Existing Hash Lab helpers and visual components are mapped to the intended implementation. Keep 202/204 bodyless. A later authenticated upload header and trace-read endpoint can provide the server view. Versioning, source-stage enums, measure clocks, byte caps, error states, ordering and retention are part of the design. [Inspector design](SECURITY_INSPECTOR_DESIGN.md)

## I. Inspector Presentation Storyboards

The six scenarios cover registration, login, password reset, CSRF, upload and local verification. Each has a user action, actual work, permitted observations, instructor steps, mathematical detail, replay behavior, privacy limits and verification. Checked synthetic numerical examples cover PBKDF2 U values and XOR, a published HMAC-SHA256 vector and the 124-bit SHA-256 avalanche comparison. Native measurements stay distinct from educational intermediate states. [Instructor storyboards](SECURITY_INSPECTOR_STORYBOARDS.md)

## J. Security and Privacy Assessment

- API policy encodes artist versus administrator scope, owner-concealing 404 and before-body CSRF validation. Ordinary auth response timing, cookie restart, full TLS behavior and target MySQL locks need the Phase 3/6 checks.
- Inspector projection suppresses secrets, real user-linked salt/derived material, raw exceptions, sensitive timings and account existence branches. Upload traces require the original user, current session and resource access, with bounded retention. Replay runs over captured or synthetic data and never resubmits a mutation.
- The mock remains a loopback development service with a local outbox, process-local throttles and a source-derived credential race. The target design removes the fixture surface and tests credential and session consistency. It preserves Hash Lab educational implementations and standard crypto primitives for live operations.
- The academic source describes actual HMAC-SHA256 and distinguishes it from independent educational examples. The planned feature visibly carries provenance, and an absent server observation remains unavailable. [Inspector rules](SECURITY_INSPECTOR_DESIGN.md) · [Security lifecycle and tests](AUTH_SECURITY_DECISIONS.md)

## K. Files Added or Modified

| File | Change |
|---|---|
| `README.md` | Aligns scope, wire documents and target auth/CSRF handoff. |
| `dev-mock/README.md` | Documents role, recovery, media and independent cases. |
| `dev-mock/openapi.mjs` | Defines the generated contract changes and policy annotations. |
| `dev-mock/routes/api.mjs` | Limits JSON body parsing to mutations and handles OPTIONS uniformly. |
| `dev-mock/routes/auth.mjs` | Validates recovery email before account lookup. |
| `dev-mock/routes/common.mjs` | Makes the existing pagination ceiling explicit. |
| `dev-mock/routes/demos.mjs` | Enforces artist list/upload role and stabilizes media range and HEAD. |
| `docs/ARCHITECTURE.md` | Aligns API summaries, validation and target design links. |
| `docs/openapi.yaml` | Regenerated contract mirror. |
| `tests/contract/phase-01-cases.json` | New portable independent HTTP fixture values. |
| `tests/integration/contract-policy.test.js` | New six-group Express fixture driver. |
| `tests/integration/contract.test.js` | Added error and role cases and documented header-value validation. |
| `tests/integration/schema.js` | Supplies correct schema code-point and project UTF-16 validation. |
| `tests/integration/store.test.js` | Pins the 32-byte record assertion and reference derivation width. |
| `docs/phases/phase-01/API_CONTRACT_DECISIONS.md` | Full wire contract and mock/target policy. |
| `docs/phases/phase-01/TARGET_ARCHITECTURE.md` | Backend layout, compatibility pins and deployment design. |
| `docs/phases/phase-01/DATA_MODEL.md` | Tables, constraints, concurrency, collation and lifecycle. |
| `docs/phases/phase-01/AUTH_SECURITY_DECISIONS.md` | Authentication, revocation, reset race and genuine CSRF HMAC design. |
| `docs/phases/phase-01/SECURITY_INSPECTOR_DESIGN.md` | Versioned events, allowlists, transport, UI and replay. |
| `docs/phases/phase-01/SECURITY_INSPECTOR_STORYBOARDS.md` | Six technical classroom scenarios. |
| `docs/phases/phase-01/TEST_STRATEGY.md` | Phase-specific acceptance tests and shared fixture reproduction. |
| `docs/phases/phase-01/PHASE_2_READINESS.md` | Reviewer-gated implementation handoff. |
| `docs/phases/phase-01/DEVELOPER_REPORT.md` | This report. |

At start, the Git index and tracked working tree had no changes. Six workflow, Phase 0 and reference files were already untracked. At completion, this phase adds eleven untracked files and modifies twelve tracked files. The six existing files match their starting SHA-256 values. HEAD and branch remain the same, with nothing staged. The dependency lock, application frontend and Hash Lab implementations are unchanged. Phase 1 Reviewer and Decision files are reserved for separate sessions.

## L. Verification Commands and Test Results

Environment: Windows 11 Pro x64 build 26200, PowerShell 7.6.9, Node 24.21.0, npm 11.19.0, Chrome 158.0.8127.89, Playwright 1.64.1, Express 5.3.0, Multer 2.5.0 and TypeScript 7.0.2. Integration servers used disposable loopback data. Playwright ran installed Chrome on a free local port 3200 with one worker.

| Executed command | Observed final result |
|---|---|
| `npm.cmd ci --ignore-scripts --no-audit --no-fund` | Exit 0. Installed 78 packages in the currently opened repository, where `node_modules` was absent. |
| `npm.cmd ls --depth=0` | Exit 0. Four direct dependency versions listed above. |
| `npm.cmd run openapi` | Exit 0. Regenerated `docs/openapi.yaml`. Its equality with the generator passed in the final integration suite. |
| `npm.cmd test` | Exit 0. **214 passed**, 0 failed, cancelled, skipped or todo. 46 suites and 15.917 s reported by Node. |
| `npm.cmd run check` | Exit 0. Strict, no-emit frontend JS TypeScript check with no diagnostics. |
| `npm.cmd run e2e` | Exit 0. **13 passed**, 0 failed and 0 skipped in Chrome in 22.2 s. A color environment warning did not affect the run. |
| `npm.cmd audit --json` | Exit 0. Registry returned zero advisories for 97 entries in its reported dependency inventory. |
| `node node_modules/@playwright/test/cli.js test --list` | Exit 0. Discovered 13 cases in six files. |
| `node --input-type=module -` | Exit 0 for the loopback pre-change method probe and for the synthetic Node crypto calculations referenced in the storyboards. The former showed implicit OPTIONS and HEAD behavior. The latter matched the displayed PBKDF2/HMAC results and verified the 124-bit distance. |
| `dotnet --list-sdks` and `docker compose version --short` | Exit 0. Local SDK 10.0.401 and Compose 5.5.1. These are discovery commands. No Docker service, .NET restore or MySQL test was started. |
| `git diff --check`, `git status --short --branch -uall`, `git rev-parse HEAD` | Exit 0. No whitespace errors. Unstaged changes match the inventory. Same branch and commit as at start. Existing references and independent reports were checked separately by SHA-256. |

**Initial verification interruption.** The first parallel attempt placed TEMP/TMP inside Playwright's `test-results/`, which is managed and cleared by the runner. That invalidated its own scratch and caused Node reset-hook errors. Two redirected Playwright starts stalled before running cases and were stopped. I moved scratch into a newly created ignored directory under `node_modules/.cache/` and used direct console output for Playwright. The final results above come from the corrected setup and the final contract code. No pre-existing working data was used for tests.

For reproduction, set TEMP/TMP to an empty private directory outside `test-results/`, leave the configured port free, use the locked dependency versions and run the commands from this checkout. The independent adapter can also be run on its own with `node --test tests/integration/contract-policy.test.js` if an isolated rerun is useful. [Verification strategy](TEST_STRATEGY.md)

## M. Open Decisions, Risks and Deferred Work

| Outstanding item | Owner phase and completion criterion |
|---|---|
| Runtime proof of target pins, image digests, migrations, collation and ICU parity | Phase 2. Reproduce clean restore, local Compose with disposable volumes, restart, schema and fixture ordering before calling them verified. |
| Auth concurrency, recovery delivery, request timing, CSRF restart/rotation | Phase 3. Deterministic stale-login/reset and duplicate cases, strict cookie and separate-session tests, real password-format verification and equivalent failure projections. |
| Server event privacy and playback implementation | Phases 4–5. Reject disallowed events at serialization, prove source labels, fail cross-user/session reads, and show replay makes no mutation or private file reads. |
| File/metadata crash consistency and proxy-level limit | Phases 5–6. Interrupted and forced-failure runs, actual inclusive boundary, tested 206/416 byte delivery and no private static access. |
| Avalanche stale-state fix, PBKDF2 duration wording and accessibility breadth | Phases 4 and 7. Invalidate stale digest computations, describe actual timing variability and verify all six scripted instructor flows under keyboard and reduced motion. |

If the project later chooses different HMAC semantics, email migration, part-range policy or Unicode limits, record the change in the canonical contract and verify both implementations. Those choices are established for the current design.

## N. Phase 2 Implementation Readiness

The required Phase 1 designs and independent wire fixtures now define enough behavior to begin the foundation once independent review approves advancement. Phase 2 starts from the pinned versions and verification gates, the same-origin frontend, the fresh synthetic seed policy and the agreed persistence model. The target implementation, database, Inspector and its approval gates belong to their assigned phases. [Handoff](PHASE_2_READINESS.md)

**READY FOR INDEPENDENT PHASE 1 REVIEW**
