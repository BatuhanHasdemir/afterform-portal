// @ts-check
import { bytesToHex, hexToBytes, utf8Bytes } from '../lab/hex.js';
import { sha256, sha256Trace } from '../lab/sha256.js';

export const RECIPE = Object.freeze({
  version: 1, password: 'afterform-demo', salt: '000102030405060708090a0b0c0d0e0f',
  iterations: 2, dkLength: 32, hmacKey: '0b'.repeat(20), hmacMessage: 'Hi There', shaMessage: 'abc',
  pbkdf2Expected: 'a6192097a9e635660dc2627ccce8e42e0e72b8343571856293ed514d4a8d7456',
  hmacExpected: 'b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7',
  shaExpected: 'ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad',
});

export const RECOVERY = Object.freeze({
  exampleBytes: bytesToHex(Uint8Array.from({length: 32}, (_, index) => 64 + index)),
  expirySeconds: 3600,
});

export const RESET_RECIPE = Object.freeze({
  original: Object.freeze({
    password: 'classroom-original',
    salt: '202122232425262728292a2b2c2d2e2f',
    expected: '35c1814fd4ece72ae95860ed6d22d996301c66372a444f972a1d016ce1eb0a4c',
  }),
  replacement: Object.freeze({
    password: 'classroom-replacement',
    salt: '303132333435363738393a3b3c3d3e3f',
    expected: '784811db323d75f071a8dcf4b6a47ebbf53e3cacc7a0b7f22a8ee061c40f2d60',
  }),
});

/** @param {unknown} input */
export function validRecipe(input) {
  if (input === null || typeof input !== 'object' || Object.getPrototypeOf(input) !== Object.prototype) return false;
  const fields = Object.getOwnPropertyDescriptors(input);
  return Reflect.ownKeys(fields).length === Object.keys(RECIPE).length
    && Object.entries(RECIPE).every(([name, value]) => fields[name] && 'value' in fields[name] && fields[name].value === value);
}

/** @param {...Uint8Array} parts */
function join(...parts) {
  const bytes = new Uint8Array(parts.reduce((sum, part) => sum + part.length, 0));
  let offset = 0;
  for (const part of parts) {
    bytes.set(part, offset);
    offset += part.length;
  }
  return bytes;
}

/** @param {Uint8Array} left @param {Uint8Array} right */
function xor(left, right) {
  return Uint8Array.from(left, (byte, index) => byte ^ right[index]);
}

/** @param {'SHA-256'|'SHA-512'} hash @param {Uint8Array} key @param {Uint8Array} message */
async function hmacDetail(hash, key, message) {
  const subtle = globalThis.crypto.subtle;
  const block = new Uint8Array(hash === 'SHA-512' ? 128 : 64);
  block.set(key.length > block.length ? new Uint8Array(await subtle.digest(hash, Uint8Array.from(key))) : key);
  const ipad = block.map((byte) => byte ^ 0x36);
  const opad = block.map((byte) => byte ^ 0x5c);
  const innerInput = join(ipad, message);
  const inner = new Uint8Array(await subtle.digest(hash, innerInput));
  const outerInput = join(opad, inner);
  const mac = new Uint8Array(await subtle.digest(hash, outerInput));
  return Object.freeze({
    keyBlock: bytesToHex(block), ipad: bytesToHex(ipad), opad: bytesToHex(opad), innerInput: bytesToHex(innerInput),
    inner: bytesToHex(inner), outerInput: bytesToHex(outerInput), mac: bytesToHex(mac),
  });
}

/** @param {string} password @param {string} saltHex */
async function pbkdf2(password, saltHex) {
  const subtle = globalThis.crypto.subtle;
  const salt = hexToBytes(saltHex);
  const passwordBytes = utf8Bytes(password);
  const key = await subtle.importKey('raw', Uint8Array.from(passwordBytes), { name: 'HMAC', hash: 'SHA-512' }, false, ['sign']);
  const input = join(salt, Uint8Array.of(0, 0, 0, 1));
  const u1 = new Uint8Array(await subtle.sign('HMAC', key, input));
  const u2 = new Uint8Array(await subtle.sign('HMAC', key, u1));
  const block = xor(u1, u2);
  const derived = block.slice(0, RECIPE.dkLength);
  const header = new Uint8Array(13);
  const view = new DataView(header.buffer);
  header[0] = 1;
  view.setUint32(1, 2);
  view.setUint32(5, RECIPE.iterations);
  view.setUint32(9, salt.length);
  return Object.freeze({
    passwordBytes: bytesToHex(passwordBytes), salt: saltHex, input: bytesToHex(input), u1: bytesToHex(u1),
    u2: bytesToHex(u2), block: bytesToHex(block), derived: bytesToHex(derived),
    identityRecord: bytesToHex(join(header, salt, derived)),
  });
}

async function calculate() {
  const [primary, alternate, verified, wrong, rfc, resetOriginal, resetReplacement] = await Promise.all([
    pbkdf2(RECIPE.password, RECIPE.salt), pbkdf2(RECIPE.password, '101112131415161718191a1b1c1d1e1f'),
    pbkdf2(RECIPE.password, RECIPE.salt), pbkdf2('afterform-lesson', RECIPE.salt),
    hmacDetail('SHA-256', hexToBytes(RECIPE.hmacKey), utf8Bytes(RECIPE.hmacMessage)),
    pbkdf2(RESET_RECIPE.original.password, RESET_RECIPE.original.salt),
    pbkdf2(RESET_RECIPE.replacement.password, RESET_RECIPE.replacement.salt),
  ]);
  const [prf, resetPrf] = await Promise.all([
    hmacDetail('SHA-512', utf8Bytes(RECIPE.password), hexToBytes(primary.input)),
    hmacDetail('SHA-512', utf8Bytes(RESET_RECIPE.replacement.password), hexToBytes(resetReplacement.input)),
  ]);
  if (primary.derived !== RECIPE.pbkdf2Expected || rfc.mac !== RECIPE.hmacExpected || prf.mac !== primary.u1
    || resetOriginal.derived !== RESET_RECIPE.original.expected || resetReplacement.derived !== RESET_RECIPE.replacement.expected
    || resetPrf.mac !== resetReplacement.u1)
    throw new Error('Synthetic vector mismatch');
  const samples = await Promise.all(['classroom:A · nonce:1 · expiry:3600', 'classroom:B · nonce:1 · expiry:3600']
    .map((sample) => hmacDetail('SHA-256', hexToBytes(RECIPE.hmacKey), utf8Bytes(sample))));
  return Object.freeze({
    primary, alternate, verified, wrong, prf, rfc, resetOriginal, resetReplacement, resetPrf,
    bindings: Object.freeze(samples.map((sample) => sample.mac)),
    recoveryDigest: bytesToHex(sha256(hexToBytes(RECOVERY.exampleBytes))),
  });
}

/** @type {ReturnType<typeof calculate> | undefined} */
let pending;

/** @param {unknown} [recipe] */
export async function loadExamples(recipe = RECIPE) {
  if (!validRecipe(recipe)) throw new Error('Unsupported educational recipe');
  return pending ??= calculate();
}

export function traceExample() {
  const trace = sha256Trace(utf8Bytes(RECIPE.shaMessage));
  if (bytesToHex(trace.digest) !== RECIPE.shaExpected) throw new Error('Synthetic digest mismatch');
  return trace;
}
