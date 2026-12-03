# Inspector event schema and privacy

The implementation's active source of truth is `web/js/inspector/events.js`, which implements the Phase 1 version 1 discriminator for the four authorized scenarios. It accepts only plain data objects and clones validated own properties. Additional properties, accessor values, unsupported versions, unknown enums and inconsistent stage/source/state/metric combinations fail validation. Recorder callbacks construct the event directly. There is no JSON upload or replay import path.

| Field | Phase 4 policy |
|---|---|
| `schemaVersion` | Literal 1. Unsupported versions are distinguished from structural invalidity. |
| `operationId` | Random 128-bit base64url ID created for the optional tab-local capture. A fixed sentinel identifies offline examples. No correlation header is sent. |
| `sequence` | Integer 0–63. Producer increments independently within each stream. The combined browser stream and attached example summary are capped at 64 entries per view. |
| `operation`, `stage`, `source`, `state` | Closed enums for registration, login, password reset and CSRF. Recovery request and apply have distinct stages. Example stages select an immutable recipe entry. |
| `metrics` | Only a coarse outcome and an optional allowed HTTP status. A local validation notice has no HTTP status, and an aborted or unreachable request cannot acquire a fabricated status. |
| `explanationKey`, `algorithmProfile` | Closed catalog references on educational events. Algorithm profiles are present only where an exact fixed fixture applies. |
| `server` | Visible as an unavailable source. Phase 4 has no accepted authentication server events. |

The API adapter classifies its already parsed public error into a narrow enum. The observer receives a signal, an optional enum and an allowed status. It receives no form data, request/response body, header, cookie, address, account identifier, private URL, exception, raw text or authentication timing. No account-lookup outcome is inferred from login or recovery. Registration conflict is the approved public 409 outcome. The CSRF sequence reports the existing fetch, rejection and retrieval behavior, and exposes no pair values. The rotation and cryptographic operations in the lesson are public design explanations or synthetic demonstrations.

There is one current auth capture with a companion CSRF view per tab, held only in memory for at most 30 minutes from the start of the operation. Disclosure activation purges the rendered status, rows, detail and replay state synchronously before closing. Clear, operation replacement, the retention deadline and page exit use the same purge. Unmount disposes the view and its listeners. A single expiry timer belongs to the current capture. Each observer checks a generation counter before accepting a signal, so a late response from a discarded capture cannot restore it. Sign-in and reset retain their initiating safe outcome while the user chooses whether to continue, then navigation clears it. There is no authentication observation in browser storage, clipboard, export or Instructor mode. Instructor playback loads only explicit synthetic entries.

The rendering layer uses text nodes and static DOM identifiers. Replay, technical controls and filters cannot issue mutations or read private input. The optional module and every observer callback have a failure boundary. A rendering failure leaves authentication and its normal navigation active. [Approved design](../phase-01/SECURITY_INSPECTOR_DESIGN.md)
