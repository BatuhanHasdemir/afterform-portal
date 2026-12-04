// @ts-check
import { LESSONS, OPERATIONS, OUTCOME_STATE, makeExamples, newOperationId, validateEvent } from './events.js';
/** @import { BrowserEvent, BrowserStage, Lesson, Outcome } from './events.js' */
/** @import { Observer, Signal } from './observe.js' */

export const RETENTION_MS = 30 * 60 * 1000;

/** @param {Lesson} lesson @returns {[BrowserStage, BrowserStage]} */
function requestStages(lesson) {
  if (lesson === 'recovery_request') return ['recovery_request_start', 'recovery_request_end'];
  if (lesson === 'recovery_apply') return ['recovery_apply_start', 'recovery_apply_end'];
  return ['request_start', 'request_end'];
}

/** @param {Lesson} lesson @param {string} operationId */
function stream(lesson, operationId) {
  /** @type {BrowserEvent[]} */
  const data = [];
  return {
    /** @param {BrowserStage} stage @param {Outcome} [outcome] @param {number} [status] */
    append(stage, outcome, status) {
      if (data.length >= 64 - LESSONS[lesson].length) return false;
      const state = outcome ? OUTCOME_STATE[outcome] : stage.endsWith('_start') ? 'started' : 'observed';
      const record = validateEvent({
        schemaVersion: 1, source: 'browser', operation: OPERATIONS[lesson],
        operationId, sequence: data.length, stage, state,
        ...(outcome ? { metrics: status === undefined ? { outcome } : { outcome, httpStatus: status } } : {}),
      });
      if (record.kind !== 'valid' || record.event.source !== 'browser') return false;
      data.push(/** @type {BrowserEvent} */ (record.event));
      return true;
    },
    snapshot: () => Object.freeze(data.slice()),
  };
}

