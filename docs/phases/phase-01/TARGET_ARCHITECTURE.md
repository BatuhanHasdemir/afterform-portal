# ASP.NET Core target architecture

## Boundary and layout

Use one deployable ASP.NET Core 10 web project and two test projects. Keep feature code and its DTOs together. A separate web host, domain framework, message broker, reverse proxy or service mesh adds little value to the classroom baseline.

```text
src/Afterform.Web/
  Program.cs                   configuration, pipeline and endpoint groups
  Auth/                        account, session, reset, CSRF, role policy
  Demos/                       upload, query, single demo and audio
  Admin/                       search, decision and review DTOs
  Data/                        AppDbContext, mappings, migrations and seeding
  Storage/                     staging, digest stream, private local file adapter
  Http/                        error envelope, limits and headers
  Inspector/                   bounded projection and trace service from phase 4
tests/Afterform.UnitTests/     pure policy and crypto reference tests
tests/Afterform.IntegrationTests/
                               real MySQL and shared wire fixtures
web/                           existing browser pages, design and Hash Lab
```

Use route groups and thin handlers for `/api/auth`, `/api/demos`, `/api/admin`, and top-level `/api/csrf` and `/api/me`. Endpoint metadata shows the role or optional session and applies the common error envelope. Services own registration, credentials, sessions, reset and authorization decisions. Demo services own ownership-scoped queries and the upload/metadata transaction. Use EF Core directly for simple feature queries and transactions. A storage interface is useful for file failure tests and staging/reconciliation. Resolve auth roles and resource permissions on the server. [API operations](API_CONTRACT_DECISIONS.md) · [Relational model](DATA_MODEL.md)

Copy the existing `web/` assets into the build image’s static root without front-end bundling changes. Keep all current page URLs, including directory index resolution for `/admin/` and `/lab/`. Route unknown page URLs to 404 HTML and unknown API URLs to JSON 404. Kestrel serves both on one HTTPS origin outside a local development profile. Loopback HTTP may be used for test fixtures. Use restrictive CSP, no-store API responses, nosniff and Referrer-Policy. For external HTTPS set HSTS after TLS configuration is proven. Stay same-origin and preserve the canonical route spelling and case-sensitive query/property conventions. Verify asset URLs on Linux, where the filesystem is case-sensitive.

### Pipeline and boundaries

Apply exception mapping and security headers, then supported transport and request policies. Bind session and role information. Validate CSRF before reading unsafe request bodies. Match the parser ordering and role policies in the API decision. Use appropriate authentication policies for each route and produce the stable coded response with JSON casing, nullability and no-content semantics. Add instrumented boundaries around real services only in the assigned phases. Request logs record route template, coarse status, opaque diagnostics ID and aggregate timing only. Exclude identifiers at the trace boundary and raw bodies, URLs with query tokens, headers, credentials, file names and private IDs from default sinks.

Do not run insecure automatic redirections inside JSON handlers. Handle invalid JSON, application validation, rate limits and domain errors explicitly. On failures after media streaming has begun, terminate the stream and record a redacted fault. Maintain streaming backpressure and cancellation, cap connection and upload workload, and give Kestrel request-body size headroom for the approved multipart format above the inclusive file limit. See [ASP.NET Core streaming uploads](https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads?view=aspnetcore-10.0).

## Dependency pins and verification stage

