// @ts-check
import { h } from '../core/dom.js';
import { onLangChange } from '../core/i18n.js';
import { label } from './copy.js';
import { notify } from './observe.js';
/** @import { Lesson } from './events.js' */

/** @param {HTMLElement | null} host @param {Lesson | null} lesson */
export function attachInspector(host, lesson) {
  /** @type {ReturnType<typeof import('./panel.js').mountInspector> | undefined} */
  let panel;
  if (host) {
    import('./panel.js').then(({ mountInspector }) => {
      try { panel = mountInspector(host, lesson); } catch { /* Optional view. */ }
    }, () => {});
  }
  const begin = () => {
    try { return panel?.begin(); } catch { return undefined; }
  };
  return {
    begin,
    beginMedia() { try { return panel?.beginMedia(); } catch { return undefined; } },
    validation() {
      notify(begin(), 'request_outcome', 'validation');
    },
    review() {
      try { return panel?.holdsNavigation() ?? false; } catch { return false; }
    },
  };
}

/** @param {HTMLFormElement} form @param {string} destination @param {boolean} review */
export function finishAuthPage(form, destination, review) {
  if (review) {
    try {
      const onward = h('a', { href: destination, class: 'btn btn--primary', text: label('continue') });
      const status = h('p', { role: 'status', text: label('completeForm') });
      const confirmation = h('div', { class: 'auth__panel' }, status, onward);
      onLangChange(() => {
        status.textContent = label('completeForm');
        onward.textContent = label('continue');
      });
      form.after(confirmation);
      form.reset();
      form.hidden = true;
      onward.focus();
      return;
    } catch {
      // The normal success redirect remains available even without the view.
    }
  }
  location.assign(destination);
}
