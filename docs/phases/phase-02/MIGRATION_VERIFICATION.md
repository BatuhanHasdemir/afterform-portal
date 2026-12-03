# MySQL migration verification

Phase 2 used fresh Compose project `afterform-p2-verified-63ac10a7`. The project owned its own private networks and three new volumes. MySQL used the digest-pinned Official Image tag 8.4.13.1. `SELECT VERSION()` reported 8.4.13. Connector/NET 26.10.0 and the Oracle EF provider 10.0.12 executed against this server with EF Core 10.0.15.

## Fresh migration and repeatability

- `docker compose -p <project> up -d --no-build --wait --wait-timeout 100 app` started the fresh DB, waited for authenticated TCP health, ran the one-shot migration, and started the app after migration exited 0. The app reported ready.
- One migration applied: **20261201191241_InitialFoundation**. The schema contained 11 tables including seven Identity tables, `DemoSubmissions`, `ActiveSessions`, `RecoveryTokens` and `__EFMigrationsHistory`. The migration seeds two role definitions. It contains no account credentials or imported mock data.
- `docker compose -p <project> run --rm --no-deps migrate` exited 0, reported the database already up to date, and returned the same sole migration ID. `dotnet ef migrations has-pending-model-changes --project src/Afterform.Web --configuration Release` exited 0 with no model changes.
- The integration suite confirmed one applied migration, no pending migration and MySQL error 1142 when the app identity attempted DDL. In the final Compose project no remote root account was present. DB ports were unpublished.

## Schema and comparison evidence

| Assertion | Real MySQL result |
|---|---|
| Parsed Unicode address and Identity width | A 254 UTF-16 unit input expanded to 500. Identity created the row and found it by normalized email and username. All four columns were `VARCHAR(512) NOT NULL` with `utf8mb4_0900_bin`. Both unique indexes had full-column coverage. |
| Binary no-pad uniqueness | The collation reported NO PAD. A lookup missing the combining dot remained distinct. A duplicate normalized email with a different username failed with 1062. |
| UUID and SHA-256 storage | The demo ID column was `CHAR(36) COLLATE ascii_bin` and the digest was `BINARY(32)`. Inserted digest bytes round-tripped exactly. Connector/NET's Guid converter keeps the application's canonical strings. |
| Ownership, checks and lifecycle | Foreign-owner insert failed, an owner with demos could not be deleted, duplicate storage key failed, and invalid status/oversized metadata were rejected by checks. For a user without demos, roles, recovery and sessions cascaded. Stale review revision produced an EF concurrency error. UTC kind and timestamp round-tripped. |
| Turkish search and title order | Real SQL matched a folded Turkish title with literal underscores and percent signs. It ordered equivalent `Tráck 2` and `Track 2` by UUID before `Track 10`. A 120-unit ligature fixture round-tripped its full 2,882-byte sort key. Metadata showed the index uses a 768-byte title-key prefix and the full UUID. Queries compare the entire stored key. |

The sort key uses ICU 74.2 with Turkish locale, primary-like case/accent equivalence and numeric options. The verified corpus covers the Phase 1 examples and a long expansion. When changing the pinned ICU version, compare existing keys and regenerate through a reviewed migration. [Approved data model](../phase-01/DATA_MODEL.md)

## Restart and failure results

| Sequence | Observation |
|---|---|
| App restart | `docker compose restart app` restarted the application. A filtered test read the previously written DB marker without creating a new row. The protected media marker remained on the named volume. |
| Planned DB outage | Stopped only the disposable DB service. Existing application liveness returned **200** and readiness **503** with a generic Unhealthy status. |
| Same DB container start | Started the same DB container ID. App readiness recovered to **200**. The filtered test again read the original marker and UTC timestamp. The binary media marker remained private and its HTTP path returned 404. |

The current verified test project is retained at loopback for review. The earlier provisional project was stopped, with its named volumes preserved. No unrelated Docker resource was reset or removed. [Runbook](FOUNDATION_RUNBOOK.md)
