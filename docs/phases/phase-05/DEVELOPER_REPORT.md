# AFTER/FORM — Phase 5 Developer Report

### A. Executive Summary

Phase 5 connects the artist and administrator portal to ASP.NET Core and MySQL. The implemented path covers incremental MP3 hashing, private range playback, persistent reviews, two more Inspector lessons and session-bound upload projections. The separate evidence record identifies the executed checks and any outstanding verification.

### B. Repository Baseline and Approved Dependencies

The clean starting checkout was branch `dev-alper` at commit `5c235c9`. The application uses the existing .NET 10 solution, pinned EF Core and Connector/NET, MySQL 8.4, native JavaScript and Docker Compose. Verification copies the live working tree, including new files. The test project uses its own volume, private secrets and loopback port 5281.

### C. Phase 4 Handoff and Preserved Guarantees

The recorded coordinator decision cites the final independent Phase 4 mount review. The shared Inspector retains the same stable auth wrappers, keyboard behavior, renderer, privacy cleanup and opt-in capture. The new hosts sit beside their existing upload and verification controls. [Phase 4 decision](../phase-04/PHASE_DECISION.md)

### D. Architecture and Feature Boundaries

`DemoHttp` maps the feature routes. It invokes private media upload, audio serving and trace services. The HTTP pipeline keeps cookie validation and CSRF before the protected handler. Endpoint metadata defers body parsing for the upload and review endpoints until their role filters finish authorization.

### E. EF Core Schema and Migration Changes

