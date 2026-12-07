# Six Security Inspector scenarios

Start on the actual loopback ASP.NET Core URL from [Demo setup](DEMO_SETUP.md). In Chrome, open the Inspector before triggering a live action and give it time to render. Use the **Continue** link after inspecting a successful result. Closing or clearing the Inspector drops the browser capture. For a repeat independent of the network, open **Security → Security Inspector → Instructor view**. The standalone selector has seven entries because recovery request and reset are separate lessons within scenario 3.

## 1. Registration

- **Initial state** Use a guest Chrome profile and an unused synthetic `example.invalid` address. Open `/register.html` and expand **Security Inspector**.
- **Action and result** Fill in the display name, email and disposable password and submit. Show the browser's **HTTP 201** and open **Salt and password bytes**, **First PRF call**, and **Fictional Identity V3 record**. Select **Detailed view** to compare the live configuration with the synthetic example.
- **Explain** The app stores an Identity V3 verifier with a fresh 16-byte salt, PBKDF2-HMAC-SHA512, 220,000 iterations and a 32-byte subkey. The fixed classroom calculation uses two iterations and fictional inputs. The browser observes the request outcome. The app never discloses the real account record through the Inspector.
- **Repeat** Select **Restart** to replay the timeline, or use a different fresh address for another live registration. A duplicate address can yield HTTP 409. Finish with **Continue** to sign in.

## 2. Sign-in and sessions

- **Initial state** Stay in the guest profile and use the disposable artist you just registered. Expand the Inspector on `/login.html`.
- **Action and result** Submit one incorrect password and show the generic failure and **HTTP 401**. Submit the correct password and show **HTTP 200** and the application accepting the session. Select **Continue** to see the signed-in navigation. At the end use **Sign out**.
- **Explain** Identity derives again with the stored salt/settings and compares derived bytes. The server issues a protected locator cookie and checks live session state. Authentication verifies the account. Authorization decides which resources that account may access. The response does not reveal whether a rejected address exists.
- **Repeat** Sign out before repeating, or use a fresh guest profile. Avoid repeated incorrect attempts, which consume the account and IP rate limits. Observations do not contain credentials, cookie values or server comparison timing.

## 3. Recovery request and password reset

- **Initial state** Use a known, disposable artist and a second authenticated profile if you will demonstrate session invalidation. Only the Local Compose recovery sink is needed. Pause screen sharing before reading its private message.
- **Action and result** Open `/forgot-password.html`, expand its Inspector, submit the synthetic address and show **HTTP 202**. In the private PowerShell window, find only the message for that account. In the example below, `$c` is the dedicated Compose argument array from setup. Retrieve the link privately and open it in a guest Chrome window while the projector is blank.

   ~~~powershell
   $address = Read-Host 'Disposable recovery address'
   $records = docker compose @c exec -T app sh -c 'for f in /var/afterform/recovery/*.mail.json; do if [ -f "$f" ]; then cat "$f"; printf "\n"; fi; done'
   $message = $records | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json } |
       Where-Object to -eq $address | Select-Object -Last 1
   if (!$message) { throw 'No matching Local message yet. Wait briefly and retry this read.' }
   if (([uri]$message.link).GetLeftPart([UriPartial]::Authority) -ne $origin -or ([uri]$message.link).AbsolutePath -ne '/reset-password.html') {
       throw 'Unexpected Local recovery destination.'
   }
   $message.link | Set-Clipboard
   ~~~

   Paste the link privately. Wait for the reset page to remove its query, then clear the clipboard and variables (`Set-Clipboard -Value ''` and `Remove-Variable records,message`). If clipboard history or screen recording is enabled, keep the whole handoff offscreen and disable that capture before the rehearsal. Expand the reset Inspector, submit a new disposable password and show **HTTP 204**. Refresh the earlier authenticated profile to demonstrate session revocation, then sign in using the replacement. The synthetic **Example clock** shows eligibility at 3599 seconds and expiry at 3600.
- **Explain** A generic 202 is acknowledgement, with neither existence nor delivery confirmed. Delivery is asynchronous. The database stores a digest of the random proof, and a successful reset consumes it and revokes old sessions atomically. The printed math is a fixed example.
- **Repeat** Request a fresh link when needed. An existing used link is rejected. Use the example clock to cover expiry without waiting an hour. Never project the mailbox, clipboard, token or password fields.

## 4. CSRF protection

- **Initial state** Open standalone **Instructor view** and select **CSRF protection**. Optionally also use the CSRF tab in the signed-in artist upload Inspector on an ordinary submission.
- **Action and result** Step through **Cookie, header and request context**, **Inner SHA-256** and **Outer SHA-256 and MAC**. Use **Detailed view** to show the fixed sample MAC. A valid artist upload supplies the ordinary authorized path. Explain the invalid-pair case using the synthetic lesson. For independent live evidence, the inherited browser test exercises the app's existing stale-pair rejection and single refresh, recording 400 without token values.
- **Explain** A signed double-submit pair uses a cookie and the separate `X-CSRF-TOKEN` header. The server checks the request context, scope, lifetime and current session binding. HMAC authenticates the message using a secret signing key. SHA-256 alone has no key. A valid pair still leaves the normal role/ownership checks in effect.
- **Repeat** Select **Restart**, or return to Instructor mode after an ordinary authenticated request. The classroom example carries no active token, produces no synthetic API success and requires no manual editing of request headers.

## 5. MP3 upload

- **Initial state** Sign in as the artist. In **Upload a demo** expand the Inspector. Use the generated `af-tone.mp3`, a new title and genre Rock.
- **Action and result** Select the MP3 and submit. Stay on the receipt and show **HTTP 201**, browser multipart progress when observable, and the redacted server stages through **SHA-256 finalized** and **Metadata committed**. Use **Continue** to open the detail, then press play and confirm the time advances.
- **Explain** The browser may measure the multipart transfer including boundaries. The server validates the MP3 signature and streams the file bytes through SHA-256 before private storage and MySQL metadata persistence. The configured size limit is 100,000,000 bytes. Network chunks and 512-bit SHA-256 blocks are different units. Redacted server events describe upload stages. The compression lesson uses fixed `abc` bytes. Audio access requires ownership or the administrator role.
- **Repeat** Replay in place before leaving the receipt. Replay does not upload again or re-fetch the server projection. A fast loopback upload may show few progress steps. If the live trace is gone, use Instructor view and the rehearsal record.

## 6. Local file integrity

- **Initial state** Open the authorized demo detail for the exact upload of `af-tone.mp3`. Keep both fixture files handy. Expand the Inspector beneath **Verify a file**.
- **Action and result** Select the original to show **Match** (`Eşleşiyor`). Select `af-tone-changed.mp3` to show **No match** (`Eşleşmiyor`). Open **One changed input bit** → **Detailed view** to show the synthetic `abc`/ `abb` example and its 124 of 256 differing digest bits.
- **Explain** Web Crypto hashes the local bytes and compares against the authorized stored digest. No file or digest is sent by the picker. Unequal digests establish different bytes. Matching SHA-256 digests give strong practical evidence of integrity against the reference. They do not establish authorship, safety, or a measured probability for this file. The 124-bit result belongs to the fixed three-byte example, distinct from the two MP3 digests.
- **Repeat** Select the two files in either order. Select the original from the same fixture folder if the expected first result is missing. Closing the Inspector clears its capture while leaving the underlying verification control available.
