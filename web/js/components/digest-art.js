// @ts-check
import { s } from '../core/dom.js';
import { hexToBytes } from '../lab/hex.js';

/** @param {string} hex */
export function barHeights(hex) {
  return Array.from(hexToBytes(hex), byte => byte / 255);
}

/** @type {Promise<typeof import('./fingerprint.js') | null> | undefined} */
let renderer;

/**
 * Keep decorative rendering optional so a blocked asset cannot interrupt page initialization.
 * @param {string} hex
 * @param {{className?:string, draw?:boolean}} [options]
 */
export function fingerprint(hex, options) {
  const host = s('svg', {
    class: ['fingerprint', options?.draw && 'fingerprint--draw', options?.className],
    viewBox: '0 0 ' + (hex.length - 1) + ' 32',
    preserveAspectRatio: 'none', 'aria-hidden': 'true', focusable: 'false',
  });
  renderer ??= import('./fingerprint.js').catch(() => null);
  void renderer.then(module => {
    if (!module) return;
    const result = module.fingerprint(hex, options);
    host.replaceChildren(...result.childNodes);
  }).catch(() => { /* A decorative illustration may be omitted. */ });
  return host;
}
