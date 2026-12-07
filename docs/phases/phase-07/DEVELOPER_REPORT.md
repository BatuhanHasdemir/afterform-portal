# AFTER/FORM Phase 7 Developer Report

## A. Executive summary

The independently approved Phase 5 portal supports the university demonstration with its existing Inspector, Instructor view, real ASP.NET Core/MySQL backend and private media workflow. Phase 7 adds a repeatable rehearsal, a targeted Instructor browser regression and bilingual corrections to the CSRF and integrity explanations.

## B. Verified Phase 5 baseline

The repository started clean on `dev-alper` at `81c29975cad0e4b4b1d2a8b2e2388505ca9d2b51`. The staged diff and untracked inventory were empty. `git diff --name-status 9e36e56 HEAD` returned an empty diff against the approved Phase 5 tree. No Phase 6 files or working-tree changes were present. The Phase 5 original review found a malformed demo ID contract defect. Its independent recheck verified the correction and the coordinator approved the single-writer Local scope. [Decision](../phase-05/PHASE_5_DECISION.md) · [Recheck](../phase-05/REMEDIATION_01_REVIEWER_RECHECK.md)

## C. Phase 7 scope

This phase covers the university presentation and Local deployment. The delivery centers on the existing Security Inspector and classroom-ready scenarios. The backend, authorization, storage, migrations and Compose definitions retain their approved Phase 5 implementations.

## D. Existing presentation features

| Feature | Already available? | Working correctly? | Action needed? |
|---|---|---|---|
| Open, close and clear the Inspector | Yes | Chrome verified disclosure and capture cleanup | Explain that live capture is opt-in and temporary |
| Timeline and replay | Yes | Rows rendered by source, live replay remained local | Include the receipt workflow and replay boundaries in the runbook |
| Play, pause, resume, previous, next and restart | Yes | Instructor dialog verified | Add a regression for the complete classroom path |
| Keyboard and dialog focus | Yes | Keyboard launch, timeline navigation and focus return passed | Include shortcuts in the runbook |
| Instructor mode and deterministic educational vectors | Yes | All seven selectable lessons cover six scenarios. Synthetic rows remained separate | Reuse the existing examples |
| Educational formulas and source labels | Yes | Configured and example PBKDF2, HMAC output and redacted upload stages were distinguishable | Clarify nearby CSRF and file integrity copy |
| TR/EN localization | Yes | Actual language controls and browser assertions passed | Apply matching copy corrections in both languages |
| Responsive layout, animation and reduced motion | Yes | Desktop and narrow layouts, focus and manual stepping verified | Document manual stepping with reduced motion |

## E. Improvements actually implemented

The Turkish and English Security summaries now explain that SameSite limits cross-site cookie use and that the app rejects protected requests whose CSRF checks fail. The MP3 integrity messages state what the digest comparison establishes and describe the avalanche effect without promising exactly how many digest bits will change. The presentation spec exercises the standalone Instructor across all lessons. README leads with the genuine Local stack and points to the classroom instructions.

## F. Six Inspector scenarios

Registration and sign-in showed real browser outcomes next to educational derivations. Local recovery showed acknowledgement, reset and prior-session invalidation. CSRF combined an existing real stale-pair outcome regression and the independent synthetic HMAC example. Real MP3 upload showed browser and redacted server sources. File selection showed MATCH and MISMATCH with zero new API requests. [Exact interactions and repetition](DEMO_SCENARIOS.md)

## G. Instructor mode verification

The existing modal covered registration, sign-in, both recovery entries, CSRF, upload and local integrity. Chrome verified each step range, keyboard entry and exit, source restrictions, Play/Pause/Play, Previous/Next, Restart and manual stepping under reduced motion. Synthetic playback made zero API requests.

## H. Demo environment preparation

The app and MySQL reached healthy status on `http://127.0.0.1:5081`. Migration exited 0 and both health endpoints returned 200 before and after the final app build. Port 5080 was occupied by an unrelated project and 5081 was available before setup. The verification resources used a fresh Compose project and non-overlapping Docker subnets. After the run, the verification project was removed. The classroom setup uses the same approved Compose configuration and an explicit unique project name. [Setup](DEMO_SETUP.md)

