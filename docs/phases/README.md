# AFTER/FORM — Phase Artifacts

Each phase has its own folder: `phase-00/`, `phase-01/`, `phase-02/`, etc.

Use these canonical artifact names:
- `DEVELOPER_REPORT.md` — main development agent's verified output.
- `REVIEWER_REPORT.md` — independent review agent's report.
- `PHASE_DECISION.md` — consolidated approval status, remaining risks and dependencies.

At the start of each new phase, read the immediately preceding phase's three files, the current project's requirements and the relevant canonical `docs/` contracts. Read earlier phases only as needed. Do not mistake a report for current implementation truth: verify against the checkout.

Developer may modify project code within the requested phase. Reviewer must not change application code, tests or configuration; **writing only its designated `REVIEWER_REPORT.md` is permitted**. Both must preserve user data and must not commit/push unless explicitly authorized.

Phase advancement requires a Developer report, an independent Reviewer report, and an approved `PHASE_DECISION.md`. If review fails, the Developer remediates and the Reviewer rechecks before approval.

Reference PDF: `docs/reference/PROJECT_INTERIM_REPORT.pdf`. Review personal details before publishing the file or reports to a public repository.
