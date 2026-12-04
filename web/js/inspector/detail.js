// @ts-check
import { sha256 } from '../lab/sha256.js';
import { h } from '../core/dom.js';
import { binary8, bytesToHex, hex32, hexToBytes, utf8Bytes } from '../lab/hex.js';
import { cardText, cardTitle, label, technical } from './copy.js';
import { loadExamples, RECOVERY, RECIPE, RESET_RECIPE, traceExample } from './examples.js';
/** @import { Example, Lesson } from './events.js' */
/** @typedef {Awaited<ReturnType<typeof loadExamples>>} Values */
/** @typedef {[string,string]} Row */

/** @param {Row[]} rows */
function valuesTable(rows) {
  return h('dl', { class: 'inspector__values' }, rows.map(([term, value]) =>
    h('div', {}, h('dt', { text: term }), h('dd', {}, h('code', { text: value, dir: 'ltr' })))));
}

/** @param {string} value */
function bitView(value) {
  return h('details', { class: 'inspector__fold' }, h('summary', { text: label('moreBits') }),
    h('code', { text: Array.from(hexToBytes(value).slice(0, 12), binary8).join(' '), dir: 'ltr' }));
}

const SHA_FORMULAS = [
  'M = UTF-8("abc") || 1 || 0ᵏ || INT64_BE(24)',
  'σ₀(x) = ROTR⁷(x) ⊕ ROTR¹⁸(x) ⊕ SHR³(x)',
  'σ₁(x) = ROTR¹⁷(x) ⊕ ROTR¹⁹(x) ⊕ SHR¹⁰(x)',
  'W[t] = σ₁(W[t−2]) + W[t−7] + σ₀(W[t−15]) + W[t−16]',
  'Ch(x,y,z) = (x ∧ y) ⊕ (¬x ∧ z)',
  'Maj(x,y,z) = (x ∧ y) ⊕ (x ∧ z) ⊕ (y ∧ z)',
  'Σ₀(x) = ROTR²(x) ⊕ ROTR¹³(x) ⊕ ROTR²²(x)',
  'Σ₁(x) = ROTR⁶(x) ⊕ ROTR¹¹(x) ⊕ ROTR²⁵(x)',
  'T₁ = h + Σ₁(e) + Ch(e,f,g) + K[t] + W[t]',
  'T₂ = Σ₀(a) + Maj(a,b,c)   |   a′ = T₁ + T₂, e′ = d + T₁',
  'H[i] ← H[i] + state[i] (mod 2³²)',
];

const PBKDF_FORMULAS = [
  'U₁ = HMAC-SHA512(P, S || INT32_BE(i))',
  'Uⱼ = HMAC-SHA512(P, Uⱼ₋₁)',
  'Tᵢ = U₁ ⊕ U₂ ⊕ … ⊕ U꜀',
  'DK = (T₁ || … || Tₗ)[0:dkLen]',
];

/** @param {string[]} list */
function formulas(list) {
  return h('ol', { class: 'inspector__math', 'aria-label': technical('formulas') },
    list.map((line) => h('li', {}, h('code', { text: line, dir: 'ltr' }))));
}

function recoveryClock() {
  const age = h('input', { type: 'range', min: 0, max: RECOVERY.expirySeconds, value: RECOVERY.expirySeconds - 1, step: 1 });
  const consumed = h('input', { type: 'checkbox' });
  const outcome = h('output', { class: 'inspector__clock-result' });
  const update = () => {
    const seconds = Number(age.value);
    const state = consumed.checked ? technical('alreadyUsed')
      : seconds >= RECOVERY.expirySeconds ? technical('expired') : technical('eligible');
    outcome.value = String(seconds) + ' s · ' + state;
    age.setAttribute('aria-valuetext', outcome.value);
  };
  age.addEventListener('input', update);
  consumed.addEventListener('change', update);
  update();
  return h('div', { class: 'inspector__details' },
    h('label', { class: 'inspector__range' }, h('span', { text: technical('exampleClock') }), age, outcome),
    h('label', {}, consumed, ' ', technical('proofUsed')));
}

