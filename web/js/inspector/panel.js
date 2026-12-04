// @ts-check
import { h, icon } from '../core/dom.js';
import { onLangChange } from '../core/i18n.js';
import { cardTitle, instructorNote, label } from './copy.js';
import { exampleDetail } from './detail.js';
import { loadExamples } from './examples.js';
import { createPlayer, createRecorder, RETENTION_MS } from './timeline.js';
/** @import { InspectorEvent, Lesson } from './events.js' */
/** @import { Observer } from './observe.js' */
/** @typedef {Awaited<ReturnType<typeof loadExamples>>} Values */

/** @param {InspectorEvent} event */
function titleOf(event) {
  return event.source === 'example' ? cardTitle(event.explanationKey) : label(event.stage);
}

/** @param {string} text @param {() => void} action */
function button(text, action) {
  return h('button', { class: 'btn btn--secondary inspector__button', type: 'button', text, on: { click: action } });
}

/** @param {'browser'|'server'|'example'} source */
function sourceLabel(source) {
  const pictogram = {browser: 'search', server: 'shield', example: 'note'}[source];
  return h('span', { class: ['inspector__origin', 'inspector__origin--' + source] }, icon(pictogram), label(source));
}

/** @param {ReturnType<typeof createRecorder>} recorder @param {Lesson[]} lessons @param {Lesson} first
 * @param {boolean} synthetic @param {() => void} showInstructor @param {() => void} onFault
 */
