# Phase 2 implementation handoff

Phase 1 provides a stable Express contract and target design for independent review. Begin Phase 2 only after the independent Reviewer report and Phase 1 decision approve advancement. This document describes the handoff.

## Decisions to carry forward

| Area | Decision and first acceptance check |
|---|---|
| HTTP | Preserve all 14 ordinary operations, same-origin routes, bodyless 202/204, explicit role matrix, parser order and single range policy. Run the independent fixtures once the corresponding .NET handlers exist. [API decisions](API_CONTRACT_DECISIONS.md) |
| Platform | One deployable web application, pinned SDK and packages, private MySQL, one-shot migration and retained media and key volumes. Resolve platform digests and prove restore/build/Compose/startup. [Target architecture](TARGET_ARCHITECTURE.md) |
| Data | Fresh synthetic development seeds, no JSON credential import, unique normalized email, explicit ownership, UTC and fixed tie-breakers. Run real MySQL schema, comparison and restart tests. [Data model](DATA_MODEL.md) |
| Security | Identity V3 at 220,000 iterations, credential-version session finalization, atomic recovery/revocation, and actual session-bound HMAC-SHA256 via platform primitives. Phase 2 provides storage and secret configuration. Phase 3 implements and verifies authentication. [Auth and CSRF](AUTH_SECURITY_DECISIONS.md) |
| Inspector | Keep three provenance labels, anonymous observation boundaries, approved upload summaries and synthetic replay. Phase 4 and Phase 5 own implementation. [Inspector design](SECURITY_INSPECTOR_DESIGN.md) · [Storyboards](SECURITY_INSPECTOR_STORYBOARDS.md) |

## First implementation sequence

1. Confirm approved Phase 1 status, then create the pinned solution and clean-lock dependency graph in the current checkout.
2. Resolve the Microsoft and MySQL image digests for the chosen Linux platform. Verify the Oracle package group against the published floor, locked graph and a real MySQL migration. Use an isolated Compose project and volume for all development verification.
3. Add reviewed initial models, mappings and migrations. Verify unique email, ownership and file metadata constraints, UTC, exact delete behavior, collation, ordered ties, and restart persistence. Keep the credential-version and session/recovery shapes aligned with Phase 3 concurrency decisions.
4. Serve the unchanged browser files from one origin, prove static URLs and fallback behavior, separate safe app configuration and secrets, and prevent dev endpoints and sample credentials from entering the normal app profile.
5. Publish a verified Developer report after the Phase 2 checks, then obtain a separate review.

## Unverified or deferred risks

- Package and image compatibility are verified from published metadata only. No target build, database migration, collation, Docker boot or runtime path was run in Phase 1. Verified runtime pins, exact ID/UTC mapping and ICU parity are Phase 2 exit gates.
- Keep the Phase 1 selection of live HMAC-SHA256 unless an independently reviewed academic decision changes that requirement. Phase 3 must prove Secure cookie, stale token, multi-tab/separate-session, key rollover and restart behavior.
- The existing mock’s password-reset race and raw local development outbox remain isolated prototype concerns. Transactional reset/revocation, account timing assessment and delivery privacy are target acceptance work.
- Phase 5 owns upload atomicity, rollback, file playback portability, exact limit under proxy hosting and actual private media bytes. Phase 4/7 own the reviewed stale avalanche display and presentation accessibility.
- The Inspector’s event validator, redaction, instrumentation, storage, trace access and player are designed. Their behavior remains unverified until implemented and tested in Phases 4–7.
