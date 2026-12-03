# Educational cryptography examples

All byte values below belong to the fixed public teaching material. The Inspector receives no Identity runtime record, real salt, HMAC key, cookie, derived key or recovery proof. The live profile summary uses public configuration from the approved implementation. Synthetic examples have their own visible source and recipe version.

| Example | Fixture and output |
|---|---|
| PBKDF2-HMAC-SHA512 | Fictional UTF-8 input `afterform-demo`, salt bytes 00–0f, 2 iterations, 32 output bytes. U1 and U2 are independent native HMAC calls. The full XOR is kept for teaching and the displayed derived key is the first 32 bytes. |
| Salt and verification comparison | The same fictional input under salt 10–1f produces another key. The original salt and input are derived again for the verification comparison. A separate changed lesson input under that original salt produces a different output. |
| Password replacement | `classroom-original` under salt 20–2f and `classroom-replacement` under salt 30–3f each derive 32 bytes with two PBKDF2-HMAC-SHA512 iterations. The reset derivation steps use the replacement input. The commit illustration shows the new credential version, proof consumption and revocation of the old sessions. |
| Identity V3 diagram | Classroom V3 marker 1, PRF 2, work factor 2, salt length 16, fictional salt and 32-byte result. Only the real profile label mentions 220,000 iterations. |
| RFC 4231 case 1 | HMAC-SHA256 with public test key 20 bytes of 0b and UTF-8 message `Hi There`. The result is `b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7`. |
| Session-context illustration | Two short classroom messages differ only in their fictional classroom label. Their MACs illustrate binding and do not use the production token encoding. |
| SHA-256 round inspector | The existing Hash Lab tracer processes UTF-8 `abc`. W[0] is `61626380`, W[15] is `00000018`. It provides all 64 words and rounds, the incoming and outgoing registers, feed-forward and final digest. |
| Recovery illustration | Bytes 40–5f are fixed publicly for the example. The lesson shows their SHA-256 digest. A synthetic clock and a consumed checkbox demonstrate the one-hour boundary and one-use condition. |

Sign-in, sign-out and password reset reissue the CSRF pair with the applicable scope and a fresh nonce under the current signing key. Operational key rotation changes the current key and its identifier. It may keep one previous key for at most one hour. Unexpired pairs can be verified with that key until the configured cutoff or earlier withdrawal. The diagrams show public protocol fields and fixed synthetic data.

The PBKDF2 lesson includes the block counter, HMAC SHA-512 key block, ipad and opad, U chaining, XOR and truncation. Independent Node primitives verify U1, U2, the XOR and the final result. Node HMAC and SHA-256 verify the RFC MAC, its separate inner and outer inputs, the recovery digest and the Hash Lab trace result. The tests pin first-round T1 and T2 and reject modified fixture metadata and reference outputs.

Native Web Crypto performs only short fictional calculations. If it is unavailable, the visible material says numeric data is unavailable and keeps the formula lesson. No browser execution timing is attributed to the live Identity or HMAC operations. [RFC 8018](https://www.rfc-editor.org/rfc/rfc8018.html#section-5.2) · [RFC 4231](https://www.rfc-editor.org/rfc/rfc4231.html#section-4.2) · [FIPS 180-4](https://csrc.nist.gov/pubs/fips/180-4/upd1/final)