function renderSha() {
  const trace = traceExample();
  const block = trace.blocks[0];
  const range = h('input', { type: 'range', min: 0, max: 63, value: 0, step: 1 });
  const result = h('div');
  const roundNumber = h('output', { text: '0' });
  const update = () => {
    const t = Number(range.value);
    roundNumber.value = String(t);
    range.setAttribute('aria-valuetext', String(t));
    const round = block.rounds[t];
    result.replaceChildren(valuesTable([
      ['K[t]', hex32(round.K)], ['W[t]', hex32(round.W)], ['Ch', hex32(round.Ch)], ['Maj', hex32(round.Maj)],
      ['Σ₀(a)', hex32(round.S0)], ['Σ₁(e)', hex32(round.S1)], ['T₁', hex32(round.T1)], ['T₂', hex32(round.T2)],
      [label('wordsBefore'), round.before.map(hex32).join(' ')], [label('wordsAfter'), round.after.map(hex32).join(' ')],
    ]));
  };
  range.addEventListener('input', update);
  update();
  return h('div', { class: 'inspector__details' },
    valuesTable([
      ['UTF-8', bytesToHex(utf8Bytes(RECIPE.shaMessage))], [technical('bitLength'), String(trace.padding.messageBits)],
      [technical('paddedBlock'), bytesToHex(trace.padded)], ['W[0] / W[15]', '61626380 / 00000018'],
      ['H₀', block.rounds[0].before.map(hex32).join(' ')],
    ]),
    bitView(bytesToHex(trace.padded)), formulas(SHA_FORMULAS),
    h('p', { text: technical('shift') }),
    h('details', { class: 'inspector__fold' }, h('summary', { text: label('schedule') }),
      valuesTable(block.schedule.map((word, t) => [String(t), hex32(word)]))),
    h('label', { class: 'inspector__range' }, h('span', { text: label('round') }), range, roundNumber), result,
    valuesTable([[technical('feedForward'), block.H.map(hex32).join(' ')], [technical('shaDigest'), bytesToHex(trace.digest)]]));
}

/** @param {Example} key @param {Lesson} lesson @param {Values} data @returns {Row[]} */
function detailRows(key, lesson, data) {
  const { primary, alternate, verified, wrong, rfc, bindings, recoveryDigest, resetOriginal, resetReplacement } = data;
  const reset = lesson === 'recovery_apply';
  const derivation = reset ? resetReplacement : primary;
  const prf = reset ? data.resetPrf : data.prf;
  switch (key) {
    case 'pbkdf2_salt': return [
      ['P (UTF-8)', primary.passwordBytes], ['S₁', primary.salt], ['DK₁', primary.derived],
      ['S₂', alternate.salt], ['DK₂', alternate.derived],
    ];
    case 'pbkdf2_u1': return [
      ['S || INT32_BE(1)', derivation.input], ['K₀ (SHA-512, 128 B)', prf.keyBlock],
      ['K₀ ⊕ ipad', prf.ipad], ['K₀ ⊕ opad', prf.opad], [technical('innerSha512'), prf.inner], ['U₁', derivation.u1],
    ];
    case 'pbkdf2_chain': return [['U₁', derivation.u1], ['U₂', derivation.u2], ['T₁ = U₁ ⊕ U₂', derivation.block], ['DK = T₁[0:32]', derivation.derived]];
    case 'identity_record': return [
      ['01', 'Identity V3'], ['00000002', 'HMAC-SHA512'], ['00000002', 'c = 2'],
      ['00000010', technical('recordSaltLength')], [technical('salt'), primary.salt],
      [technical('subkey'), primary.derived], [technical('record'), primary.identityRecord],
    ];
    case 'login_verify': return [
      [technical('storedSalt'), primary.salt], [technical('storedKey'), primary.derived],
      [technical('matchingKey'), verified.derived], [technical('differentKey'), wrong.derived],
    ];
    case 'session_issue': return [[technical('credentialVersion'), 'v = 1'], [technical('ticket'), technical('ticketSteps')]];
    case 'proof_digest': return [[technical('proof'), RECOVERY.exampleBytes], ['SHA-256', recoveryDigest]];
    case 'proof_policy': return [
      ['t < 3600 s', technical('ifUnused')],
      ['t ≥ 3600 s', technical('expired')], [technical('consumed'), technical('reuseRejected')],
    ];
    case 'reset_commit': return [
      [technical('originalPassword'), RESET_RECIPE.original.password + ' · ' + resetOriginal.passwordBytes],
      [technical('originalSalt'), resetOriginal.salt], [technical('originalKey'), resetOriginal.derived],
      [technical('replacementPassword'), RESET_RECIPE.replacement.password + ' · ' + resetReplacement.passwordBytes],
      [technical('replacementSalt'), resetReplacement.salt], [technical('replacementKey'), resetReplacement.derived],
      [technical('credentialVersion'), 'v = 1 → v = 2'], [technical('sessions'), technical('revoked')],
    ];
    case 'csrf_protocol': return [[technical('pair'), technical('pairFields')]];
    case 'hmac_inner': return [
      ['RFC 4231 K', RECIPE.hmacKey], ['UTF-8("Hi There")', bytesToHex(utf8Bytes(RECIPE.hmacMessage))], ['K₀ (64 B)', rfc.keyBlock],
      ['K₀ ⊕ ipad', rfc.ipad], [technical('innerInput'), rfc.innerInput], [technical('innerSha256'), rfc.inner],
    ];
    case 'hmac_outer': return [['K₀ ⊕ opad', rfc.opad], [technical('outerInput'), rfc.outerInput], ['RFC 4231 MAC', rfc.mac]];
    case 'csrf_binding': return [[technical('exampleSessionA'), bindings[0]], [technical('exampleSessionB'), bindings[1]]];
    default: return [];
  }
}

