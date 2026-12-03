# Authentication implementation and local runbook

Phase 3 adds the seven approved authentication operations to the existing same-origin ASP.NET Core host. Registration creates an Identity user and an artist membership in a single MySQL transaction. The database enforces the existing normalized email and username uniqueness constraints. The API converts Identity duplicate results and MySQL duplicate-key errors to the approved 409. Registration neither accepts a role assignment nor issues a session. Existing administrators are represented through Identity's role store and an explicit Administrator policy. Phase 3 exposes no public procedure for provisioning an administrator.

The root ASP.NET Core pipeline registers authentication explicitly after the application error boundary, static files and routing. The session cookie reader is scoped to API requests other than OPTIONS. General pages, static assets and liveness stay independent of session SQL. Readiness checks the database separately. An API request that cannot evaluate its session because of a database failure returns the existing JSON 500 `server.error` envelope with security and cache headers. A guest can still receive the normal 401 on `/api/me`.

Login checks the current artist or administrator membership under the user row lock before it writes a new session or revokes the caller's previous one. The same rule constructs both the issued and refreshed principal. The selected application role comes from Identity membership, and reserved role and locator claims in the ticket reflect that decision. A missing or conflicting application role yields the generic invalid-credentials response and preserves the caller's current session. Future role-writing workflows should coordinate on the same user row.

The Identity V3 wrapper uses PBKDF2-HMAC-SHA512 at 220,000 iterations, with the framework's 16-byte random salt and 32-byte subkey. It validates record length, format, PRF, and the allowed iteration values before delegating verification to Identity. The initial deployment accepts 220,000 only and warms its process-local dummy record at startup. An unknown account or unusable record pays a bounded dummy verification. A future approved higher work factor can admit the previous factor within the runtime budget and upgrade under the same user version check. The HTTP login contract accepts a nonempty password and returns generic invalid credentials for oversized input. Registration and reset count 12–128 UTF-16 units without altering password contents. Identity lookup uses the pinned ICU root lowercase and the existing ECMAScript trim set. [Pinned Identity source](https://raw.githubusercontent.com/dotnet/aspnetcore/v10.0.15/src/Identity/Extensions.Core/src/PasswordHasher.cs) · [Approved authentication decisions](../phase-01/AUTH_SECURITY_DECISIONS.md)

Login allows 10 requests per socket IP per minute. Five bad credential attempts on a normalized account fingerprint lock that key for 15 minutes, including the fifth response. Successful login clears that key after credential-version validation. Recovery allows five requests per socket IP per 15 minutes, including validation failures after JSON parsing. The arrays of observations in the verification report sample local failure latency. They do not establish whole-request timing equivalence. Fixed-window state is bounded and process-local as approved. It expires absent activity and begins afresh on restart. Configure an explicitly trusted proxy policy before placing a reverse proxy in front of the application. The shipped profile uses the socket peer and ignores forwarded address headers.

## Local demonstration

Use a new Compose project and a new private directory. The generator writes the three database credentials and a distinct 32-byte CSRF key. Keep the directory outside the checkout. Existing Phase 2 credentials and database volumes can remain with their own projects.

~~~powershell
$project = 'afterform-p3-' + [guid]::NewGuid().ToString('N').Substring(0, 8)
$env:AFTERFORM_SECRET_DIR = Join-Path ([IO.Path]::GetTempPath()) "$project-private"
$env:AFTERFORM_PORT = '5213'
if (Get-NetTCPConnection -LocalPort ([int]$env:AFTERFORM_PORT) -State Listen -ErrorAction SilentlyContinue) {
    throw 'Choose an unused loopback port.'
}
./infra/New-FoundationSecrets.ps1 -Directory $env:AFTERFORM_SECRET_DIR
docker compose -p $project config --quiet
docker compose -p $project up -d --build --wait app
~~~

Open the server on its configured loopback port. Register a disposable artist using an address at example.invalid and a fresh synthetic password. The registration page directs the user to sign in. The existing navigation and role shells use the real session. Forgot-password queues a one-hour link for valid local test accounts. An authorized local operator can inspect the private recovery volume through the app container, select the matching synthetic message and open its link in a guest browser. Treat the output as a credential and keep it off shared screens, logs and chat.

~~~powershell
docker compose -p $project exec -T app ls -t /var/afterform/recovery
~~~

The filenames are opaque. Read only the intended message using the container shell. The reset page immediately removes the sensitive query from the address bar and history. After replacing the password, sign in again and confirm any earlier session is unauthorized. Resetting or stopping the mock server is unrelated to the ASP.NET Core stack. Existing demo or upload screens can open, and their API operations remain scheduled for Phase 5.

Use `docker compose -p $project stop app db` to stop the dedicated project and retain its data. Rerun the same project with the same secret files to retain access. [Recovery and concurrency](RECOVERY_AND_CONCURRENCY.md) · [Session and CSRF security](SESSION_AND_CSRF_SECURITY.md)
