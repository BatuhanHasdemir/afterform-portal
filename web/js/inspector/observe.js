// @ts-check
import { ApiError } from '../core/errors.js';
/** @import { Outcome } from './events.js' */
/** @typedef {'request_start'|'request_outcome'|'session_observed'|'token_fetch_start'|'token_fetch_end'|'request_result'|'refresh_observed'} Signal */
/** @typedef {(signal:Signal, outcome?:Outcome, status?:number) => void} Observer */

/** @param {Observer | undefined} target @param {Signal} signal @param {Outcome} [outcome] @param {number} [status] */
export function notify(target, signal, outcome, status) {
  try {
    target?.(signal, outcome, status);
  } catch {
    // An optional presentation consumer cannot change the request.
  }
}

/** @param {unknown} error @param {boolean} aborted @returns {[Outcome, number?]} */
export function publicFailure(error, aborted) {
  if (aborted || error instanceof DOMException && error.name === 'AbortError') return ['aborted'];
  if (!(error instanceof ApiError)) return ['unavailable'];
  const { code, status } = error;
  if (code === 'network.error' && status === 0) return ['network'];
  if ([500, 502, 503, 504].includes(status)) return ['server_error', status];
  if (status === 400 && code === 'validation.failed') return ['validation', 400];
  if (status === 400 && code === 'csrf.invalid') return ['csrf_rejected', 400];
  if (status === 400 && code === 'auth.reset_token_invalid') return ['rejected', 400];
  if (status === 401 && code === 'auth.invalid_credentials') return ['rejected', 401];
  if (status === 401 && code === 'auth.unauthenticated') return ['unauthenticated', 401];
  if (status === 409 && code === 'auth.email_taken') return ['duplicate', 409];
  if (status === 429 && (code === 'rate.limited' || code === 'auth.too_many_attempts')) return ['throttled', 429];
  return ['unavailable'];
}
