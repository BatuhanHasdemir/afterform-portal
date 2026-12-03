# Phase 5 readiness handoff

Phase 4 provides the reusable panel, format discriminator, tab-local recorder, synthetic lesson catalog and keyboard player for registration, login, password recovery and CSRF. Advance only after independent Phase 4 review and a coordinator decision.

Phase 5 still owns MP3 upload and file-integrity workflows, any authorized upload trace transport and the corresponding ownership, size, private-media and range behavior. Add source/stage allowlists and byte caps for those operations through the approved design. Keep transport bytes distinct from server file counts. Apply authenticated trace ownership and retention before any server event becomes visible. Existing authentication flows should continue to use approved browser-only outcomes.

The shared SHA-256 view already uses Hash Lab formulas and the synthetic abc trace. Actual file bytes, names, owner identifiers, private digests and trace locators need separate source and retention review before any Phase 5 event change. Production delivery, TLS, key custody and admission remain Phase 6 work. Final presentation packaging and curated export remain Phase 7 work. [Approved Inspector design](../phase-01/SECURITY_INSPECTOR_DESIGN.md) · [Phase 4 event boundary](EVENT_SCHEMA_AND_PRIVACY.md)
