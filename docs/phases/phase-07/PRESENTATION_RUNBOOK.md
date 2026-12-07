# Classroom presentation runbook

## A. Objectives

Show how the portal protects accounts and private audio. Use three contrasts supported by visible evidence: a password verifier versus an input password, keyed request authentication versus an unkeyed file digest, and a browser or redacted server observation versus a synthetic computation.

## B. Architecture in one minute

Chrome serves the native frontend from the same origin as ASP.NET Core. Identity and EF Core handle users, roles and persisted application data in MySQL. Docker Compose supplies the app, a one-shot schema migrator and MySQL. The private media volume stores MP3 bytes while MySQL keeps metadata and its SHA-256 digest. The browser-hosted Inspector assembles opt-in public browser outcomes, authorized redacted upload projections and local teaching examples. The normal workflow has one app writer for its media volume. [Architecture](../../ARCHITECTURE.md)

## C. Browser sequence

1. Open **Security → Security Inspector → Instructor view**. Show the source label and the **Detailed view** switch. Press **Next step** and **Previous step**. Use **Play**, **Pause**, **Play** to resume, and **Restart**. Focus a timeline row, then press the arrow keys or Home/End. Escape returns focus to the launcher. With reduced motion, step manually.
2. Demonstrate registration and rejected/successful sign-in. Set the Inspector open before each submit. Point to the outcome first, then the fictional math.
3. Show Local recovery acknowledgement and reset. Pause projection for the private handoff, or show the prerecorded-safe synthetic recovery clock and describe the tested live reset.
4. Use the synthetic CSRF card to explain cookie, header and session binding, then show the normal authorized upload.
5. Inspect the upload before navigating. Play the MP3 on the detail screen. Use the original and one-bit-different file to show MATCH and MISMATCH.
6. Switch Chrome profiles, save an administrator decision, and reload the artist's detail. Toggle TR/EN and sign out.

[Exact actions, outcomes and repeat instructions](DEMO_SCENARIOS.md)

## D. Artist and administrator workflow

The artist registers, signs in, uploads an MP3 and finds it under **My submissions**. It is initially pending. The administrator signs in in a separate profile, uses the filter in **Admin**, opens the matching record, selects **Accepted** and saves a short note. The artist reloads the detail and sees the new status and note. Only the owner and administrator can access the private file. Use two profiles so each account keeps its own cookies.

## E. Cryptography speaking notes

- **PBKDF2-HMAC-SHA512** makes each password guess computationally more costly. The 16-byte random salt makes identical passwords yield different verifier records. The salt can be stored with the record. Read 220,000 iterations from the configuration card and distinguish the two-iteration teaching example.
- **HMAC-SHA256** gives a keyed message authentication code. The two hash passes use distinct inner and outer pads. The CSRF server checks a paired cookie/header and protected session context alongside the MAC.
- **SHA-256** maps file bytes to a 256-bit digest. The backend updates a running hash from the file stream. The browser computes a local digest for the integrity comparison. The 124 differing bits are measured on the synthetic `abc` / `abb` vector only.

## F. Likely instructor questions

| Question | Answer |
|---|---|
| Why PBKDF2? | It stretches password guesses and is supported by ASP.NET Core Identity. This app uses its configured HMAC-SHA512 profile. |
| Why use random salts? | They give distinct stored records for repeated passwords and limit reuse of precomputed guesses. |
| What does HMAC add? | Verification requires the shared secret key, so a party who only knows the message cannot freely recompute a valid tag. |
| How do hashing and encryption differ? | Hashing yields a digest with no decrypt operation. Encryption protects confidentiality and supports decryption with the correct key. |
| Why SHA-256 for files? | It gives a compact, widely implemented reference digest with practical collision resistance. Any different digest establishes a difference in bytes. A match is strong evidence against a trusted reference. |
| What can the Inspector see? | Opt-in, allowlisted browser outcomes such as status and progress, plus a scoped, redacted server projection on successful upload. It shows synthetic steps for the cryptographic internals. |
| How does CSRF work? | A browser can attach cookies automatically. The application requires a valid header and paired cookie, verifies the keyed data and request context, and independently checks authorization. |
| Why check authorization on audio? | A valid session identifies an account. The file belongs to a particular artist and remains private except for access by that artist and the administrator. |
| Why MySQL? | Relational constraints and transactions keep accounts, sessions and review records consistent. |
| Why Docker? | Compose gives the app, migrator and database a repeatable local topology with distinct volumes and a loopback bind. |
| How was it tested? | Real MySQL integration, .NET and Node checks, actual Chrome browser workflows, and a fresh classroom smoke covering the six Inspector scenarios. [Validation](FINAL_VALIDATION.md) |

## G. When a live step fails

- Confirm both health routes and the Compose service states. If startup or a build failed, use the private diagnostic procedure and use the screenshots as a temporary classroom fallback. [Demo setup](DEMO_SETUP.md)
- If login returns a limit or lockout, pause attempts. Use the already authenticated rehearsal profile or continue with Instructor view.
- If recovery delivery is delayed, keep the browser on the 202 result, continue with the fixed recovery clock, and check the private mailbox later.
- If upload evidence is sparse on loopback, explain the few available progress events and display the retained rehearsal demo. The redacted trace is short-lived and authorized for the original active upload session.
- If the match fails, verify that the detail is for the upload of the exact original fixture. Use a known rehearsal record and the matching file from the same folder.

## H. Suggested ten-minute sequence

| Time | Screen |
|---|---|
| 0:00–1:00 | Project goal, architecture, source labels |
| 1:00–3:00 | Registration, PBKDF2 and rejected/accepted sign-in |
| 3:00–4:30 | Recovery acknowledgement and reset proof handling |
| 4:30–5:30 | HMAC and CSRF in Instructor view |
| 5:30–8:00 | MP3 upload, redacted trace, private playback, MATCH/MISMATCH |
| 8:00–9:00 | Administrator decision and updated artist view |
| 9:00–10:00 | TR/EN, keyboard replay and questions |
