// @ts-check
/** @typedef {'registration'|'login'|'password_reset'|'csrf'|'upload'|'file_verification'} Operation */
/** @typedef {'registration'|'login'|'recovery_request'|'recovery_apply'|'csrf'|'upload'|'file_verification'} Lesson */
/** @typedef {'started'|'observed'|'completed'|'rejected'|'cancelled'|'unavailable'} State */
/** @typedef {'success'|'validation'|'duplicate'|'rejected'|'throttled'|'unauthenticated'|'csrf_rejected'|'server_error'|'network'|'aborted'|'unavailable'} Outcome */
/** @typedef {'request_start'|'request_end'|'session_observed'|'recovery_request_start'|'recovery_request_end'|'recovery_apply_start'|'recovery_apply_end'|'token_fetch_start'|'token_fetch_end'|'request_result'|'refresh_observed'} BrowserStage */
/** @typedef {'example-pbkdf2-c2-v1'|'example-hmac-rfc4231-v1'|'example-sha256-abc-v1'} Profile */
/** @typedef {'pbkdf2_salt'|'pbkdf2_u1'|'pbkdf2_chain'|'identity_record'|'login_verify'|'session_issue'|'proof_digest'|'proof_policy'|'reset_commit'|'csrf_protocol'|'hmac_inner'|'hmac_outer'|'sha256_rounds'|'csrf_binding'|'avalanche'|'upload_blocks'} Example */
/** @typedef {{schemaVersion:1, operationId:string, sequence:number, operation:Operation}} Common */
/** @typedef {Readonly<Common & {source:'browser', stage:BrowserStage, state:State, metrics?:Readonly<{outcome:Outcome,httpStatus?:number}>}>} BrowserEvent */
/** @typedef {Readonly<Common & {source:'example', stage:'explanation', state:'observed', explanationKey:Example, algorithmProfile?:Profile}>} ExampleEvent */
/** @typedef {Readonly<{outcome?:'match'|'mismatch'|'unavailable',httpStatus?:number,sentBytes?:number,totalBytes?:number,fileBytes?:number}>} MediaMetrics */
/** @typedef {Readonly<Common & {operation:'upload'|'file_verification',source:'browser'|'server',stage:string,state:State,metrics?:MediaMetrics}>} MediaEvent */
/** @typedef {BrowserEvent | ExampleEvent | MediaEvent} InspectorEvent */

export const LESSONS = Object.freeze(/** @type {const} */ ({
  upload: ['upload_blocks', 'sha256_rounds'],
  file_verification: ['avalanche', 'sha256_rounds'],
  registration: ['pbkdf2_salt', 'pbkdf2_u1', 'pbkdf2_chain', 'identity_record'],
  login: ['pbkdf2_salt', 'pbkdf2_u1', 'pbkdf2_chain', 'login_verify', 'session_issue'],
  recovery_request: ['proof_digest', 'proof_policy'],
  recovery_apply: ['proof_digest', 'proof_policy', 'pbkdf2_u1', 'pbkdf2_chain', 'reset_commit'],
  csrf: ['csrf_protocol', 'hmac_inner', 'hmac_outer', 'sha256_rounds', 'csrf_binding'],
}));
Object.values(LESSONS).forEach(Object.freeze);

/** @type {Readonly<Record<Lesson, Operation>>} */
export const OPERATIONS = Object.freeze({
  upload: 'upload', file_verification: 'file_verification',
  registration: 'registration', login: 'login', recovery_request: 'password_reset',
  recovery_apply: 'password_reset', csrf: 'csrf',
});

/** @type {Readonly<Partial<Record<Example, Profile>>>} */
const PROFILES = Object.freeze({
  pbkdf2_salt: 'example-pbkdf2-c2-v1', pbkdf2_u1: 'example-pbkdf2-c2-v1',
  pbkdf2_chain: 'example-pbkdf2-c2-v1', identity_record: 'example-pbkdf2-c2-v1', login_verify: 'example-pbkdf2-c2-v1',
  reset_commit: 'example-pbkdf2-c2-v1', hmac_inner: 'example-hmac-rfc4231-v1',
  hmac_outer: 'example-hmac-rfc4231-v1', sha256_rounds: 'example-sha256-abc-v1',
});

/** @type {Readonly<Partial<Record<BrowserStage, Operation[]>>>} */
const STAGES = Object.freeze({
  request_start: ['registration', 'login'], request_end: ['registration', 'login'], session_observed: ['login'],
  recovery_request_start: ['password_reset'], recovery_request_end: ['password_reset'],
  recovery_apply_start: ['password_reset'], recovery_apply_end: ['password_reset'],
  token_fetch_start: ['csrf'], token_fetch_end: ['csrf'], request_result: ['csrf'], refresh_observed: ['csrf'],
});