function createView(recorder, lessons, first, synthetic, showInstructor, onFault) {
  let selected = first;
  let detailed = false;
  let liveId = /** @type {string | null} */ (null);
  let lastLength = -1;
  let interrupted = false;
  const player = createPlayer();
  const reduced = matchMedia('(prefers-reduced-motion: reduce)');
  /** @type {Values | null} */
  let values = null;
  let timer = /** @type {ReturnType<typeof setInterval> | undefined} */ (undefined);

  const select = h('select', { class: 'input inspector__select' },
    lessons.map((lesson) => h('option', { value: lesson, text: label(lesson) })));
  select.value = first;
  const selectorLabel = h('span', { text: label('lesson') });
  const timeline = h('ol', { class: 'inspector__timeline', role: 'list', 'aria-label': label('timeline') });
  const panel = h('section', { class: 'inspector__card', 'aria-label': label('maths') });
  const lifecycle = h('p', { class: 'inspector__lifecycle', role: 'status' });
  const provenance = h('div', { class: 'inspector__provenance' });
  const note = h('p', { class: 'inspector__note' });
  const position = h('output', { class: 'inspector__position' });
  const previous = button(label('previous'), () => seek(player.state().index - 1));
  const next = button(label('next'), () => seek(player.state().index + 1));
  const play = button(label('play'), () => {
    if (reduced.matches) return;
    if (player.state().playing) stop();
    else {
      player.play();
      if (timer === undefined) timer = setInterval(() => { player.tick(); update(); }, 1600);
    }
    update();
  });
  const restart = button(label('restart'), () => seek(0));
  const toggleDetail = button(label('detailed'), () => { detailed = !detailed; update(); });
  const clear = button(label('clear'), () => recorder.clear());
  const instructor = button(label('instructor'), showInstructor);
  const motion = h('p', { class: 'inspector__motion' });
  const caption = h('p', { class: 'inspector__caption' });
  const controls = h('div', { class: 'inspector__controls', role: 'group', 'aria-label': label('playback') },
    previous, next, play, restart, position);
  const root = h('div', { class: 'inspector__view' },
    h('div', { class: 'inspector__tools' }, h('label', {}, selectorLabel, select),
      h('div', { class: 'inspector__buttons' }, toggleDetail, synthetic ? null : [clear, instructor])),
    provenance, lifecycle, controls, motion, panel, timeline,
    note, caption);

  function stop() {
    player.pause();
    clearInterval(timer);
    timer = undefined;
  }

  function purgeTrace() {
    stop();
    player.load(0, true);
    liveId = null;
    lastLength = -1;
    lifecycle.textContent = '';
    timeline.textContent = '';
    panel.textContent = '';
    position.value = '';
  }

  /** @param {number} index @param {boolean} [focus] */
  function seek(index, focus = false) {
    player.seek(index);
    stop();
    update();
    const current = timeline.querySelector('button[aria-current="step"]');
    if (focus && current instanceof HTMLButtonElement) current.focus();
  }

  select.addEventListener('change', () => {
    selected = /** @type {Lesson} */ (select.value);
    liveId = null;
    lastLength = -1;
    seek(0);
  });
  timeline.addEventListener('keydown', (event) => {
    const active = player.state().index;
    const keys = { ArrowRight: active + 1, ArrowDown: active + 1, ArrowLeft: active - 1, ArrowUp: active - 1, Home: 0, End: lastLength - 1 };
    if (!Object.hasOwn(keys, event.key)) return;
    event.preventDefault();
    seek(keys[/** @type {keyof typeof keys} */ (event.key)], true);
  });

  /** @param {InspectorEvent} current */
  function drawCard(current) {
    if (current.source === 'example') {
      panel.replaceChildren(sourceLabel('example'), exampleDetail(current.explanationKey, selected, values, detailed));
    } else if (current.source === 'server' || current.operation === 'upload' || current.operation === 'file_verification') {
      const event = /** @type {import('./events.js').MediaEvent} */ (current);
      panel.replaceChildren(sourceLabel(event.source), h('h3', { text: label(event.stage) }), h('p', { text: mediaSummary(event) }));
    } else {
      const outcome = current.metrics?.outcome;
      const recovery = current.stage === 'recovery_request_end' && outcome === 'success';
      const local = outcome === 'validation' && current.metrics?.httpStatus === undefined;
      panel.replaceChildren(h('div', {}, sourceLabel('browser'), h('h3', { text: titleOf(current) }),
        current.metrics?.httpStatus ? h('code', { text: 'HTTP ' + current.metrics.httpStatus }) : null,
        h('p', { text: outcome ? label(local ? 'localValidation' : recovery ? 'sent' : outcome) : label(current.stage) })));
    }
  }

  /** @param {import('./events.js').MediaEvent} event */
  function mediaSummary(event) {
    const value = event.metrics;
    if (value?.sentBytes !== undefined) return value.sentBytes + ' / ' + value.totalBytes + ' B';
    if (value?.fileBytes !== undefined) return value.fileBytes + ' B';
    return (value?.httpStatus ? 'HTTP ' + value.httpStatus + ' · ' : '') + label(value?.outcome ?? event.state);
  }

  function render() {
    const trace = recorder.inspect(selected, synthetic);
    const mediaBrowser = trace.media.filter(event => event.source === 'browser');
    const mediaServer = trace.media.filter(event => event.source === 'server');
    const list = [...trace.browser, ...mediaBrowser, ...mediaServer, ...trace.examples];
    const changedCapture = liveId !== trace.id;
    let { index, playing } = player.load(list.length, changedCapture);
    if (changedCapture || lastLength !== list.length) {
      liveId = trace.id;
      lastLength = list.length;
      if (trace.browser.length + trace.media.length > 0) {
        index = player.seek(trace.browser.length + trace.media.length - 1).index;
        playing = false;
      }
    }
    if (!playing) stop();
    const active = document.activeElement;
    const focusAt = timeline.contains(active)
      ? Array.from(timeline.querySelectorAll('button')).indexOf(/** @type {HTMLButtonElement} */ (active)) : -1;
    timeline.replaceChildren(...list.map((item, at) =>
      h('li', {}, h('button', {
        type: 'button', class: 'inspector__step', 'aria-current': at === index ? 'step' : null,
        on: { click: () => seek(at, true) },
      }, h('span', { class: 'inspector__ordinal', 'aria-hidden': 'true', text: at + 1 }),
      sourceLabel(item.source), h('span', { text: titleOf(item) })))));
    if (focusAt >= 0) timeline.querySelectorAll('button')[focusAt]?.focus({ preventScroll: true });
    if (list[index]) drawCard(list[index]);
    const last = [...trace.browser].reverse().find((event) => event.metrics);
    const outcome = last?.metrics?.outcome;
    const local = outcome === 'validation' && last?.metrics?.httpStatus === undefined;
    const observation = last ? ['HTTP ' + (last.metrics?.httpStatus ?? ''), label(last.stage),
      label(local ? 'localValidation' : last.stage === 'recovery_request_end' && outcome === 'success' ? 'sent' : outcome ?? 'unavailable')]
      .filter((part) => part !== 'HTTP ').join(' · ') :
      label(synthetic || !trace.id ? 'missing' : trace.browser.length ? 'waiting' : 'ready');
    const lastMedia = mediaBrowser.at(-1);
    const status = lastMedia ? label(lastMedia.stage) + ' · ' + mediaSummary(lastMedia) : observation;
    if (lifecycle.textContent !== status) lifecycle.textContent = status;
    provenance.replaceChildren(sourceLabel('browser'), sourceLabel('example'),
      h('p', {}, sourceLabel('server'), ' ', label(mediaServer.length ? 'serverAvailable' : 'serverAbsent')));
    position.value = String(index + 1) + ' / ' + list.length;
    previous.disabled = index === 0;
    next.disabled = index >= list.length - 1;
    play.disabled = reduced.matches || list.length < 2;
    clear.disabled = !trace.id;
    motion.hidden = !reduced.matches;
    motion.textContent = label('reduced');
    caption.textContent = synthetic ? label('syntheticOnly') : label('limit');
    note.replaceChildren(h('strong', { text: label('note') }), ' ', instructorNote(selected));
    controls.setAttribute('aria-label', label('playback'));
    timeline.setAttribute('aria-label', label('timeline'));
    panel.setAttribute('aria-label', label('maths'));
    selectorLabel.textContent = label('lesson');
    for (const option of select.options) option.textContent = label(option.value);
    for (const [control, text] of /** @type {const} */ ([
      [previous, 'previous'], [next, 'next'], [play, playing ? 'pause' : 'play'], [restart, 'restart'],
      [clear, 'clear'], [instructor, 'instructor'], [toggleDetail, detailed ? 'overview' : 'detailed'],
    ])) control.textContent = label(text);
    toggleDetail.setAttribute('aria-pressed', String(detailed));
  }

  function update() {
    if (interrupted) return;
    try { render(); } catch {
      interrupted = true;
      stop();
      root.replaceChildren(h('p', { text: label('unavailable') }));
      onFault();
    }
  }

  const motionChanged = () => { if (reduced.matches) stop(); update(); };
  reduced.addEventListener('change', motionChanged);
  update();
  loadExamples().then((data) => { values = data; update(); }, () => update());

  return {
    root, update, purgeTrace,
    lesson: () => selected,
    dispose() {
      interrupted = true;
      purgeTrace();
      reduced.removeEventListener('change', motionChanged);
    },
  };
}