| Component | Phase 2 baseline | Evidence and outstanding check |
|---|---|---|
| SDK and runtime | `net10.0`, SDK **10.0.404** in `global.json`, ASP.NET Core runtime **10.0.15**. Build/run images from Microsoft’s SDK and ASP.NET line with these patch versions. | Release metadata publishes this pairing. Installed local SDK 10.0.401 is different. Check the selected Linux image digests and run restore inside the pinned image in Phase 2. [Microsoft release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json) |
| Identity and EF Core | `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, all EF Core packages including Design/Relational, and `dotnet-ef` at **10.0.15**. Lock direct and resolved transitive packages. | Publication and minimum dependency compatibility confirmed. [Identity package](https://www.nuget.org/packages/Microsoft.AspNetCore.Identity.EntityFrameworkCore/10.0.15) · [EF Core package](https://www.nuget.org/packages/microsoft.entityframeworkcore/10.0.15) |
| MySQL EF Core provider | Oracle `MySql.EntityFrameworkCore` **10.0.12** (SemVer metadata MySQL26.10.0) and `MySql.Data` **26.10.0**. | Provider publishes a `net10.0` package group requiring EF Core/Relational ≥10.0.12 and MySql.Data ≥26.10.0. Oracle documents MySQL 8.0 or later. Pomelo may be reconsidered if a stable, verified EF Core 10 release and migration evidence justify change. [Provider metadata](https://www.nuget.org/packages/MySql.EntityFrameworkCore/10.0.12) · [Oracle support matrix](https://dev.mysql.com/doc/connector-net/en/connector-net-entityframework-core.html) |
| Database | MySQL 8.4 LTS, Official Image **`mysql:8.4.13.1`**. | Official image documents the tag. Resolve the Linux manifest to a digest before Phase 2 commits configuration and prove restart, migrations, locking and collation. [Official MySQL image tags](https://github.com/docker-library/docs/blob/master/mysql/README.md) · [Server releases](https://dev.mysql.com/doc/relnotes/mysql/8.4/en/) |
| Compose | Docker Compose plugin **5.5.1** as the baseline verified installed on the audit host. Use the Compose Specification without the obsolete top-level `version` key. | Verify configuration and health/completion dependencies against the pinned plugin in Phase 2. [Compose release](https://github.com/docker/compose/releases/tag/v5.5.1) · [Startup ordering](https://docs.docker.com/compose/how-tos/startup-order/) |

The package matrix is documented compatibility. There was no restore, live database query, migration, Linux image boot or application runtime test in Phase 1. Phase 2 must run a clean pinned restore/build, assert the lock graph, start the disposable Compose project, run migrations against the pinned server, prove same-origin static delivery, and test restart and unique/collation semantics. If any pin fails, record the exact mismatch and update the matrix only after verifying the substitute.

## Compose, configuration and database lifecycle

`db` runs on a private network with a persistent MySQL data volume and a readiness check. A one-shot `migrate` service uses the reviewed application build or an EF migration bundle and a scoped DDL credential. It waits for DB health and exits with a clear result. `app` starts only after migration succeeds and uses a separate least-privilege DML principal. Expose only the app at loopback for the classroom local profile by default. Persistent volumes for private media and, if used by Identity cookie protection, the Data Protection key ring are separate from the database volume. Do not include `/dev` tooling, local seed credentials or recovery links in a deployment artifact.

Use `appsettings.json` for nonsensitive defaults and structured option bindings. Inject DB and HMAC credentials and key ring protection through local user-secrets or mounted secret files. Keep certificates and production credentials outside the repository and image. Treat trusted proxy address configuration as explicit and opt-in. Use startup validation for required secret presence, public origin, file paths and role configuration. Never log secret option values. Distinguish liveness from dependency readiness.

Apply reviewed migrations in order from the disposable schema and during upgrades using the one writer. Back up data and media coherently before an upgrade where preservation matters. Use fresh synthetic seeds with distinct owners and states in a development-only profile, with credentials injected into test setup. [Data model and retention](DATA_MODEL.md)

## Verification layers

A pure test project covers validators, algorithms, policy and deterministic timing-independent logic. Real MySQL integration tests exercise uniqueness, transactions and row locks, failure and restart behavior, model constraints, and Turkish collation. Shared wire tests exercise the app from the loopback HTTP boundary using independent inputs. Run the existing Playwright workflows against the actual .NET backend as a Phase 6 acceptance target after portal feature parity. See [test strategy](TEST_STRATEGY.md).
