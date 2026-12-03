# Authentication contract verification

The seven Phase 3 HTTP operations inherit the approved OpenAPI responses. The JSON boundary accepts UTF-8 application/json and caps input at 16 KiB. Body validation uses case-sensitive property names, ordinary last-value semantics, UTF-16 lengths and ECMAScript trimming. Invalid UTF-8, unsupported charset and escaped unpaired surrogate strings are rejected. The surrogate rejection is the planned difference from the Express mock's parser. Bodyless logout remains valid and successful 202/204 responses have no body. Malformed JSON is handled after CSRF. OPTIONS returns the coded 404 without an Allow or CORS header. HEAD on GET operations preserves the status with no body. Private API responses use no-store.

The portable .NET adapter in `tests/contract/dotnet-auth-cases.mjs` selects only the shared fixtures whose route is one of the seven Phase 3 operations. Run it against a freshly started disposable app because the forgot-password fixture intentionally exhausts its fixed window. The remaining 24 of the 44 fixture requests cover Phase 5 demo, admin and media contracts. The .NET HTTP integration project adds cases outside the portable subset for login, roles, session and CSRF transitions, reset, hostile encodings and cookie attributes. A separate portable-host script exercises equivalent known and unknown credential failures, lockout and per-socket-IP rate limits.

~~~powershell
$env:AFTERFORM_DOTNET_URL = 'http://127.0.0.1:5213'
node --test tests/contract/dotnet-auth-cases.mjs
~~~

Use an independently restarted disposable app for `node --test tests/contract/dotnet-auth-rates.mjs`. Actual command outcomes and environment details are recorded in the Developer report. [Approved contract](../phase-01/API_CONTRACT_DECISIONS.md) · [OpenAPI](../../openapi.yaml)
