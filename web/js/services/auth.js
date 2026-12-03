// @ts-check
import * as api from '../core/api.js';
import * as csrf from '../core/csrf.js';
import * as session from '../core/session.js';
import { notify } from '../inspector/observe.js';
/** @import { User } from '../core/types.js' */
/** @import { Observer } from '../inspector/observe.js' */

// The server binds the CSRF token to the signed-in identity, so every sign-in and sign-out
// also drops the cached token.

/**
 * @param {{ email: string, password: string }} credentials
 * @param {Observer} [observe]
 * @returns {Promise<User>}
 */
export async function login({ email, password }, observe) {
  const result = /** @type {{ user: User }} */ (
    await api.post('/auth/login', { email: email.trim(), password }, { observe })
  );
  session.set(result.user);
  csrf.reset();
  notify(observe, 'session_observed');
  return result.user;
}

/** @param {{ displayName: string, email: string, password: string }} account @param {Observer} [observe] */
export async function register({ displayName, email, password }, observe) {
  await api.post('/auth/register', {
    displayName: displayName.trim(),
    email: email.trim(),
    password,
  }, { observe });
}

/** @param {{ email: string }} request @param {Observer} [observe] */
export async function forgotPassword({ email }, observe) {
  await api.post('/auth/forgot-password', { email: email.trim() }, { observe });
}

/** @param {{ email: string, token: string, newPassword: string }} request @param {Observer} [observe] */
export async function resetPassword({ email, token, newPassword }, observe) {
  await api.post('/auth/reset-password', { email, token, newPassword }, { observe });
}

export async function logout() {
  await api.post('/auth/logout');
  session.clear();
  csrf.reset();
}
