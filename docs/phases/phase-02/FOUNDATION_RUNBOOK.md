# AFTER/FORM foundation runbook

Run commands from the repository root. Use the Linux Docker engine. Compose 5.5.1 and the digest-pinned Linux SDK provide the tested environment without replacing the host SDK.

## Start a dedicated project

```powershell
$project = 'afterform-p2-' + [guid]::NewGuid().ToString('N').Substring(0, 8)
$env:AFTERFORM_SECRET_DIR = Join-Path ([IO.Path]::GetTempPath()) "$project-secrets"
$env:AFTERFORM_PORT = '5080'
docker compose version --short
docker info --format '{{.OSType}} {{.Architecture}}'
if (Get-NetTCPConnection -LocalPort ([int]$env:AFTERFORM_PORT) -State Listen -ErrorAction SilentlyContinue) {
    throw 'Choose an unused loopback port.'
}
./infra/New-FoundationSecrets.ps1 -Directory $env:AFTERFORM_SECRET_DIR
docker compose -p $project config --quiet
docker compose -p $project up -d --build --wait app
docker compose -p $project ps -a
```

Keep the same project name and private secret directory to restart an existing project. The generator creates three distinct files, restricts host permissions and refuses to overwrite an existing directory. The MySQL image bootstraps localhost-only root, the schema migration principal and the DML application principal during the first start of an empty volume. Editing secret files after initialization does not rotate existing MySQL accounts. Keep them outside source control and do not put secret contents in logs, image arguments or command-line options.

The app is available at the selected loopback URL, such as `http://127.0.0.1:5080/`. The database has no published port. The migration waits for authenticated DB health and must complete successfully before the app starts. Liveness measures the HTTP process. Readiness requires a database connection and the exact migration history. A DB outage can return readiness 503 while liveness remains 200.

## Verify, repeat and stop safely

```powershell
docker compose -p $project logs --tail 30 migrate app
Invoke-WebRequest "http://127.0.0.1:$($env:AFTERFORM_PORT)/health/live"
Invoke-WebRequest "http://127.0.0.1:$($env:AFTERFORM_PORT)/health/ready"
docker compose -p $project --profile verification build verify
docker compose -p $project --profile verification run --rm --no-deps verify
docker compose -p $project run --rm --no-deps migrate
```

The verification service inserts synthetic rows. Use it only with an explicitly disposable project. Normal verification writes a known persistence marker. After restarting its app or database, poll readiness and assert that the marker still exists without recreating it.

```powershell
docker compose -p $project restart app
docker compose -p $project restart db
docker compose -p $project --profile verification run --rm --no-deps -e AFTERFORM_PERSISTENCE_STAGE=verify verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter FullyQualifiedName~PersistenceMarker
docker compose -p $project ps -a
```

Use `docker compose -p $project stop app db` to stop the named project's running services and preserve its data and credentials. The DB, media and key volumes are separate and remain available. This runbook does not remove volumes, prune images or reset any existing project.

## Boundaries and diagnostics

Use the Express `npm run mock` entry point for sign-in, recovery, submissions and admin workflows in Phase 2. The .NET app serves the existing frontend and Lab. Unknown and unimplemented API paths return JSON 404, unknown page paths return the existing HTML 404, and there is no `/dev` reset or outbox handler.

The app mounts only its DML secret. Private media staging and committed files are on the same private volume outside `wwwroot`. Data Protection uses a separate writable key volume. Keys have filesystem protection in Local mode. Confirm key encryption at rest and HTTPS setup before external deployment. Local app-to-MySQL uses required TLS on a private network. Outside Local the application requires HTTPS for ordinary HTTP requests and defaults to MySQL `VerifyFull`. Supply the appropriate trusted CA and explicit Kestrel certificate configuration for such a deployment. Forwarded headers are not trusted. A separate future `Security__CsrfKeyFile` mount can be wired during Phase 3.

Startup errors identify the failing configuration category; never print the connection string or configuration dump. If the migration service fails, inspect its sanitized log and confirm DB health and mounted file accessibility. Use `dotnet restore Afterform.slnx --locked-mode`, `dotnet build Afterform.slnx -c Release --no-restore` and `dotnet tool restore` with the exact pinned SDK. EF scaffolding is offline via the design-time factory. Apply migrations with the one-shot `migrate` mode. [Migration evidence](MIGRATION_VERIFICATION.md) · [Dependency evidence](DEPENDENCY_VERIFICATION.md)
