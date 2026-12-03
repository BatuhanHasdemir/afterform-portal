# Live Cryptographic Security Inspector design

The Inspector follows real portal actions and lets students inspect their cryptographic principles. It records only observations that were actually available at approved boundaries. Algorithm internals use versioned synthetic examples. The source label remains visible on timeline entries, expanded views, fullscreen, printed equivalents and replay.

## Interface and modules

At a wide viewport use a two-column feature layout. The ordinary interface occupies about 55% of usable width and the Inspector about 45%, using min-width constraints to protect form and review controls. On constrained viewports put the Inspector after the operation, with a collapsible summary and the same heading and step order. Avoid blocking the primary task with the Inspector. Preserve the original public routes and make the panel reusable across pages.

- `InspectorPanel` renders an ordered timeline, stage details, parameter table, hex/bit panels and interactive diagrams with text/table equivalents. Collapse and expand use native disclosure and semantic headings. Expose accessible labels for diagram cells and selected stages.
- `TraceReducer` validates shape and provenance, orders only supported relationships, handles incomplete sequences and separates event stores by operation/session context. `TracePlayer` supports pause, next, previous, restart and seek over immutable data. Use keyboard arrows and Home/End when focus is on the timeline, a focusable expand/fullscreen control, and Escape with focus restored to the invoker. Controls have ordinary Tab order. Keep reduced motion, 200% zoom, narrow devices, high contrast and screen readers in scope. Avoid announcing each rapid progress update.
- `ExplanationCatalog` binds allowlisted `explanationKey` values to localized content, pre-defined equations, deterministic fixtures and optional interactive input comparison. Use current DOM, formatting and i18n helpers. Reuse `web/js/lab/sha256.js`, `bits.js`, `hex.js`, existing digest charts/fingerprint components, and the keyboard-player model from `pages/lab-sha256.js`. Reuse native Lab `deriveBits` and timing for distinct example runs. For explicit PBKDF2 U steps use the same Web Crypto HMAC primitive on synthetic input in a small teaching adapter.
- `PresentationMode` renders large text and an optional fullscreen view with manual stepping. Main instructor sessions run on synthetic accounts, fixture files and classroom-only configuration. Screenshots, print and portable exports use explicitly curated synthetic traces. Standard account operation traces stay in their initiating tab and privileged server reads have short retention.

A capture-on toggle can govern whether optional trace storage is used. It cannot alter auth outcomes, introduce sensitive projection branches, or delay persistence. The Inspector can show a truthful ordinary browser lifecycle even when no server trace is available.

## Source labels and public boundaries

| Wire source | Visible label | Meaning |
|---|---|---|
| `browser` | **MEASURED IN BROWSER** | Browser-observed request lifecycle, transfer bytes, local file operations and elapsed time measured with the local monotonic clock. |
| `server` | **REPORTED BY SERVER** | A server-observed, permission-checked stage that passed an explicit allowlist. An absent event is shown as unavailable. |
| `example` | **EDUCATIONAL EXAMPLE** | Deterministic algorithm exercise with synthetic values, a separately labeled parameter profile and no production timing claims. |

Use textual labels and icons in addition to color. Server upload byte counts are distinct from XHR transport bytes. Browser progress may include multipart overhead. The actual file digest and committed metadata are distinct boundaries. Example SHA-256 registers are derived from sample bytes and remain separate from the file’s native digest process. Native PBKDF2 has start/finish at the wrapper boundary only. A request can show “working” while pending. A moving animation or count never denotes measured PBKDF2 iterations. A synthetic iteration timeline stays labeled even while paused, sought or stepped. Browser local SHA-256 can measure file read and native digest boundaries without exposing a file buffer or internal compression registers.

## Version 1 event and replay contract

Use a discriminated union. Reject additional properties, unknown enums, duplicate keys and unsupported source-stage combinations before any event enters the Inspector. Producers construct sanitized DTOs directly. No generic event properties, user input strings, or raw exception conversion.

| Field | Type and rule |
|---|---|
| `schemaVersion` | Integer literal `1`. Unknown versions cannot replay. |
| `operationId` | Opaque 128-bit random base64url identifier, 22 characters. Browser creates one per pending local request. Server mints its own for authorized upload retrieval. No locator embeds identity, session or time. |
| `sequence` | Nonnegative integer 0–63, monotonic per `(operationId,source)`. A logical operation may contain multiple source streams. |
| `operation` | `registration`, `login`, `password_reset`, `csrf`, `upload`, `file_verification`. Password reset has distinct request/apply stages. |
| `stage` | One literal in the allowlist below. Order is from approved workflow boundaries and increasing sequence within each source. |
| `source` | `browser`, `server`, `example`. |
| `state` | `started`, `observed`, `completed`, `rejected`, `cancelled`, `unavailable`. Only producer-confirmed observations use completed. |
| `explanationKey` | Optional enum selected by the operation-stage catalog. Unknown future keys give an unavailable explanation, never rendering uncontrolled HTML. |
| `algorithmProfile` | Optional enum `identity-pbkdf2-v1`, `csrf-hmac-sha256-v1`, `file-sha256-v1`, `example-pbkdf2-c2-v1`, `example-hmac-rfc4231-v1`, `example-sha256-abc-v1`. Catalog values are public constants. A real event includes a profile only when its stage actually identifies that operation. |
| `clockScope`, `offsetMs`, `durationMs` | Clock scope when a timing exists, either `browser-monotonic` or `server-monotonic`, matching source. Timings are optional integer milliseconds, bounded 0–1,800,000. Measure from the same origin within one source, never align unsynchronized clocks. Do not export sensitive auth timings. Examples omit clock fields entirely. |
| `metrics` | Optional case-specific object from the table below. No payload property can accept arbitrary strings, raw IDs or cryptographic bytes. |