/** @type {Readonly<Record<Outcome, State>>} */
export const OUTCOME_STATE = Object.freeze({
  success: 'completed', validation: 'rejected', duplicate: 'rejected', rejected: 'rejected',
  throttled: 'rejected', unauthenticated: 'rejected', csrf_rejected: 'rejected', server_error: 'unavailable',
  network: 'unavailable', aborted: 'cancelled', unavailable: 'unavailable',
});

/** @type {Readonly<Record<Outcome, number[]>>} */
const OUTCOME_STATUS = Object.freeze({
  success: [200, 201, 202, 204], validation: [400], duplicate: [409], rejected: [400, 401], throttled: [429],
  unauthenticated: [401], csrf_rejected: [400], server_error: [500, 502, 503, 504], network: [], aborted: [], unavailable: [],
});

/** @param {unknown} value @returns {Record<string, unknown> | null} */
function plainData(value) {
  if (typeof value !== 'object' || value === null || Object.getPrototypeOf(value) !== Object.prototype) return null;
  const descriptors = Object.getOwnPropertyDescriptors(value);
  if (Reflect.ownKeys(descriptors).some((key) => typeof key !== 'string' || !('value' in descriptors[key]))) return null;
  return Object.fromEntries(Object.entries(descriptors).map(([key, descriptor]) => [key, descriptor.value]));
}

/** @param {Record<string, unknown>} item @param {string[]} fields */
const exactly = (item, fields) => Object.keys(item).length === fields.length && fields.every((key) => Object.hasOwn(item, key));

/** @param {unknown} input @returns {{kind:'valid', event: InspectorEvent}|{kind:'invalid'|'unsupported-version'}} */
export function validateEvent(input) {
  try { return validateRecord(input); } catch { return { kind: 'invalid' }; }
}

/** @param {unknown} input @returns {{kind:'valid', event: InspectorEvent}|{kind:'invalid'|'unsupported-version'}} */
function validateRecord(input) {
  const item = plainData(input);
  if (!item || !Object.hasOwn(item, 'schemaVersion')) return { kind: 'invalid' };
  if (item.schemaVersion !== 1) return { kind: 'unsupported-version' };
  const { operation, stage, state, source, operationId, sequence, explanationKey, algorithmProfile } = item;
  const common = ['schemaVersion', 'operationId', 'sequence', 'operation', 'stage', 'source', 'state'];
  if (typeof operationId !== 'string' || !/^[A-Za-z0-9_-]{21}[AQgw]$/.test(operationId)
    || typeof sequence !== 'number' || !Number.isInteger(sequence) || sequence < 0 || sequence > 63
    || typeof operation !== 'string' || !Object.values(OPERATIONS).includes(/** @type {Operation} */ (operation))) return { kind: 'invalid' };
  if (source === 'example') {
    if (typeof explanationKey !== 'string') return { kind: 'invalid' };
    const profile = Object.hasOwn(PROFILES, explanationKey) ? PROFILES[/** @type {Example} */ (explanationKey)] : undefined;
    if (!exactly(item, profile ? [...common, 'explanationKey', 'algorithmProfile'] : [...common, 'explanationKey'])
      || stage !== 'explanation' || state !== 'observed' || profile !== algorithmProfile
      || !Object.entries(LESSONS).some(([lesson, keys]) => OPERATIONS[/** @type {Lesson} */ (lesson)] === operation
        && /** @type {readonly string[]} */ (keys).includes(explanationKey))) return { kind: 'invalid' };
    return { kind: 'valid', event: Object.freeze(/** @type {ExampleEvent} */ (/** @type {unknown} */ (item))) };
  }
  if (operation === 'upload' || operation === 'file_verification') {
    if (typeof stage !== 'string' || typeof state !== 'string') return { kind: 'invalid' };
    const metrics = plainData(item.metrics);
    if (!exactly(item, metrics ? [...common, 'metrics'] : common)
        || !validMedia(operation, source, stage, state, metrics)) return { kind: 'invalid' };
    if (metrics) item.metrics = Object.freeze(metrics);
    return { kind: 'valid', event: Object.freeze(/** @type {MediaEvent} */ (/** @type {unknown} */ (item))) };
  }
  if (source !== 'browser' || typeof stage !== 'string' || !Object.hasOwn(STAGES, stage)
    || !STAGES[/** @type {BrowserStage} */ (stage)]?.includes(/** @type {Operation} */ (operation))) return { kind: 'invalid' };
  if (stage.endsWith('_start') || stage === 'refresh_observed' || stage === 'session_observed') {
    if (!exactly(item, common) || state !== (stage.endsWith('_start') ? 'started' : 'observed')) return { kind: 'invalid' };
  } else {
    const metrics = plainData(item.metrics);
    if (!exactly(item, [...common, 'metrics']) || !metrics || typeof metrics.outcome !== 'string'
      || !Object.hasOwn(OUTCOME_STATE, metrics.outcome)) return { kind: 'invalid' };
    const outcome = /** @type {Outcome} */ (metrics.outcome);
    const status = metrics.httpStatus;
    if (state !== OUTCOME_STATE[outcome] || !exactly(metrics, status === undefined ? ['outcome'] : ['outcome', 'httpStatus'])
      || (status === undefined ? outcome !== 'validation' && OUTCOME_STATUS[outcome].length !== 0
        : typeof status !== 'number' || !OUTCOME_STATUS[outcome].includes(status))) return { kind: 'invalid' };
    const expected = stage === 'recovery_request_end' ? 202 : stage === 'recovery_apply_end' ? 204
      : operation === 'registration' ? 201 : stage === 'request_result' ? null : 200;
    if ((outcome === 'success' && expected !== null && status !== expected)
      || (outcome === 'duplicate' && operation !== 'registration')
      || (outcome === 'validation' && operation === 'csrf')
      || (outcome === 'rejected' && !(operation === 'login' && status === 401 || stage === 'recovery_apply_end' && status === 400))
      || (outcome === 'throttled' && !(operation === 'login' || stage === 'recovery_request_end'))
      || (outcome === 'csrf_rejected' && stage === 'token_fetch_end')) return { kind: 'invalid' };
    item.metrics = Object.freeze(metrics);
  }
  return { kind: 'valid', event: Object.freeze(/** @type {BrowserEvent} */ (/** @type {unknown} */ (item))) };
}