## I. Demonstration data

The rehearsal used disposable artist identities, the approved verification administrator fixture, generated MP3 tones and a saved example review decision. The setup generates a deterministic original and a one-bit-altered local comparison file. A new classroom stack can reproduce the data from scratch. The live rehearsal confirmed audio playback and the artist's view of the persisted decision.

## J. Educational accuracy

The walkthrough distinguishes authentication from authorization, salting from hashing, PBKDF2 from encryption, and a keyed HMAC from the file's unkeyed SHA-256. The live Identity V3 configuration uses 220,000 iterations and the fictional example uses two. The Inspector exposes browser outcomes and a permitted redacted upload projection. The demonstrator explains the vector math as synthetic. No user-associated secret record, key, reset proof or active token belongs in projected material.

## K. Presentation runbook

The ten-minute sequence combines keyboard-driven examples with the live artist and administrator workflow. It includes instructor questions, a private Local recovery handoff and fallback paths for unavailable live operations. [Presentation runbook](PRESENTATION_RUNBOOK.md)

## L. Final browser verification

The selected installed Chrome was checked at 1280×800, with existing narrow-width placements and focus coverage. The final rebuilt app passed the two media specs and the new standalone Instructor test. The supplemental rehearsal confirmed the TR/EN controls, media playback time advancement, local-only integrity, and that the artist sees the saved status and note after reload.

## M. Regression test results

231 Node, 40 .NET unit, 47 real MySQL integration and 45 distinct ASP.NET Core Chrome cases passed. TypeScript, OpenAPI byte comparison, Compose configuration, migrations and build checks also passed. The approved regression cohorts were run before the final localized copy changes, then the relevant media and all-lesson Instructor tests were repeated on the rebuilt app. Exact commands, exit codes, draft-test corrections, logs and environment boundaries appear in the validation record. [Final validation](FINAL_VALIDATION.md)

## N. Screenshots and evidence

Five cropped views come from real Chrome against the isolated app. They show Instructor PBKDF2, synthetic HMAC, redacted upload data and two local file results. The published digest values are for generated classroom tones or public synthetic examples. [Evidence index](FINAL_VALIDATION.md#screenshots-and-limits)

## O. Documentation and delivery package

The package contains setup, scenario steps, the classroom runbook, validation, a delivery checklist, this report and the independent Reviewer handoff. All setup commands start from the approved Phase 5 infrastructure. [Checklist](DELIVERY_CHECKLIST.md) · [Handoff](REVIEWER_HANDOFF.md)

## P. Files changed

- `README.md` describes the current ASP.NET Core application and points to classroom setup.
- `web/js/i18n/en.js` and `web/js/i18n/tr.js` contain four text corrections each.
- `tests/e2e-dotnet/presentation.spec.js` adds the standalone Instructor regression.
- `docs/phases/phase-07/` contains seven requested Markdown documents and five screenshots.

The index and HEAD remained untouched. The Docker comparison matched the starting 24 containers, 139 volumes and 11 networks, including existing projects. Only the fresh verification project's database, accounts, files and keys were used by the tests.

## Q. Deferred Phase 6 limitations

Phase 6 remains deferred. This demonstration uses the approved Local loopback HTTP and Local recovery sink with exactly one active application writer per private media volume. Production TLS and proxies, external email, shared rate limiting, multi-instance media coordination, monitoring and physical disaster recovery remain outside the verified deployment scope.

## R. Remaining issues

This session exercised installed Chrome, including reduced-motion behavior. Physical projection hardware, screen readers, other browser engines and hosted CI are unverified. The accepted Phase 5 C1 display-name parity limitation between the two implementations remains outside this presentation. There is no unresolved demonstration blocker in the exercised workflow.

## S. Independent Reviewer instructions

Start with a fresh project and repeat the commands and classroom steps with new accounts and regenerated audio. Compare resource inventories before and after. Review the Phase 5 decision and inspect both the live timeline and synthetic Inspector. [Reviewer handoff](REVIEWER_HANDOFF.md)

## T. Final Developer verdict

**PHASE 7 IMPLEMENTED AND DEVELOPER-VERIFIED — READY FOR INDEPENDENT REVIEW**