The complete replay document contains `schemaVersion`, `operation`, a terminal status, approved events and an immutable example recipe/version for the visible lesson. Group by request lifecycle and then by per-source sequence, with server observations linked through the response that supplied them. If timing is equal, sequence resolves order within a source. There is no exact global cross-clock chronology. Buffers may be missing a stage after a timeout, abort or recorder cap. Display a gap with unavailable status, never synthesize evidence. Record a terminal state from browser completion/failure/cancellation. For upload, persistence completes only after the database commit. Timed-out client with unknown server result is shown as unknown rather than a definitive server failure.

### Runtime allowlists

Each cell lists valid stage names and metrics. An omitted source has no runtime stages for the operation in v1. Browser requests can record coarse terminal class from the existing response, with no internal branch decomposition. Examples are separate keys handled by the catalog.

| Operation | Browser stages and metrics | Server stages and metrics | Example scope |
|---|---|---|---|
| Registration | `request_start`, `request_end` with success/validation/duplicate/unavailable class already visible. No timings, identity fields or password lengths. | None for guest paths. | Random salt and a deterministic pair of synthetic salts, PBKDF2 with HMAC-SHA512, output and mock record encoding. |
| Login | `request_start`, `request_end`, `session_observed` when the normal UI confirms success. Only success/rejected/throttled/unavailable. | No public per-stage events for auth outcomes. | Registered example salt reuse, U chain and XOR, fixed-time comparison, new session and token lifecycle. |
| Password reset | `recovery_request_start/end`, `recovery_apply_start/end`. Public validation, accepted/rejected/unavailable only, no per-stage timing. | No public auth/recovery event. | Synthetic token entropy, digest, validity, expiry and single use, new salt and revoked session. |
| CSRF | `token_fetch_start/end`, `request_result`, `refresh_observed` for transport outcomes already received. No token, cookie, raw header or timing. | No per-branch check output in v1. A successful real API request can be described as accepted by policy without claiming measured internal steps. | RFC 4231 synthetic HMAC inner/outer demo plus a separately described sample session binding. |
| MP3 upload | `request_start`, `transfer_progress` with `sentBytes` and optional `totalBytes`, `request_end`, `digest_compared` with match/mismatch/unavailable, optional coarse browser durations for approved stages. | `stream_started`, `stream_completed` with `fileBytes`, `sha256_finalized`, `metadata_committed`. Optional measured stage durations for the same request, no digest, name or locator in trace. Traces start with successfully committed files. | SHA-256 trace on synthetic bytes, progress-versus-completion explanation. |
| File verification | `file_read_start/end`, `sha256_start/end`, `digest_compared` with match/mismatch/unavailable and optional local durations. No file name or bytes, no correlation to any server identifier. | None. The digest reference came from the authorized demo API as part of normal data access. | Digest comparison on two small known inputs, Hamming distance and avalanche. |

Only catalogued outcomes and approved numeric byte metrics are allowed. File byte metrics are 0–100,000,000. XHR transport counts have a separate upper bound of 101,000,000 for the supported form envelope. Drop invalid readings, and sample at most 16 actual transport events. Contract test the discriminator, each source/operation allowed property and rejection of every extra field. The browser local recorder needs no IDs from user inputs, query params, cookies or server diagnostics.

## Transport, privacy and retention

Phase 4 starts with the browser recorder and synthetic explanatory content. Guest auth/reset/CSRF responses remain unchanged, including bodyless 202/204. Do not add correlation headers to those paths. They add no required detail to public timelines. Phase 5 adds approved successful upload traces. On an enabled authenticated upload response, the server can provide `X-AF-Operation-Id`. The initiating XHR binds that returned ID to its own local recorder by request instance and then fetches the separate snapshot. Readers never take a caller-supplied ID as proof of ownership, and no session identifier crosses into the trace document. This header and proposed `GET /api/inspector/traces/{id}` are a future separately documented contract extension. Standard APIs and current response bodies still work without them.

Use one short authenticated read on completion. Server memory retains each completed upload projection for at most five minutes, up to five traces per authorized session and 100 process-wide. Limit to 32 runtime events and 16 KiB per upload snapshot. Cap browser replay to five operations per tab and 30 minutes, with clear-on-logout, identity change and reload. Apply the 64-event format limit even to synthetic timeline summaries. Example stage depth can be rendered separately from a fixed recipe. A replay never triggers a POST/PATCH, rehashes private bytes or retrieves old guest credentials. Cache control is `no-store`. Unavailable, expired, unknown or unauthorized signed-in reads return a uniform 404. Unauthenticated reads return the normal 401. Check the original user, the same live issuing session and current authorization over the associated file on every read. Admin role alone cannot read another session’s trace. Reset, logout and access revocation make earlier traces inaccessible. Drop traces on restart. Retention and loss of detail should be visible in the UI.

SSE or WebSockets would add connection lifecycle, buffering and authorization complexity. XHR covers longer upload transfer and one snapshot covers completed server milestones. For short authentication flows the browser lifecycle is timely, with the detailed mathematics supplied by labeled examples. A later streaming proposal requires a measured educational need and separate error, lifetime and privacy review.

Do not serialize passwords, stored hashes, real user-linked salts, derived keys, reset proof or URL, session credentials, auth/CSRF cookies or values, HMAC keys, account existence, lockout branch details, private file bytes or raw exceptions. Browser observation payloads also exclude raw request/response bodies. Existing authorized digests displayed in the normal product UI do not automatically enter trace records or exports. Projector mode uses classroom fixtures and synthetic input. Apply the same policy to logs and telemetry. Verify equivalent public cases under failed and successful requests. Timing assessment of the external auth response is a separate requirement. [WCAG 2.2](https://www.w3.org/TR/WCAG22/)
