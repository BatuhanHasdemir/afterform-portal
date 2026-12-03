# AFTER/FORM — Phase 0 Decision

- **Status:** APPROVED — READY FOR PHASE 1
- **Reviewed date:** 2026-12-01
- **Audited commit:** `763da4424e3419d118454d1d319cb22d536baa81`
- **Evidence:** `DEVELOPER_REPORT.md` and `REVIEWER_REPORT.md` in this folder.
- **Independently reproduced baseline:** 208 Node tests passed; 13 Chrome E2E scenarios passed; TypeScript check passed.
- **Next phase:** Phase 1 — API Contract, Target Architecture & Live Cryptographic Security Inspector Design.

## Key items to carry into Phase 1

- Decide the artist-only upload policy and specify roles/ownership per endpoint.
- Stabilize malformed JSON, forgot-password, pagination, Unicode and media HTTP contracts.
- Decide the live HMAC-SHA256 CSRF design without misrepresenting framework antiforgery.
- Define .NET/EF Core/MySQL provider and migration compatibility, including synthetic seed vs. legacy-record migration.
- Design Inspector privacy allowlists, trace access/retention, realistic operation events, educational fixtures and replay.

## Deferred implementation risks

- Password reset vs. concurrent login; transactional reset and credential-version checks (Phase 3).
- Avalanche stale result after invalid input (Phase 4 / UI refinement).
- Upload/metadata atomicity, disk errors and cancellation paths (Phases 5–6).

Phase 0 approval means architecture planning may start; it does **not** mean the target backend or Inspector is implemented.