/** @param {Example} key @param {Lesson} lesson @param {Values | null} data @param {boolean} detailed */
export function exampleDetail(key, lesson, data, detailed) {
  const derivation = lesson === 'recovery_apply' ? data?.resetReplacement : data?.primary;
  const body = h('div', {},
    h('h3', { text: cardTitle(key) }), h('p', { text: cardText(key) }));
  if (key === 'pbkdf2_salt' || key === 'reset_commit') {
    body.append(valuesTable([
      [label('live'), technical('parametersLive')],
      [label('sample'), technical('parametersSample')],
    ]));
  }
  if (key === 'hmac_outer' && data) body.append(valuesTable([['HMAC-SHA256', data.rfc.mac]]));
  if (key === 'pbkdf2_chain' && derivation) body.append(valuesTable([['DK', derivation.derived]]));
  const fold = h('details', { open: detailed, class: 'inspector__fold' }, h('summary', { text: label('maths') }));
  if (key === 'sha256_rounds') {
    fold.append(renderSha());
  } else {
    if (key === 'proof_policy') fold.append(recoveryClock());
    if (key.startsWith('pbkdf2')) fold.append(formulas(PBKDF_FORMULAS));
    if (key === 'hmac_inner' || key === 'hmac_outer') {
      fold.append(formulas(['inner = H((K₀ ⊕ ipad) || message)', 'MAC = H((K₀ ⊕ opad) || inner)', 'ipad = 0x36 · opad = 0x5c']));
    }
    if (data) {
      const rows = detailRows(key, lesson, data);
      fold.append(valuesTable(rows));
      if (key === 'hmac_inner') fold.append(bitView(data.rfc.ipad));
      if (key === 'hmac_outer') fold.append(bitView(data.rfc.opad));
      if (key === 'pbkdf2_chain' && derivation) fold.append(bitView(derivation.block));
    } else {
      fold.append(h('p', { text: label('partial') }));
    }
  }
  if (key === 'avalanche') {
    const original = sha256(utf8Bytes('abc'));
    const modified = sha256(utf8Bytes('abb'));
    const delta = original.map((byte, index) => byte ^ modified[index]);
    const distance = delta.reduce((sum, byte) => sum + byte.toString(2).replaceAll('0', '').length, 0);
    fold.append(valuesTable([['SHA-256(abc)', bytesToHex(original)], ['SHA-256(abb)', bytesToHex(modified)],
      ['XOR', bytesToHex(delta)], ['Hamming', distance + ' / 256']]));
  }
  body.append(fold);
  return body;
}
