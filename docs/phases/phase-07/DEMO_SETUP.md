# Local demonstration setup

Use Windows PowerShell 7, Docker Desktop with its Linux engine and Compose v2, Chrome, and Node.js 22 or later for the sample audio. The tested versions were Node 24.21.0, Docker Engine 29.8.0 and Compose 5.5.1. A host MySQL server or .NET SDK is unnecessary. Build in advance while network access to the image registries and NuGet is available.

## Start a fresh classroom stack

Run from the repository root in a dedicated PowerShell window. Keep that window for stop/resume operations and private Local recovery. Check `docker compose ls -a` and `docker ps` to understand the existing projects. The base Compose file defaults to 5080. This procedure explicitly sets 5081 and binds the app only to IPv4 loopback. If 5081 is occupied, choose another free port in the block and update the browser URL accordingly.

~~~powershell
docker version --format '{{.Server.Version}}'
docker compose version
$project = 'afterform-p3-remp4' + [guid]::NewGuid().ToString('N').Substring(0, 8)
$homeDir = Join-Path $env:LOCALAPPDATA "AFTERFORM-Classroom/$project"
$env:AFTERFORM_PORT = '5081'
$origin = "http://127.0.0.1:$env:AFTERFORM_PORT"
$label = "label=com.docker.compose.project=$project"
if (Get-NetTCPConnection -State Listen -LocalPort ([int]$env:AFTERFORM_PORT) -ErrorAction SilentlyContinue) {
    throw 'Choose a free loopback port.'
}
if ((docker ps -aq --filter $label) -or (docker volume ls -q --filter $label) -or (docker network ls -q --filter $label)) {
    throw 'Choose a new classroom project name.'
}
New-Item -ItemType Directory -Path $homeDir -Force | Out-Null
$env:AFTERFORM_SECRET_DIR = Join-Path $homeDir 'secrets'
./infra/New-FoundationSecrets.ps1 -Directory $env:AFTERFORM_SECRET_DIR
$c = @('-p', $project, '-f', 'compose.yaml')
docker compose @c config --quiet
if ($LASTEXITCODE) { throw 'Compose configuration failed.' }
docker compose @c up -d --build --wait --wait-timeout 150 app
if ($LASTEXITCODE) { throw 'Classroom stack did not become healthy.' }
docker compose @c ps -a
(Invoke-WebRequest "$origin/health/live").StatusCode
(Invoke-WebRequest "$origin/health/ready").StatusCode
$project
$origin
~~~

Expect both HTTP requests to return 200, `db` and `app` to be healthy, and `migrate` to have exited 0. MySQL readiness runs a TLS-required test query as the restricted app database user. The secrets helper creates four fresh protected files and refuses to overwrite an existing directory. These files must stay with the same project on resume because MySQL and the signing key outlive a container restart. Avoid printing full configuration, credentials or recovery artifacts on a shared screen.

If Docker reports an exhausted default address pool, inspect the engine's existing subnets and add an override for two unused, non-overlapping private subnets. Keep the override in the same private classroom directory and append it to `$c` for every command. The validation used this shape with independently inspected free subnets:

~~~json
{"networks":{"database":{"ipam":{"config":[{"subnet":"10.228.248.0/28"}]}},"frontend":{"ipam":{"config":[{"subnet":"10.228.248.16/28"}]}}}}
~~~

## Prepare the classroom data

1. Register a rehearsal artist with a fresh `example.invalid` address and a disposable password of at least 12 characters. Keep another fresh address for the live registration and a separate recovery account if the live reset would interrupt the artist flow. Use isolated Chrome profiles for the artist and administrator.
2. Prepare the fixture administrator with the existing Phase 5 integration test. Run it only on the fresh classroom project. It creates the fixed test-only administrator and a synthetic media record. The public registration form always creates an artist. The administrator's address and fixture passphrase are the constants `ChromeAdmin` and `Password` in [MediaHttpTests.cs](../../../tests/Afterform.IntegrationTests/MediaHttpTests.cs). Retrieve them off the projector. This well-known fixture credential is suitable solely for disposable loopback data.

   ~~~powershell
   docker compose @c --profile verification build verify
   if ($LASTEXITCODE) { throw 'Verification image build failed.' }
   docker compose @c --profile verification run --rm --no-deps verify test tests/Afterform.IntegrationTests -c Release --no-build --no-restore --filter 'FullyQualifiedName~ResourceIdsPreserveAuthorizedMissingAndErrorPrecedence'
   if ($LASTEXITCODE) { throw 'Administrator fixture preparation failed.' }
   ~~~

3. Generate two reproducible files with the repository's sample MP3 encoder. Use the following from the same repository root. The altered file is used only in the local integrity picker.

   ~~~powershell
   $env:AFTERFORM_CLASSROOM_MEDIA = Join-Path $homeDir 'audio'
   @'
   import { mkdirSync, writeFileSync } from 'node:fs';
   import { join } from 'node:path';
   import { toneMp3 } from './dev-mock/make-fixtures.mjs';
   const folder = process.env.AFTERFORM_CLASSROOM_MEDIA;
   mkdirSync(folder, { recursive: true });
   const original = toneMp3({ frequency: 440, seconds: 3 });
   const changed = Buffer.from(original);
   changed[500] ^= 1;
   writeFileSync(join(folder, 'af-tone.mp3'), original, { flag: 'wx' });
   writeFileSync(join(folder, 'af-tone-changed.mp3'), changed, { flag: 'wx' });
   '@ | node --input-type=module
   Get-FileHash -Algorithm SHA256 (Join-Path $env:AFTERFORM_CLASSROOM_MEDIA 'af-tone.mp3'), (Join-Path $env:AFTERFORM_CLASSROOM_MEDIA 'af-tone-changed.mp3')
   ~~~

4. Upload `af-tone.mp3` as the rehearsal artist with the title **Classroom Tone – Rehearsal** and genre Rock. In the administrator profile, mark that demo Accepted and add the note **Classroom review complete.** Keep this prepared record for fallback. Use a different title for the live upload.

## Recovery and shutdown

- If startup fails, inspect `docker compose @c ps -a`. For a failed service, inspect only its recent logs privately with `docker compose @c logs --tail 40 app db migrate`. A failed port bind calls for a new free port, the same demo project and secrets, and a repeat of the startup command. A reset link issued for an old port should be replaced by requesting a new one at the new URL.
- To stop the demo and retain all four classroom volumes, run `docker compose @c stop app db`. Use the recorded project name, original secret directory, port and any override to resume with `docker compose @c up -d --no-build --wait --wait-timeout 150 app`. Confirm readiness again.
- To repeat from an empty database, generate a fresh project and a fresh secret directory. Retire an old classroom stack only after checking the exact recorded project label on its containers, networks and volumes. The explicit destructive command for a confirmed disposable project is `docker compose @c --profile verification down --volumes --remove-orphans`. Do this only after you have finished with its data. Retain the demo fixture files and use a fresh output directory if regenerating them.

[Six scenarios](DEMO_SCENARIOS.md) · [Presentation runbook](PRESENTATION_RUNBOOK.md)