/** @param {HTMLElement} host @param {Lesson | null} lesson */
export function mountInspector(host, lesson) {
  let failed = false;
  let disposed = false;
  let expiry = /** @type {ReturnType<typeof setTimeout> | undefined} */ (undefined);
  const shell = h('details', { class: 'inspector', open: lesson === null });
  const summaryText = h('span', { text: label('title') });
  const summary = h('summary', { class: 'inspector__summary' }, icon('shield'), summaryText);
  const captureText = h('p', { class: 'inspector__capture', text: label(lesson ? 'capture' : 'syntheticOnly') });
  let view = /** @type {ReturnType<typeof createView> | undefined} */ (undefined);
  const recorder = createRecorder((reason) => {
    if (reason !== 'observation') {
      clearTimeout(expiry);
      expiry = undefined;
      view?.purgeTrace();
    }
    if (shell.open && !disposed) view?.update();
  }, () => performance.now());
  /** @type {HTMLDialogElement | null} */
  let dialog = null;
  /** @type {ReturnType<typeof createView> | null} */
  let instructorView = null;
  /** @type {HTMLButtonElement | null} */
  let closeButton = null;
  /** @type {HTMLHeadingElement | null} */
  let instructorTitle = null;
  const lessons = lesson ? (lesson === 'upload' || lesson === 'file_verification' ? [lesson] : [lesson, 'csrf']) : ['registration', 'login', 'recovery_request', 'recovery_apply', 'csrf', 'upload', 'file_verification'];

  function openInstructor() {
    const restore = document.activeElement;
    const title = h('h2', { id: 'inspector-instructor-title', text: label('instructor') });
    const close = button(label('close'), () => modal.close());
    const modal = h('dialog', { class: 'inspector__dialog', 'aria-labelledby': title.id },
      h('header', { class: 'inspector__dialog-head' }, title, close));
    const example = createView(recorder, /** @type {Lesson[]} */ (lessons), view?.lesson() ?? 'csrf', true, () => {}, () => {});
    modal.append(example.root);
    document.body.append(modal);
    dialog = modal;
    instructorView = example;
    closeButton = close;
    instructorTitle = title;
    modal.addEventListener('close', () => {
      example.dispose();
      modal.remove();
      dialog = null;
      instructorView = null;
      closeButton = null;
      instructorTitle = null;
      if (restore instanceof HTMLElement) restore.focus();
    }, { once: true });
    modal.showModal();
    close.focus();
  }

  const fault = () => {
    failed = true;
    recorder.clear();
  };
  const show = () => {
    if (disposed || failed) return;
    if (!view) {
      view = createView(recorder, /** @type {Lesson[]} */ (lessons), lesson ?? 'csrf', false, openInstructor, fault);
      shell.append(captureText, view.root);
    }
    view.update();
  };

  function discardView() {
    const previous = view;
    view = undefined;
    previous?.dispose();
    previous?.root.remove();
    captureText.remove();
    recorder.clear();
  }

  /** @param {MutationRecord[]} records */
  function reconcile(records) {
    if (!shell.isConnected) {
      dispose();
      return;
    }
    const changes = records.filter((record) => record.target === shell && record.attributeName === 'open');
    if (changes.length === 0) return;
    if (!shell.open || changes.some((record) => record.oldValue !== null)) discardView();
    if (shell.open) show();
  }

  shell.append(summary);
  host.append(shell);
  if (!lesson) show();
  const observer = new MutationObserver((records) => {
    try { reconcile(records); } catch { fault(); }
  });
  observer.observe(shell, { attributes: true, attributeFilter: ['open'], attributeOldValue: true });
  observer.observe(document, { childList: true, subtree: true });
  const listeners = new AbortController();
  summary.addEventListener('click', (event) => {
    event.preventDefault();
    try {
      reconcile(observer.takeRecords());
      if (disposed) return;
      // The native toggle event is deferred. Purge before the activation closes the disclosure.
      if (shell.open) discardView();
      shell.open = !shell.open;
      observer.takeRecords();
      if (shell.open) show();
    } catch { fault(); }
  }, { signal: listeners.signal });
  const unlisten = onLangChange(() => {
    summaryText.textContent = label('title');
    captureText.textContent = label(lesson ? 'capture' : 'syntheticOnly');
    if (closeButton) closeButton.textContent = label('close');
    if (instructorTitle) instructorTitle.textContent = label('instructor');
    view?.update();
    instructorView?.update();
  });
  window.addEventListener('pagehide', () => {
    discardView();
    dialog?.close();
  }, { signal: listeners.signal });
  window.addEventListener('pageshow', () => {
    try { if (shell.open) show(); } catch { fault(); }
  }, { signal: listeners.signal });

  function dispose() {
    if (disposed) return;
    disposed = true;
    observer.disconnect();
    listeners.abort();
    unlisten();
    discardView();
    dialog?.close();
    shell.remove();
  }

  return {
    /** @returns {Observer | undefined} */
    begin() {
      reconcile(observer.takeRecords());
      if (!lesson || !shell.open || failed || disposed || !shell.isConnected) return undefined;
      const observe = recorder.begin(lesson);
      if (!failed) expiry = setTimeout(() => recorder.clear(), RETENTION_MS);
      return observe;
    },
    beginMedia() {
      reconcile(observer.takeRecords());
      if ((lesson !== 'upload' && lesson !== 'file_verification') || !shell.open || disposed || failed || !shell.isConnected) return;
      recorder.begin(lesson);
      if (!failed) expiry = setTimeout(() => recorder.clear(), RETENTION_MS);
      return recorder.mediaWriter(lesson);
    },
    holdsNavigation() {
      return Boolean(lesson && shell.open && !failed && !disposed && recorder.inspect(lesson).browser.some(
        (event) => event.metrics?.outcome === 'success'));
    },
    dispose,
  };
}
