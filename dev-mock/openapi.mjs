import { writeFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';
import {
  FIELD_LIMITS,
  GENRES,
  PAGINATION,
  PASSWORD_RULES,
  SORT_ORDERS,
  STATUSES,
  UPLOAD_RULES,
} from '../web/js/core/config.js';
import { MAX_PAGE } from './routes/common.mjs';
import { CSRF_HEADER, SESSION_COOKIE } from './security.mjs';

// ARCHITECTURE §7 as OpenAPI 3.1. This module is the source of docs/openapi.yaml, which
// `npm run openapi` rewrites from it; limits and enums come from the same config the frontend
// and the mock use. The contract test checks the file, the routes and the responses against it.

const OUTPUT = new URL('../docs/openapi.yaml', import.meta.url);
const ROLES = ['artist', 'admin'];
const FIELD_CODES = ['required', 'too_short', 'too_long', 'invalid_format', 'invalid_value'];

const ref = (name) => ({ $ref: `#/components/schemas/${name}` });
const json = (schema) => ({ 'application/json': { schema } });
const text = ({ min, max }, { trim = false, type = 'string' } = {}) => ({
  type,
  'x-afterform-length': { unit: 'utf16-code-unit', min, max, trim },
});
const PASSWORD_LENGTH = text({ min: PASSWORD_RULES.minLength, max: PASSWORD_RULES.maxLength });
const EMAIL_INPUT = {
  ...text(FIELD_LIMITS.email, { trim: true }),
  description: 'Posta adresi: kırpıldıktan sonra boşluk içermeyen yerel kısım, @ ve noktalı alan adı.',
};

const MEDIA_HEADERS = {
  'Accept-Ranges': { schema: { const: 'bytes' } },
  'Cache-Control': { schema: { const: 'private, no-store' } },
  'X-Content-Type-Options': { schema: { const: 'nosniff' } },
};
const CONTENT_RANGE = { schema: { type: 'string' } };
const BINARY = { schema: { type: 'string', format: 'binary' } };
const AUDIO = { 'audio/mpeg': BINARY, 'application/octet-stream': BINARY };
const INVALID_PAYLOAD = 'Bozuk JSON veya işlenemeyen gövde; alan hataları varsa fields içinde.';

/**
 * An error response whose body may carry only the listed codes.
 * @param {string} description
 * @param {string[]} codes
 * @param {{ retryAfter?: boolean }} [options]
 */
function error(description, codes, { retryAfter = false } = {}) {
  return {
    description,
    ...(retryAfter && {
      headers: {
        'Retry-After': { description: 'Beklenecek süre, saniye.', schema: { type: 'integer', minimum: 1 } },
      },
    }),
    content: json({ allOf: [ref('ErrorBody'), { properties: { code: { enum: codes } } }] }),
  };
}

const UNAUTHENTICATED = error('Oturum yok veya süresi doldu.', ['auth.unauthenticated']);
const FORBIDDEN = error('Rol yetersiz.', ['auth.forbidden']);
const DEMO_NOT_FOUND = error('Kayıt yok ya da başkasına ait; ikisi aynı yanıtı alır.', ['demo.not_found']);
const SIGNED_IN = [{ session: [] }];

/**
 * POST, PATCH and DELETE carry the CSRF token; without a valid one the request is refused with
 * 400 csrf.invalid before anything else is read.
 * @param {Record<string, any>} operation
 */
function unsafe(operation) {
  const existing = operation.responses['400'];
  const codes = existing ? existing.content['application/json'].schema.allOf[1].properties.code.enum : [];
  return {
    ...operation,
    parameters: [{ $ref: '#/components/parameters/CsrfToken' }, ...(operation.parameters ?? [])],
    responses: {
      ...operation.responses,
      400: error(
        existing ? `${existing.description} Belirteç yok veya eskiyse csrf.invalid.` : 'CSRF belirteci yok veya eski.',
        [...codes, 'csrf.invalid'],
      ),
    },
  };
}

const demoProperties = {
  id: { type: 'string', description: 'Frontend için opak.' },
  title: text(FIELD_LIMITS.title),
  genre: ref('Genre'),
  note: text(FIELD_LIMITS.note),
  status: ref('Status'),
  statusNote: text(FIELD_LIMITS.statusNote, { type: ['string', 'null'] }),
  createdAt: { type: 'string', format: 'date-time' },
  updatedAt: { type: 'string', format: 'date-time' },
  file: ref('DemoFile'),
};

/** @param {string} item */
const page = (item) => ({
  type: 'object',
  additionalProperties: false,
  required: ['items', 'total', 'page', 'pageSize'],
  properties: {
    items: { type: 'array', items: ref(item) },
    total: { type: 'integer', minimum: 0 },
    page: { type: 'integer', minimum: 1, maximum: MAX_PAGE },
    pageSize: { type: 'integer', minimum: 1, maximum: PAGINATION.maxPageSize },
  },
});

const LIST_PARAMETERS = [
  { name: 'status', in: 'query', schema: ref('Status') },
  { name: 'sort', in: 'query', schema: ref('SortOrder'), description: 'Varsayılan `newest`.' },
  { name: 'page', in: 'query', schema: { type: 'integer', minimum: 1, maximum: MAX_PAGE, default: 1 } },
  {
    name: 'pageSize',
    in: 'query',
    schema: { type: 'integer', minimum: 1, maximum: PAGINATION.maxPageSize, default: PAGINATION.defaultPageSize },
  },
];
const ID = { name: 'id', in: 'path', required: true, schema: { type: 'string' } };

export const OPENAPI = {
  openapi: '3.1.0',
  info: {
    title: 'AFTER/FORM Sanatçı Portalı API',
    version: '0.1.0',
    description:
      'docs/ARCHITECTURE.md §7. JSON UTF-8, alan adları camelCase, tarihler ISO-8601 UTC. Hata gövdesi yalnızca `code` (ve gerekirse `fields`, `retryAfterSeconds`) taşır; serbest metin yoktur. Bilinmeyen `/api` yolu 404 `not_found`, sunucu hatası 5xx `server.error` döner. Tüm yanıtlar `no-store` taşır; ses yanıtı `private, no-store`. Sözleşme kararları: docs/phases/phase-01/API_CONTRACT_DECISIONS.md.',
  },
  servers: [{ url: '/api', description: 'Uygulamayla aynı origin.' }],
  tags: [
    { name: 'auth', description: 'Oturum, kayıt ve parola.' },
    { name: 'demos', description: 'Sanatçının kendi demoları.' },
    { name: 'admin', description: 'Yönetici: tüm demolar ve değerlendirme.' },
  ],
  'x-afterform-method-policy': {
    head: 'Yalnızca GET olan yollar. Aynı yetki ve durum kodu, gövde yok. Ses HEAD isteğinde Range yok sayılır.',
    options: 'API altında 404 not_found. CORS ve ön istek desteği yok.',
    listQuery: 'Bilinen bir parametre yinelenirse 400. Tek boş değer yok sayılır. page/pageSize bir ila altı ASCII rakamdır.',
  },
  paths: {
    '/csrf': {
      get: {
        tags: ['auth'],
        operationId: 'getCsrfToken',
        summary: 'CSRF belirteci (ve ona bağlı çerez)',
        security: [],
        responses: { 200: { description: 'Belirteç.', content: json(ref('CsrfToken')) } },
      },
    },
    '/me': {
      get: {
        tags: ['auth'],
        operationId: 'getMe',
        summary: 'Oturumdaki kullanıcı',
        security: SIGNED_IN,
        responses: { 200: { description: 'Kullanıcı.', content: json(ref('User')) }, 401: UNAUTHENTICATED },
      },
    },
    '/auth/register': {
      post: unsafe({
        tags: ['auth'],
        operationId: 'register',
        summary: 'Sanatçı hesabı aç',
        security: [],
        requestBody: { required: true, content: json(ref('RegisterRequest')) },
        responses: {
          201: { description: 'Hesap açıldı; otomatik giriş yapılmaz.', content: json({ type: 'object', maxProperties: 0 }) },
          400: error(INVALID_PAYLOAD, ['validation.failed']),
          409: error('Normalize edilmiş e-posta kullanımda.', ['auth.email_taken']),
        },
      }),
    },
    '/auth/login': {
      post: unsafe({
        tags: ['auth'],
        operationId: 'login',
        summary: 'Giriş; oturum çerezi yenilenir, CSRF belirteci geçersizleşir',
        security: [],
        requestBody: { required: true, content: json(ref('LoginRequest')) },
        responses: {
          200: { description: 'Giriş yapıldı.', content: json(ref('LoginResponse')) },
          400: error(INVALID_PAYLOAD, ['validation.failed']),
          401: error('E-posta veya parola hatalı; hangisi olduğu söylenmez.', ['auth.invalid_credentials']),
          429: error(
            'Aynı e-posta için 5. başarısız denemeden sonra 15 dakika bekleme (e-posta kayıtlı olmasa da) ya da IP başına dakikada 10 istek sınırı.',
            ['auth.too_many_attempts'],
            { retryAfter: true },
          ),
        },
      }),
    },
    '/auth/logout': {
      post: unsafe({
        tags: ['auth'],
        operationId: 'logout',
        summary: 'Çıkış; CSRF belirteci geçersizleşir',
        security: [],
        description: 'Gövde gerekmez. JSON gönderilirse ayrıştırılır ve nesne alanları kullanılmaz.',
        responses: {
          204: { description: 'Oturum kapandı (yoksa da).' },
          400: error(INVALID_PAYLOAD, ['validation.failed']),
        },
      }),
    },
    '/auth/forgot-password': {
      post: unsafe({
        tags: ['auth'],
        operationId: 'forgotPassword',
        summary: 'Parola sıfırlama bağlantısı iste',
        security: [],
        requestBody: { required: true, content: json(ref('ForgotPasswordRequest')) },
        responses: {
          202: { description: 'Geçerli biçimdeki e-posta kayıtlı olsun olmasın aynı boş yanıt.' },
          400: error(INVALID_PAYLOAD, ['validation.failed']),
          429: error('IP başına 15 dakikada 5 istek sınırı.', ['rate.limited'], { retryAfter: true }),
        },
      }),
    },
    '/auth/reset-password': {
      post: unsafe({
        tags: ['auth'],
        operationId: 'resetPassword',
        summary: 'Bağlantıdaki belirteçle yeni parola belirle',
        security: [],
        requestBody: { required: true, content: json(ref('ResetPasswordRequest')) },
        responses: {
          204: { description: 'Parola değişti; kullanıcının açık oturumları kapandı.' },
          400: error('Bozuk JSON, geçersiz veya süresi dolmuş belirteç ya da geçersiz yeni parola.', [
            'auth.reset_token_invalid',
            'validation.failed',
          ]),
        },
      }),
    },
    '/demos': {
      get: {
        tags: ['demos'],
        operationId: 'listDemos',
        summary: 'Sanatçının kendi demoları',
        'x-afterform-roles': ['artist'],
        security: SIGNED_IN,
        parameters: LIST_PARAMETERS,
        responses: {
          200: { description: 'Bir sayfa demo.', content: json(ref('DemoPage')) },
          400: error('Geçersiz süzgeç, sıralama veya sayfa değeri.', ['validation.failed']),
          401: UNAUTHENTICATED,
          403: FORBIDDEN,
        },
      },
      post: unsafe({
        tags: ['demos'],
        operationId: 'uploadDemo',
        summary: 'Demo yükle',
        'x-afterform-roles': ['artist'],
        description: `Yalnızca MP3, en fazla ${UPLOAD_RULES.maxBytes} bayt. Biçimi uzantı (\`.mp3\`) ve dosyanın ilk baytları (ID3v2 etiketi ya da MPEG Layer III çerçeve başlığı) belirler; istemcinin bildirdiği tür belirleyici değildir. Alan hataları biçimden önce denetlenir. SHA-256 özeti dosya okunurken hesaplanır.`,
        security: SIGNED_IN,
        requestBody: { required: true, content: { 'multipart/form-data': { schema: ref('DemoUpload') } } },
        responses: {
          201: {
            description: 'Kayıt oluştu.',
            headers: {
              'X-AF-Operation-Id': { 'x-afterform-optional': true, description: 'Optional .NET upload projection locator.',
                schema: { type: 'string', pattern: '^[A-Za-z0-9_-]{21}[AQgw]$' } },
              Location: { description: '`/api/demos/{id}`', schema: { type: 'string' } } },
            content: json(ref('Demo')),
          },
          400: error(INVALID_PAYLOAD, ['validation.failed']),
          401: UNAUTHENTICATED,
          403: FORBIDDEN,
          413: error('Dosya sınırdan büyük; okuma sırasında kesilir.', ['upload.too_large']),
          415: error('Dosya MP3 değil.', ['upload.unsupported_type']),
        },
      }),
    },
    '/demos/{id}': {
      get: {
        tags: ['demos'],
        operationId: 'getDemo',
        summary: 'Tek demo (sahibi ya da yönetici)',
        'x-afterform-roles': ['artist', 'admin'],
        'x-afterform-ownership': 'artist-owner-or-admin',
        security: SIGNED_IN,
        parameters: [ID],
        responses: { 200: { description: 'Demo.', content: json(ref('Demo')) }, 401: UNAUTHENTICATED, 404: DEMO_NOT_FOUND },
      },
    },
    '/demos/{id}/audio': {
      get: {
        tags: ['demos'],
        operationId: 'getDemoAudio',
        summary: 'Ses dosyası; `Range` desteklenir',
        description: 'Sahibine ve yöneticiye açık. Birim adı büyük/küçük harf duyarsızdır. Tek bytes aralığı desteklenir. Çoklu/bozuk aralık veya If-Range başlığı tam yanıt verir.',
        'x-afterform-roles': ['artist', 'admin'],
        'x-afterform-ownership': 'artist-owner-or-admin',
        security: SIGNED_IN,
        parameters: [ID, { name: 'Range', in: 'header', schema: { type: 'string' }, example: 'bytes=0-1023' }],
        responses: {
          200: { description: 'Dosyanın tamamı.', headers: MEDIA_HEADERS, content: AUDIO },
          206: {
            description: 'İstenen aralık.',
            headers: { ...MEDIA_HEADERS, 'Content-Range': CONTENT_RANGE },
            content: AUDIO,
          },
          401: UNAUTHENTICATED,
          404: DEMO_NOT_FOUND,
          416: { description: 'Aralık karşılanamıyor. Gövde yok.', headers: { ...MEDIA_HEADERS, 'Content-Range': CONTENT_RANGE } },
        },
      },
    },
    '/inspector/traces/{id}': {
      get: {
        operationId: 'getUploadTrace',
        'x-afterform-runtime': 'aspnetcore',
        tags: ['inspector'], security: SIGNED_IN,
        summary: 'Read an upload projection from its issuing artist session',
        parameters: [{ in: 'path', name: 'id', required: true, schema: { type: 'string' } }],
        responses: {
          200: { description: 'Private, no-store. Ordered server events.', content: json({
            type: 'object', additionalProperties: false, required: ['schemaVersion', 'events'],
            properties: {
              schemaVersion: { const: 1 },
              events: { type: 'array', minItems: 4, maxItems: 4, items: {
                type: 'object', additionalProperties: false,
                required: ['schemaVersion', 'operation', 'operationId', 'source', 'sequence', 'state', 'stage'],
                properties: {
                  schemaVersion: { const: 1 }, operation: { const: 'upload' }, source: { const: 'server' },
                  operationId: { type: 'string', pattern: '^[A-Za-z0-9_-]{21}[AQgw]$' },
                  sequence: { type: 'integer', minimum: 0, maximum: 3 },
                  stage: { enum: ['stream_started', 'stream_completed', 'sha256_finalized', 'metadata_committed'] },
                  state: { enum: ['started', 'completed'] },
                  metrics: { type: 'object', additionalProperties: false, required: ['fileBytes'],
                    properties: { fileBytes: { type: 'integer', minimum: 1, maximum: 100000000 } } },
                },
              } },
            },
          }) },
          401: UNAUTHENTICATED,
          404: error('Trace unavailable.', ['not_found']),
        },
      },
    },
    '/admin/demos': {
      get: {
        tags: ['admin'],
        operationId: 'listAllDemos',
        summary: 'Tüm demolar, sanatçısıyla',
        'x-afterform-roles': ['admin'],
        security: SIGNED_IN,
        parameters: [...LIST_PARAMETERS, { name: 'q', in: 'query', schema: { type: 'string' }, description: 'Parça veya sanatçı adında; büyük/küçük harf ve aksan duyarsız.' }],
        responses: {
          200: { description: 'Bir sayfa demo.', content: json(ref('AdminDemoPage')) },
          400: error('Geçersiz süzgeç, sıralama veya sayfa değeri.', ['validation.failed']),
          401: UNAUTHENTICATED,
          403: FORBIDDEN,
        },
      },
    },
    '/admin/demos/{id}': {
      get: {
        tags: ['admin'],
        operationId: 'getAnyDemo',
        summary: 'Tek demo, sanatçısıyla',
        'x-afterform-roles': ['admin'],
        security: SIGNED_IN,
        parameters: [ID],
        responses: {
          200: { description: 'Demo.', content: json(ref('AdminDemo')) },
          401: UNAUTHENTICATED,
          403: FORBIDDEN,
          404: DEMO_NOT_FOUND,
        },
      },
    },
    '/admin/demos/{id}/status': {
      patch: unsafe({
        tags: ['admin'],
        operationId: 'changeDemoStatus',
        summary: 'Değerlendirme durumunu değiştir',
        'x-afterform-roles': ['admin'],
        description: '`statusNote` gönderilmezse veya boşsa `null` olur; önceki not yeni duruma taşınmaz.',
        security: SIGNED_IN,
        parameters: [ID],
        requestBody: { required: true, content: json(ref('StatusChange')) },
        responses: {
          200: { description: 'Güncel kayıt.', content: json(ref('AdminDemo')) },
          400: error(INVALID_PAYLOAD, ['validation.failed']),
          401: UNAUTHENTICATED,
          403: FORBIDDEN,
          404: DEMO_NOT_FOUND,
        },
      }),
    },
  },
  components: {
    securitySchemes: {
      session: {
        type: 'apiKey',
        in: 'cookie',
        name: SESSION_COOKIE,
        description: '`HttpOnly`, `SameSite=Lax` (HTTPS’te `Secure`) oturum çerezi. Adı sunucuya bağlıdır; frontend çerezi hiç okumaz.',
      },
    },
    parameters: {
      CsrfToken: {
        name: CSRF_HEADER,
        in: 'header',
        required: true,
        description: '`GET /api/csrf` ile alınan belirteç; giriş ve çıkışta geçersizleşir.',
        schema: { type: 'string' },
      },
    },
    schemas: {
      Status: { type: 'string', enum: [...STATUSES] },
      Genre: { type: 'string', enum: [...GENRES] },
      SortOrder: { type: 'string', enum: [...SORT_ORDERS] },
      Role: { type: 'string', enum: ROLES },
      FieldErrorCode: { type: 'string', enum: FIELD_CODES },
      ErrorBody: {
        type: 'object',
        additionalProperties: false,
        required: ['code'],
        properties: {
          code: { type: 'string' },
          fields: {
            type: 'object',
            additionalProperties: { type: 'array', minItems: 1, items: ref('FieldErrorCode') },
          },
          retryAfterSeconds: { type: 'integer', minimum: 1 },
        },
      },
      CsrfToken: {
        type: 'object',
        additionalProperties: false,
        required: ['token'],
        properties: { token: { type: 'string', minLength: 1 } },
      },
      User: {
        type: 'object',
        additionalProperties: false,
        required: ['id', 'email', 'displayName', 'role'],
        properties: {
          id: { type: 'string' },
          email: { type: 'string' },
          displayName: text(FIELD_LIMITS.displayName),
          role: ref('Role'),
        },
      },
      LoginResponse: {
        type: 'object',
        additionalProperties: false,
        required: ['user'],
        properties: { user: ref('User') },
      },
      DemoFile: {
        type: 'object',
        additionalProperties: false,
        required: ['originalName', 'sizeBytes', 'contentType', 'sha256'],
        properties: {
          originalName: { ...text({ min: 1, max: 255 }), description: 'Yalnızca metin olarak gösterilir.' },
          sizeBytes: { type: 'integer', minimum: 1 },
          contentType: { type: 'string' },
          sha256: { type: 'string', pattern: '^[0-9a-f]{64}$' },
        },
      },
      Demo: {
        type: 'object',
        additionalProperties: false,
        required: Object.keys(demoProperties),
        properties: demoProperties,
      },
      AdminDemo: {
        type: 'object',
        additionalProperties: false,
        required: [...Object.keys(demoProperties), 'artist'],
        properties: {
          ...demoProperties,
          artist: {
            type: 'object',
            additionalProperties: false,
            required: ['id', 'displayName'],
            properties: { id: { type: 'string' }, displayName: text(FIELD_LIMITS.displayName) },
          },
        },
      },
      DemoPage: page('Demo'),
      AdminDemoPage: page('AdminDemo'),
      RegisterRequest: {
        type: 'object',
        required: ['displayName', 'email', 'password'],
        properties: {
          displayName: text(FIELD_LIMITS.displayName, { trim: true }),
          email: EMAIL_INPUT,
          password: PASSWORD_LENGTH,
        },
      },
      LoginRequest: {
        type: 'object',
        required: ['email', 'password'],
        properties: { email: { type: 'string' }, password: { type: 'string' } },
      },
      ForgotPasswordRequest: {
        type: 'object',
        required: ['email'],
        properties: { email: EMAIL_INPUT },
      },
      ResetPasswordRequest: {
        type: 'object',
        required: ['email', 'token', 'newPassword'],
        properties: {
          email: { type: 'string' },
          token: { type: 'string' },
          newPassword: PASSWORD_LENGTH,
        },
      },
      StatusChange: {
        type: 'object',
        required: ['status'],
        properties: {
          status: ref('Status'),
          statusNote: text(FIELD_LIMITS.statusNote, { trim: true, type: ['string', 'null'] }),
        },
      },
      DemoUpload: {
        type: 'object',
        required: ['title', 'genre', 'file'],
        properties: {
          title: text(FIELD_LIMITS.title, { trim: true }),
          genre: ref('Genre'),
          note: text(FIELD_LIMITS.note, { trim: true }),
          file: { type: 'string', format: 'binary', description: 'MP3' },
        },
      },
    },
  },
};

const HEADER = '# Kaynak: dev-mock/openapi.mjs. Değişiklik orada yapılır; bu dosyayı `npm run openapi` yeniden yazar.\n';

/** The text of docs/openapi.yaml. */
export function openapiYaml() {
  return HEADER + toYaml(OPENAPI);
}

// A small YAML writer for plain data: block mappings, block sequences of mappings, flow
// sequences of scalars. Anything that is not a bare word is written as a JSON string, which
// is also a valid YAML double-quoted scalar.
const BARE = /^[A-Za-z][A-Za-z0-9_.\/-]*$/;
const KEYWORDS = new Set(['true', 'false', 'null', 'yes', 'no', 'on', 'off', 'y', 'n', '~']);

function scalar(value) {
  if (value === null) return 'null';
  if (typeof value === 'number' || typeof value === 'boolean') return String(value);
  return BARE.test(value) && !KEYWORDS.has(value.toLowerCase()) ? value : JSON.stringify(value);
}

const isScalar = (value) => value === null || typeof value !== 'object';

function lines(value, indent) {
  const pad = ' '.repeat(indent);
  if (Array.isArray(value)) {
    return value.flatMap((item) => {
      if (isScalar(item)) return [`${pad}- ${scalar(item)}`];
      if (Array.isArray(item) || Object.keys(item).length === 0) throw new TypeError('Unsupported sequence item.');
      const body = lines(item, indent + 2);
      body[0] = `${pad}- ${body[0].slice(indent + 2)}`;
      return body;
    });
  }
  return Object.entries(value).flatMap(([key, item]) => {
    const name = scalar(key);
    if (isScalar(item)) return [`${pad}${name}: ${scalar(item)}`];
    if (Array.isArray(item)) {
      if (item.length === 0) return [`${pad}${name}: []`];
      if (item.every(isScalar)) return [`${pad}${name}: [${item.map(scalar).join(', ')}]`];
      return [`${pad}${name}:`, ...lines(item, indent + 2)];
    }
    if (Object.keys(item).length === 0) return [`${pad}${name}: {}`];
    return [`${pad}${name}:`, ...lines(item, indent + 2)];
  });
}

export function toYaml(value) {
  return `${lines(value, 0).join('\n')}\n`;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  writeFileSync(OUTPUT, openapiYaml());
  console.log('docs/openapi.yaml');
}