/**
 * @param {'upload'|'file_verification'} operation @param {unknown} source
 * @param {string} stage @param {string} state @param {Record<string, unknown> | null} metrics
 */
function validMedia(operation, source, stage, state, metrics) {
  const bounded = (/** @type {unknown} */ value, /** @type {number} */ max) =>
    typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= max;
  if (source === 'server') {
    if (operation !== 'upload') return false;
    if (stage === 'stream_started') return state === 'started' && !metrics;
    if (stage === 'stream_completed') return state === 'completed' && !!metrics
      && exactly(metrics, ['fileBytes']) && bounded(metrics.fileBytes, 100_000_000) && Number(metrics.fileBytes) > 0;
    return ['sha256_finalized', 'metadata_committed'].includes(stage) && state === 'completed' && !metrics;
  }
  if (source !== 'browser') return false;
  if (stage === 'digest_compared') return state === 'observed' && !!metrics && exactly(metrics, ['outcome'])
    && typeof metrics.outcome === 'string' && ['match', 'mismatch', 'unavailable'].includes(metrics.outcome);
  if (operation === 'file_verification') return !metrics && (
    ['file_read_start', 'sha256_start'].includes(stage) && state === 'started'
    || ['file_read_end', 'sha256_end'].includes(stage) && state === 'completed');
  if (stage === 'request_start') return state === 'started' && !metrics;
  if (stage === 'transfer_progress') return state === 'observed' && !!metrics
    && exactly(metrics, ['sentBytes', 'totalBytes']) && bounded(metrics.sentBytes, 101_000_000)
    && bounded(metrics.totalBytes, 101_000_000) && Number(metrics.sentBytes) <= Number(metrics.totalBytes);
  if (stage !== 'request_end') return false;
  if (!metrics) return ['cancelled', 'unavailable'].includes(state);
  if (!exactly(metrics, ['httpStatus']) || typeof metrics.httpStatus !== 'number' || !Number.isInteger(metrics.httpStatus)) return false;
  const status = metrics.httpStatus;
  return state === 'completed' && status === 201
    || state === 'rejected' && [400, 401, 403, 413, 415, 429].includes(status)
    || state === 'unavailable' && status >= 500 && status <= 599;
}

/** @param {Lesson} lesson @param {string} operationId @returns {readonly ExampleEvent[]} */
export function makeExamples(lesson, operationId) {
  return Object.freeze(LESSONS[lesson].map((explanationKey, sequence) => Object.freeze({
    schemaVersion: 1, operation: OPERATIONS[lesson], operationId, sequence, source: 'example',
    stage: 'explanation', state: 'observed', explanationKey,
    ...(PROFILES[explanationKey] ? { algorithmProfile: PROFILES[explanationKey] } : {}),
  })));
}

export function newOperationId() {
  const bytes = globalThis.crypto.getRandomValues(new Uint8Array(16));
  return btoa(String.fromCharCode(...bytes)).replaceAll('+', '-').replaceAll('/', '_').replaceAll('=', '');
}
