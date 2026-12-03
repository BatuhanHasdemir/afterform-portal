# Instructor storyboards

The six scenarios start from disposable classroom accounts and media. Each example can be paused, stepped in either direction, replayed or expanded to fullscreen. Arrow keys and Home/End navigate the focused timeline. A replay uses the captured projection and fixed examples without repeating the application action. Reduced-motion mode retains every explanation. Source labels below are exactly those the Instructor view shows. [Inspector rules](SECURITY_INSPECTOR_DESIGN.md)

## Shared mathematical reference

- **Salt** is public to the password verifier, random and unique with overwhelming probability. A 16-byte CSPRNG draw has a nominal 128-bit space. For `n` independent samples and small collision probability, the birthday approximation is `n(n-1)/2^129`. Distinct salts make equal passwords derive differently and block reuse of a precomputed result across records. The salt does not make a weak password hard to guess by itself.
- **HMAC** uses a hash with block width `B`. Hash keys longer than `B`, then zero-pad to a block as `K0`. The inner input is `(K0 XOR ipad) || message` and the outer input is `(K0 XOR opad) || innerDigest`. For each byte ipad is `0x36` and opad is `0x5c`. The block width is 128 bytes for SHA-512 and 64 bytes for SHA-256. Expand the first few bit and hex bytes side by side. [RFC 2104](https://www.rfc-editor.org/rfc/rfc2104.html)
- **PBKDF2** with PRF = HMAC-SHA512 uses `U1 = PRF(P, S || INT32_BE(i))`, `Uj = PRF(P, U[j-1])` and `T[i] = U1 XOR U2 XOR … XOR U[c]`. Concatenate blocks, then truncate to requested derived length. Here hLen = 64 bytes and dkLen = 32, so one block provides the key. The live profile is c = 220,000 and the example is c = 2. Native calls supply operation boundaries, with no actual per-iteration measurement or intermediate access. [RFC 8018 §5.2](https://www.rfc-editor.org/rfc/rfc8018.html#section-5.2)
- **SHA-256** appends a 1 bit, zeroes until length is 448 modulo 512, and the original bit length as a 64-bit big-endian integer. Each 512-bit block supplies W[0]–W[15]. For t ≥ 16, `W[t] = σ1(W[t-2]) + W[t-7] + σ0(W[t-15]) + W[t-16]` modulo 2³². `σ0` uses ROTR 7, ROTR 18 and SHR 3. `σ1` uses ROTR 17, ROTR 19 and SHR 10. The compressor runs 64 rounds. `Ch(x,y,z) = (x AND y) XOR ((NOT x) AND z)`. `Maj(x,y,z) = (x AND y) XOR (x AND z) XOR (y AND z)`. `Σ0` rotates 2, 13, 22 and `Σ1` rotates 6, 11, 25. Show `T1 = h + Σ1(e) + Ch(e,f,g) + K[t] + W[t]` and `T2 = Σ0(a) + Maj(a,b,c)` modulo 2³². Registers shift, with new a = T1+T2 and e = d+T1. Add final registers to the incoming state, then serialize the final eight words as the 32-byte digest. Rotations wrap bits while shifts discard them. [FIPS 180-4](https://csrc.nist.gov/pubs/fips/180-4/upd1/final)
- **Hamming distance** sums the set-bit counts of pairwise XOR bytes. For independent 256-bit digests the expected count is about 128, with variation. A measured synthetic example below has distance 124. Matching a digest establishes equality to a chosen reference with collision resistance assumptions.

## 1. Registration

1. **User action and screen.** Submit a fresh artist registration. Show current validation and the normal sign-in prompt after success.
2. **Actual work.** The target validates fields, gets a fresh CSPRNG salt, runs native Identity PBKDF2 at the public profile and commits the new credential plus artist role under a unique normalized-email constraint.
3. **MEASURED IN BROWSER.** Request start and visible 201, field error or documented duplicate outcome. No raw fields or internal durations.
4. **REPORTED BY SERVER.** Auth branch spans and live result bytes stay out of this view. The page can explain the target profile as public catalog content.
5. **EDUCATIONAL EXAMPLE.** Generate a classroom salt separately, then pin a deterministic replay fixture. Use the public sample string `afterform-demo`, salt bytes `00..0f`, c=2 and dkLen=32. Read U1’s first eight bytes `2da153dfc17a5d05` and U2’s `8bb87348689c6863`. Step through XOR, with the first 32 bytes `a6192097a9e635660dc2627ccce8e42e0e72b8343571856293ed514d4a8d7456`. Change only the synthetic salt and compare. Expand a synthetic Identity record diagram into version, PRF, count, lengths and values.
6. **Navigation and talking point.** Pause at random generation, salted U1 setup, HMAC internals, XOR and record fields. Contrast parameters for the example and target in the respective profiles. Talk through why the salt is stored and why hashes are not stored passwords that can be decrypted.
7. **Privacy and verification.** No submitted password, real salt or production derived bytes. Check known vector, distinct salts on two fresh synthetic registrations, 16/32 widths, order, stable profile labels, validation/409 behavior, and replay network silence.

## 2. Login

1. **User action and screen.** Sign in with the same disposable account, then separately show a failed sign-in and the normal lockout countdown policy.
2. **Actual work.** The target normalizes the key, applies limits, retrieves the appropriate credential or uses dummy work, derives with the registered salt, verifies in fixed time, checks the credential version under lock and commits a fresh session on success. It then rotates the paired CSRF cookie.
3. **MEASURED IN BROWSER.** Submit, generic failure/429 or successful session confirmation. Shape communicates the same public status for equivalent known and unknown failures. No timing per branch.
4. **REPORTED BY SERVER.** Account lookup, dummy work, comparison state, work timing and session value are suppressed from public traces. Normal app outcomes still drive the panel.
5. **EDUCATIONAL EXAMPLE.** Load the registration fixture record and reuse its original 16 bytes. Replay the HMAC-SHA512 U chain with c=2 and the stored key from storyboard 1. Show two equal-size example keys and a fixed-time comparison concept using a public check result. Change the synthetic password to make the result differ. Explain that fixed-time comparison covers the comparison primitive. Then show a symbolic session issue and the transition to a fresh CSRF token.
6. **Navigation and talking point.** Pause at reuse of the stored parameter profile, U1/U2 and XOR, compare and session creation. Explain why a fresh salt here would produce different bytes, why the live cost is 220,000 calls for its one-block derivation, what the 32-byte value means and why network response time still needs separate testing.
7. **Privacy and verification.** No real lookup hit, salt, hash, duration, cookie or session ID. Check synthetic correct/wrong password, no leak across equivalent failed attempts, fifth-attempt 429, mid-login reset barriers, version validation, and replay side-effect prevention.

## 3. Password reset

1. **User action and screen.** Request a link for a disposable address. Show the same acknowledgement for a valid address with or without an account. Open an authorized classroom link out of band, enter a replacement and return to sign-in.
2. **Actual work.** The target accepts the same request form, uses a bounded asynchronous delivery path, generates proof when applicable, stores only a digest and expiry, and validates that proof before locking the user row. Commit token use, new salted record and old-session revocation together.
3. **MEASURED IN BROWSER.** Request start and generic accepted, then separate apply start and accepted or rejected. Keep the two real requests distinguishable without linking on account identifiers or token data.
4. **REPORTED BY SERVER.** Do not report mail enqueued, account lookup, validity branches or token creation timestamps in the public view. The two acknowledgements keep their empty bodies.
5. **EDUCATIONAL EXAMPLE.** Show synthetic 32-byte token generation, SHA-256 of its canonical bytes and the server’s stored digest row diagram. Step through example-clock comparisons before and at expiry, then mark one use and illustrate the new password salt, credential version increase and revocation of symbolic sessions.
6. **Navigation and talking point.** Pause at token hashing, expiry, transaction and rejected replay. Explain why a uniformly random token can use fast SHA-256 while passwords require a work factor. Explain why old login sessions become invalid and why a captured demo replay does not submit the form.
7. **Privacy and verification.** No address, link, token, hash, account flag or confirmation timing. Check accepted parity, parser errors, exact expiry, one successful reset with concurrent reuse, rollback, multiple open sessions and unchanged bodyless 202/204.

## 4. CSRF protection

1. **User action and screen.** Submit a normal state-changing request after obtaining the token. In a controlled test environment show a stale pair being rejected, then normal token refresh and a one-time retry.
2. **Actual work.** The target issues a cookie/token pair, checks token header, binding and expiry with HMAC-SHA256 and fixed-time comparison before parsing, and rotates on auth changes. A protected request uses a live session binding.
3. **MEASURED IN BROWSER.** Observe token-fetch completion, accepted/CSRF-rejected request and a refresh. Display no token/string from a header.
4. **REPORTED BY SERVER.** No extra public validation stages in v1. The existing response status reflects the real policy outcome.
5. **EDUCATIONAL EXAMPLE.** Use RFC 4231 case 1 with the public fixture key twenty bytes of `0b` and message `Hi There`. Step through 64-byte key block, ipad and opad XOR, inner SHA-256 and outer SHA-256, terminating at `b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7`. Then show separate synthetic binding fields with distinct demo sessions. The published vector and binding lesson are illustrative and independent from a live token.
6. **Navigation and talking point.** Pause after inner and outer inputs, and when switching example sessions. Explain that HMAC authenticates a message under a key, and the cookie pairing and live session are distinct inputs to policy.
7. **Privacy and verification.** No real HMAC key, cookie, header, binding ID or MAC. Verify the published vector, stale binding, multi-tab reuse, same-user separate sessions, logout reset, restart, key rollover, malformed input ordering, and one retry only. [RFC 4231 §4.2](https://www.rfc-editor.org/rfc/rfc4231.html#section-4.2)

## 5. MP3 upload

1. **User action and screen.** Select and upload a synthetic tone MP3. Show browser progress, success, saved details and an authorized digest comparison.
2. **Actual work.** Client may compute a local digest. Server authenticates/authorizes the artist, checks CSRF before reading the body, stages the file while incrementally hashing, counts bytes, validates the signature, finalizes SHA-256 and commits metadata.
3. **MEASURED IN BROWSER.** Request start, actual transport bytes, accepted/rejected response and local match/mismatch if observed. Client transport count may exceed file bytes due to framing.
4. **REPORTED BY SERVER.** Stream start/end, authorized file-byte count, digest finalized and metadata committed. Show only observed boundaries and available measured intervals from the authorized upload snapshot.
5. **EDUCATIONAL EXAMPLE.** Run `sha256Trace` on UTF-8 `abc`. Explain padding with `61 62 63 80`, W[0]=`61626380` and W[15]=`00000018`. Show schedule terms, Ch and Maj bit cells, original and updated a–h, each of 64 rounds, feed-forward, then the synthetic digest `ba7816bf…f20015ad`. Repeat with a separate multiblock fixture to illustrate chaining. A server reading chunks need not align read buffers to SHA-256 compression blocks.
6. **Navigation and talking point.** Pause after client transfer, server digest and persistence as separate events, then seek W and round panels. Explain why transfer completion cannot prove the record was saved. The live file’s digest may be on the normal detail view while the lesson uses the sample bytes.
7. **Privacy and verification.** No private bytes, filename, digest or ID in the trace. Verify default limit equality, one-byte excess, native/reference digest of a fixture, stream abort/rollback, no progress fabrication, and server trace owner/session/TTL access.

## 6. Local file integrity verification

1. **User action and screen.** Select the original fixture in the authorized demo detail view and observe a match. Select a one-bit-modified copy and observe a mismatch.
2. **Actual work.** The normal detail API supplies an authorized stored digest. The browser reads local bytes, calls native Web Crypto SHA-256 and compares the resulting digest. The selected file stays on-device.
3. **MEASURED IN BROWSER.** File read and native digest boundaries, optional real local duration and matching/mismatching outcome. Display no local file identity or raw data in the trace.
4. **REPORTED BY SERVER.** None for the local selection. Explain the pre-existing data fetch as the source of the reference value.
5. **EDUCATIONAL EXAMPLE.** Show `abc` as bytes `61 62 63`, with the last byte `01100011`. Flip its low bit to `01100010` for `abb`. SHA-256 changes from `ba7816bf…f20015ad` to `715edf8b…9296d`. XOR corresponding digest bytes, count set bits and show **124 / 256** for this fixture. Add a same-file demonstration with distance 0.
6. **Navigation and talking point.** Pause at reference provenance, local calculation, equality and changed-bit grid. Explain why approximate half is statistical and why digest equality does not prove provenance or absence of harmful content by itself.
7. **Privacy and verification.** No verification POST or file disclosure. Test matching and modified bytes, unavailable Web Crypto, new selection superseding stale work, an exact Hamming result, and replay without reading the private file again.

The fixture PBKDF2/HMAC values and the 124-bit difference were independently checked with Node’s cryptographic primitives during Phase 1. These are reference checks of the storyboard values. The Inspector UI, structured instrumentation and replay acceptance tests remain future phase work.