The existing foundation migration already provides the demo entity, foreign key, constraints, timestamp precision, binary digest and revision. The additive review-queue migration and snapshot add an index over status, CreatedAt and ID. The application connection specifies utf8mb4 so the Connector/NET encoder preserves Turkish and supplementary Unicode characters. Earlier migrations were retained. [Connector/NET character-set option](https://dev.mysql.com/doc/connector-net/en/connector-net-8-0-connection-options.html)

### F. Streaming MP3 Upload and Validation

The upload tracks real file bytes in bounded reads. The file limit is 100 million bytes and the separate multipart transport limit is 101 million. Validation checks canonical fields, one nonempty file, a safe display basename, .mp3 extension and ID3 or MPEG Layer III evidence. The client MIME type is advisory.

### G. SHA-256 Calculation and Integrity Storage

Each staged chunk enters IncrementalHash. MySQL persists the 32 binary bytes, and authorized DTOs encode them as lowercase hex. The Integration test compares the resulting file bytes, digest and database value with independent .NET SHA-256.

### H. Private Storage, Failure Cleanup and Reconciliation

The server flushes and moves the staged file inside the private volume before it saves ready metadata. Failed staging cleans up immediately when the filesystem permits. Reconciliation protects active write leases and preserves final blobs with a committed row. The one-hour grace period protects the uncertain commit interval. [Media implementation](MEDIA_AND_STORAGE_IMPLEMENTATION.md)

### I. Artist Demo List and Detail

The artist list starts from its own rows before filtering or counting. Count and page queries use one read snapshot. Stable UUID tie-breaking follows the requested order. Owner and administrator reads use the public DTO. Another artist's lookup returns the same 404 as an unknown ID.

### J. Authorized Audio Streaming and HTTP Range Semantics

A 200, 206 or 416 is chosen after authorization and a private file open. GET uses full, bounded, suffix or open-ended reads as applicable. HEAD ignores Range. If-Range and unsupported range forms get the full response. Headers are private and no-store, and the middleware supplies nosniff.

### K. Administrator Review and Concurrency

Only the administrator role reaches the review handlers. Status, normalized optional note, UTC UpdatedAt and the next revision are saved together. A competing revision triggers a bounded retry on the latest row. Folded search escapes literal SQL wildcard characters. [Admin implementation](ADMIN_WORKFLOW_IMPLEMENTATION.md)

### L. Artist and Administrator Frontend Integration

The existing forms, status controls, paths and navigation call the real API. The XHR reports transfer events and its actual HTTP result. The visual digest renderer loads asynchronously through a fallback wrapper. A missing decorative asset no longer interrupts the static import graph for page boot, session navigation or logout.

### M. Security Inspector Upload Scenario

The recorder keeps up to 16 genuine multipart progress events and groups them by source separately from stored file bytes and example data. The current upload can stay open for replay before the Continue link navigates. The synthetic SHA-256 lesson uses the existing schedule, round inspector and feed-forward calculations.

### N. Authorized Server Trace Transport

The successful 201 may carry an opaque correlation ID. The server checks the issuing active session and owner and current demo authorization on every read. It publishes only four fixed redacted events and the permitted byte count. The bounded store enforces five minutes, five traces per session and 100 process-wide. [API extension](API_CONTRACT_EXTENSION.md)

### O. Local File Integrity and Avalanche Demonstration

The browser aborts a superseded FileReader and ignores stale native digest results. Web Crypto compares the selected file against the authorized detail reference locally. The synthetic abc/abb lesson displays two digests, their XOR and 124 differing bits. [Inspector implementation](INSPECTOR_UPLOAD_AND_INTEGRITY.md)

### P. Event Privacy and Replay Guarantees

The media discriminator validates exact stage, source, state and metric shapes. It does not widen the auth discriminator. Only the triggering upload retrieves the snapshot, once. Replay reads the local recorder. Clearing, closing, expiry and navigation drop rendered runtime rows and invalidate earlier captures. Instructor receives only synthetic examples.

### Q. Security Review and Error Handling

Media paths use opaque identifiers beneath a configured private root. Upload and review use the established CSRF/session validation. Audio and traces authorize every read, and pre-stream faults use the sanitized HTTP boundary. A 5xx or interrupted upload may leave the durable result uncertain. Files are never exposed as static resources.

### R. Build and Test Results

The pinned build, Release publish, dependency listings, TypeScript check and contract generation succeeded. The suites recorded 230 Node passes, 40 .NET unit passes and 45 real MySQL integration passes across the two disjoint filters. The dedicated Chrome run recorded 44 cases across four disjoint suites. Express Chrome recorded 13 passes. Exact commands and earlier failures are in the evidence. [Test evidence](TEST_EVIDENCE.md)

### S. Docker and Real MySQL Verification

The isolated project migrates a new MySQL schema and repeats the migration idempotently. The MySQL regression compares applied IDs with the expected migration set, asks EF for model drift and probes the existing least-privilege boundary. The media suite uses the same provider and actual HTTP server. The fault fixture observed a real disconnected upload in staging and confirmed cleanup. Restart preserved the committed digest and media and removed access to previously issued transient traces.

### T. Browser and Accessibility Verification

Real installed Chrome exercises the artist-to-reviewer workflow, real response and projected stages, local comparison, replay without requests, keyboard navigation, mobile viewport, Turkish and English controls, and logout. A controlled failure of fingerprint.js reproduced the reported network symptom without assuming which extension generated the original observation.

### U. Regression Results

All twenty portable auth HTTP cases, the rate-limit check and nineteen signed-in and guest outage observations passed after remediation. The fault audit found zero unhandled exceptions. The Phase 4 Chrome suites passed on the media build. The suites that consume the same IP rate budget run against a fresh app process within the isolated project.

### V. Defects Found and Remediated

The first integration run exposed two old assertions that still described the unimplemented route and the single migration. The replacement assertions retain fallback coverage on an unknown admin path and validate the complete history and model. The first media HTTP run exposed Connector/NET conversion of Turkish İ to a question mark. The app now explicitly selects utf8mb4 and the original exact assertion remains. The portable HTTP suite also found that the first media-header change preserved cookie middleware’s no-cache directive. The final HTTP boundary normalizes API caching to the original no-store value and preserves the explicitly private media variant.

### W. Files Added or Modified

Backend changes are in `src/Afterform.Web/Demos`, the small deferred-body marker, composition root, EF mapping and migration. Frontend changes are in the Inspector, upload and verify integration, i18n and optional digest illustrations. Verification adds media-specific unit, HTTP, MySQL and Playwright cases. The generator and OpenAPI document include the trace read.

### X. Known Limitations and Remaining Risks

Storage recovery assumes one writer per private volume and an atomic move on one filesystem. A filesystem loss after commit can make media unavailable. The MP3 check identifies an approved prefix and extension. Local hashing uses Web Crypto with bounded file selection and depends on browser support. Phase 5 does not establish production multi-instance behavior.

### Y. Independent Reviewer Handoff

Reproduce the verification from an isolated copy and use the exact Compose project scope described in the evidence. Review the private-file life cycle, scoped trace access, projection schema, UTF-8 byte fidelity, both browser locale flows, and the negative HTTP cases. Repeat the functionality with a fresh database and retain any failed-run evidence.

### Z. Phase 6 Readiness

This report is Developer evidence for a separate independent review. The coordinator decision governs advancement. [Phase 6 readiness](PHASE_6_READINESS.md)

**IMPLEMENTED AND DEVELOPER-VERIFIED — READY FOR INDEPENDENT PHASE 5 REVIEW**
