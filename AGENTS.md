# Proposed AGENTS.md addition (merge into the root AGENTS.md)

## AFTER/FORM phase workflow

- Work in the **currently opened local repository**; never clone or fetch as a substitute unless explicitly asked.
- The university report is located at `docs/reference/PROJECT_INTERIM_REPORT.pdf`.
- Before starting a phase, read `docs/phases/README.md`, the preceding phase's `DEVELOPER_REPORT.md`, `REVIEWER_REPORT.md`, and `PHASE_DECISION.md`, plus the canonical project requirements and relevant architecture/API docs.
- Each phase writes output to `docs/phases/phase-XX/`. Developer writes `DEVELOPER_REPORT.md`; independent Reviewer writes `REVIEWER_REPORT.md`; the final accepted status is documented in `PHASE_DECISION.md`.
- Use one agent per session, with **no subagents**. Run Developer and Reviewer in separate sessions.
- Reviewer is read-only with respect to application source, tests, configuration and canonical docs; the **single exception** is writing its assigned `REVIEWER_REPORT.md`.
- Never claim a test passed unless actually executed, preserve existing functionality, and report limitations honestly.
- Never commit or push without explicit authorization. Never delete unknown temporary directories or user files.
- Do not advance to the next phase without independent approval. If Reviewer finds problems, issue a Developer remediation, re-review, and only then approve.
- The Security Inspector must distinguish real browser observations, redacted server events and synthetic educational demonstrations, and never leak secrets.

> Note: This is an addition to merge with any existing root AGENTS.md; do not overwrite existing project instructions blindly.
