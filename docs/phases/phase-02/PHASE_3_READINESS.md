# Phase 3 implementation handoff

Proceed after independent Phase 2 review and the coordinator's phase decision. The foundation establishes the real persistence, hosting and configuration boundaries Phase 3 needs. This handoff does not approve progression by itself.

## Available to the next phase

- The digest-pinned app, migration and MySQL services run with separate credentials. The application reads its secret file and rejects missing configuration. The initial migration and an idempotent rerun succeeded.
- EF Core Identity stores, roles and the widened username/email mapping work in MySQL. Unique normalized email, UUID conversion, optimistic revision, verified collation and UTC mappings are available. Recovery and session rows are schema only.
- The frontend, Hash Lab and shared Phase 1 contracts are byte-preserved. The ASP.NET host provides deterministic fallback, private storage isolation and liveness/readiness. Express provides the complete existing browser workflows while the .NET target gains features.

## Phase 3 acceptance that remains

Implement Identity registration and verification at the approved PBKDF2 profile, bounded credential validation, session issuance and authoritative validation, login throttles, transactional recovery and revocation, and the approved live HMAC-SHA256 CSRF design. Test the reset/sign-in race in both lock orders using barriers and real MySQL. Add exact auth contract cases, cookie security, key lifecycle, restart and protected endpoint tests. No existing migration or Foundation test establishes operational authentication behavior.

The Local HTTP profile is loopback-only at the host. Before external deployment, configure trusted TLS and the key-ring protection policy. Windows native ICU and ARM64 were not exercised. Maintain the Ubuntu ICU pin and test migration of persisted sort keys before changing it. The Phase 1 Reviewer’s UTF-8 and conditional media observations remain with the endpoint implementation phases. Inspector telemetry and UI remain Phase 4 or later. [Auth decisions](../phase-01/AUTH_SECURITY_DECISIONS.md) · [Migration evidence](MIGRATION_VERIFICATION.md) · [Foundation runbook](FOUNDATION_RUNBOOK.md)