/** @param {(reason:'replacement'|'observation'|'discard') => void} changed @param {() => number} [clock] */
export function createRecorder(changed, clock = Date.now) {
  /** @type {{id:string, expiry:number, lesson:Lesson, request:ReturnType<typeof stream>, csrf:ReturnType<typeof stream>} | null} */
  let capture = null;
  /** @type {import('./events.js').MediaEvent[]} */
  let media = [];
  let generation = 0;

  function clear() {
    generation += 1;
    media = [];
    capture = null;
    changed('discard');
  }

  return {
    /** @param {Lesson} lesson @returns {Observer} */
    begin(lesson) {
      media = [];
      const operation = ++generation;
      const id = newOperationId();
      capture = { id, expiry: clock() + RETENTION_MS, lesson, request: stream(lesson, id), csrf: stream('csrf', id) };
      changed('replacement');
      const [start, end] = requestStages(lesson);
      let sent = false;
      /** @type {Outcome | undefined} */
      let terminal;
      let confirmed = false;
      /** @param {Signal} signal @param {Outcome} [outcome] @param {number} [status] */
      return (signal, outcome, status) => {
        if (operation !== generation || !capture) return;
        if (clock() >= capture.expiry) {
          clear();
          return;
        }
        let updated = false;
        switch (signal) {
          case 'request_start':
            if (!sent && !terminal) {
              sent = capture.request.append(start);
              updated = sent;
            }
            break;
          case 'request_outcome':
            if (!terminal && outcome && (sent || ['unavailable', 'network', 'aborted', 'validation'].includes(outcome))) {
              updated = capture.request.append(end, outcome, status);
              if (updated) terminal = outcome;
            }
            break;
          case 'session_observed':
            if (!confirmed && lesson === 'login' && terminal === 'success') {
              confirmed = capture.request.append('session_observed');
              updated = confirmed;
            }
            break;
          case 'token_fetch_start':
          case 'token_fetch_end':
          case 'request_result':
          case 'refresh_observed':
            if (!terminal) updated = capture.csrf.append(signal, outcome, status);
            break;
        }
        if (updated) changed('observation');
      };
    },
    /** @param {'upload'|'file_verification'} lesson */
    mediaWriter(lesson) {
      const owner = generation;
      let sequence = 0;
      let samples = 0;
      let started = false;
      let retrieved = false;
      const active = () => owner === generation && capture?.lesson === lesson && clock() < capture.expiry;
      return {
        active,
        /** @param {string} stage @param {import('./events.js').State} state @param {import('./events.js').MediaMetrics} [metrics] */
        emit(stage, state, metrics) {
          if (!active() || !capture || media.length >= 57 || (stage === 'request_start' && started)
              || (stage === 'transfer_progress' && samples >= 16)) return;
          const result = validateEvent({ schemaVersion: 1, operationId: capture.id, operation: lesson, sequence,
            source: 'browser', stage, state, ...(metrics ? { metrics } : {}) });
          if (result.kind !== 'valid' || result.event.source !== 'browser' || result.event.operation !== lesson) return;
          media.push(/** @type {import('./events.js').MediaEvent} */ (result.event));
          sequence++;
          if (stage === 'request_start') started = true;
          if (stage === 'transfer_progress') samples++;
          changed('observation');
        },
        /** @param {string} id */
        async retrieve(id) {
          if (retrieved || lesson !== 'upload' || !active() || !/^[A-Za-z0-9_-]{21}[AQgw]$/.test(id)) return;
          retrieved = true;
          try {
            const reply = await fetch('/api/inspector/traces/' + id,
              { credentials: 'same-origin', cache: 'no-store', redirect: 'error', signal: AbortSignal.timeout(3000) });
            if (!reply.ok || !active()) return;
            const snapshot = await reply.json();
            if (!active() || snapshot?.schemaVersion !== 1 || Object.keys(snapshot).length !== 2 || !Array.isArray(snapshot.events)
                || snapshot.events.length !== 4 || JSON.stringify(snapshot).length > 16384) return;
            const stages = ['stream_started', 'stream_completed', 'sha256_finalized', 'metadata_committed'];
            /** @type {import('./events.js').MediaEvent[]} */
            const rows = [];
            for (const [index, input] of snapshot.events.entries()) {
              const checked = validateEvent(input);
              if (checked.kind !== 'valid' || checked.event.source !== 'server' || checked.event.operationId !== id
                  || checked.event.sequence !== index || checked.event.stage !== stages[index]) return;
              rows.push(checked.event);
            }
            media.push(...rows);
            changed('observation');
          } catch { /* The server provenance remains unavailable. */ }
        },
      };
    },
    /** @param {Lesson} lesson @param {boolean} [examplesOnly] */
    inspect(lesson, examplesOnly = false) {
      const current = !examplesOnly && capture && clock() < capture.expiry && (capture.lesson === lesson || lesson === 'csrf')
        ? capture : null;
      return Object.freeze({
        id: current?.id ?? null,
        media: current && current.lesson === lesson ? media.slice() : [],
        browser: current ? (lesson === 'csrf' ? current.csrf : current.request).snapshot() : Object.freeze([]),
        examples: makeExamples(lesson, current?.id ?? 'AAAAAAAAAAAAAAAAAAAAAA'),
      });
    },
    clear,
  };
}

export function createPlayer() {
  let size = 0;
  let index = 0;
  let playing = false;
  const state = () => ({ index, playing });
  return {
    state,
    /** @param {number} count @param {boolean} [reset] */
    load(count, reset = false) {
      size = count;
      index = reset ? 0 : Math.min(index, Math.max(0, size - 1));
      if (reset || index >= size - 1) playing = false;
      return state();
    },
    /** @param {number} to */
    seek(to) {
      index = Math.max(0, Math.min(size - 1, to));
      playing = false;
      return state();
    },
    play() {
      if (size > 1) {
        if (index >= size - 1) index = 0;
        playing = true;
      }
      return state();
    },
    pause() {
      playing = false;
      return state();
    },
    tick() {
      if (playing && index < size - 1) index += 1;
      if (index >= size - 1) playing = false;
      return state();
    },
  };
}
