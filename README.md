# AFTER/FORM Sanatçı Portalı

Trakya Üniversitesi Bilgisayar Mühendisliği bitirme projesi: **Kriptografik Özet (Hash) Fonksiyonlarının İncelenmesi**.

Kurgusal müzik şirketi AFTER/FORM için sanatçı portalı (hesap, demo yükleme, değerlendirme durumu, yönetim paneli) ve özet fonksiyonlarının iç yapısını tarayıcıda gösteren Hash Lab (SHA-256 adım adım, çığ etkisi, PBKDF2 maliyeti, MD5/SHA-1/SHA-2/SHA3-256 karşılaştırması). Statik frontend ve API sözleşmesini uygulayan Express geliştirme sunucusu (`dev-mock/`) çalışır. Hedef .NET backend'i planlanmıştır.

Mimari, sözleşme ve kurallar: [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md). Makinece okunur sözleşme: [`docs/openapi.yaml`](docs/openapi.yaml).

## Gereksinimler

- Node.js 22 veya üzeri (LTS)
- Güncel bir tarayıcı (Chrome, Edge, Firefox, Safari); Web Crypto ve yerel `<dialog>` kullanılır

## Komutlar

```powershell
npm install
npm run mock                     # http://localhost:3000 (web/ ve /api aynı origin)
npm test                         # birim, entegrasyon ve sözleşme uyum testleri
npm run check                    # JSDoc tip denetimi (tsc, checkJs)
npm run openapi                  # docs/openapi.yaml dosyasını dev-mock/openapi.mjs'den yeniden yazar
npm run e2e                      # Playwright ile tarayıcı testleri (kurulu Chrome'u kullanır)
node dev-mock/make-fixtures.mjs  # yükleme denemesi için örnek MP3 dosyaları -> dev-mock/.data/fixtures/
```

`npm run dev`, `npm run mock` ile aynıdır. Port doluysa: `$env:PORT=3001; npm run mock`.

## Klasörler

| Klasör | İçerik |
|--------|--------|
| `web/` | Yayına giden her şey: HTML, CSS, ES modülleri. Derleme adımı ve çalışma zamanı bağımlılığı yok. |
| `dev-mock/` | Sözleşmeyi uygulayan geliştirme sunucusu; ayrıntılar [`dev-mock/README.md`](dev-mock/README.md). Yayına girmez. |
| `tests/` | `unit/`, `integration/` (mock sunucuya gerçek HTTP; sözleşme uyumu dahil), `e2e/` (Playwright; mock'u 3200 portunda geçici veriyle kendisi açar). |
| `docs/` | Mimari ve `openapi.yaml`. |

Deneme hesapları ve parolaları `dev-mock/seed.json` dosyasındadır: iki sanatçı ve bir yönetici. Veriyi baştan almak için sunucu açıkken `POST /dev/reset` çağrılır ya da sunucu kapalıyken `dev-mock/.data/` silinir.

## API sözleşmesi

- 14 açık işlemin makinece okunur sözleşmesi [`docs/openapi.yaml`](docs/openapi.yaml), yetki ve HTTP davranışı kararları [`API_CONTRACT_DECISIONS.md`](docs/phases/phase-01/API_CONTRACT_DECISIONS.md) içindedir. YAML, `dev-mock/openapi.mjs` kaynağından `npm run openapi` ile yeniden üretilir.
- `tests/integration/contract.test.js` kaynak/çıktı eşitliğini, 14 işlemin yönlendirmesini ve örnek yanıtları denetler. Bağımsız [HTTP vakaları](tests/contract/phase-01-cases.json) ayrıştırma, rol, UTF-16, listeleme ve medya sınırlarını doğrular.

## Gerçek backend'e geçiş

Hedef ASP.NET Core 10, Identity, EF Core ve MySQL. Ayrıntılı eşleme ARCHITECTURE §13'tedir; frontend'de değişmesi gereken bir şey yoktur, çünkü hiçbir kod mock'a özel değildir ve API aynı origin'de `/api` altındadır.

1. **Statik dosyalar.** `web/` içeriği `wwwroot`'a kopyalanır; `UseDefaultFiles` ve `UseStaticFiles`. Bilinmeyen sayfa yolu `404.html` ile 404 döner, bilinmeyen `/api` yolu `{ "code": "not_found" }` ile 404.
2. **Uç noktalar.** `docs/openapi.yaml`'daki yollar, durum kodları ve şemalar birebir uygulanır. Hata gövdesi yalnızca `code`, gerekirse `fields` ve `retryAfterSeconds` taşır; frontend serbest metin göstermez, yalnızca `code`'u çevirir.
3. **Parola ve oturum.** Identity V3, PBKDF2-HMAC-SHA512 ve 220.000 yineleme. Etkin oturumun sunucu kaydı ve kimlik bilgisi sürümü her korumalı istekte doğrulanır. [Kimlik ve oturum kararları](docs/phases/phase-01/AUTH_SECURITY_DECISIONS.md)
4. **Kilit ve istek sınırı.** Normalize edilmiş e-posta başına beşinci hatada 15 dakika kilit. Girişte IP başına 10/dakika, parola sıfırlama isteğinde 5/15 dakika. Kayıtlı ve bilinmeyen adresler aynı sayaç politikasını kullanır.
5. **CSRF.** Canlı eğitim gereksinimi için oturuma bağlı HMAC-SHA256. İstemci `GET /api/csrf` ve `X-CSRF-TOKEN` kullanmaya devam eder. [Yöntem seçimi ve doğrulama](docs/phases/phase-01/AUTH_SECURITY_DECISIONS.md#csrf-and-genuine-hmac-sha256)
6. **Yükleme ve ses.** Yalnızca MP3, en fazla 100.000.000 bayt (multipart çerçevesine ayrıca yer tanıyan Kestrel istek sınırı ve dosya baytlarını sayan akış). Biçim uzantıdan ve dosya imzasından (ID3v2 ya da MPEG Layer III çerçeve başlığı) belirlenir; kayıtta tür `audio/mpeg`. SHA-256 akış okunurken `IncrementalHash` ile hesaplanır. Dosyalar `wwwroot` dışında (Docker volume) saklanır; ses uç noktası sahiplik ve tek aralık politikasını uygular ve `Cache-Control: private, no-store`, `X-Content-Type-Options: nosniff` gönderir. Başkasının kaydı her zaman 404'tür.
7. **Güvenlik başlıkları.** CSP ve diğer başlıklar `dev-mock/security.mjs` içindeki değerlerle aynı tutulur; yayında `Strict-Transport-Security` eklenir. `/api` yanıtları `Cache-Control: no-store`.
8. **Ayrılanlar.** `dev-mock/`, `/dev/*` yardımcıları, seed hesapları ve üretilen ses dosyaları yalnızca geliştirme içindir. Backend geldiğinde `npm test` frontend'in birim testleri ve mock'a karşı sözleşme testleri olarak kalır; backend'in kendi testleri `docs/openapi.yaml`'ı referans alır.

## Lisanslar

Yazı tipleri (Archivo, IBM Plex Mono) kendi sunucumuzdan verilir ve SIL Open Font License 1.1 ile dağıtılır; lisans metinleri `web/assets/fonts/*/OFL.txt` dosyalarındadır.

İkonlar Phosphor Icons setinden (regular ağırlık) bir kez kopyalanmıştır ve MIT lisanslıdır; lisans metni `web/assets/icons-LICENSE.txt` dosyasındadır.

Sitedeki sekiz fotoğraf Unsplash'te yayımlanmıştır ve Unsplash License ile ücretsiz kullanılır; her biri tek bir yerde durur. Ana sayfanın hero'sundaki dördü Gene Brutty, Varun Praveen, Bogomil Mihaylov ve Anya Rokenroll'un; Gönderilerim, Demo yükle, Güvenlik ve yönetim panelinin başındakiler Karsten Winegeart, Leo Wieling, Francisco Moreno ve Rob Wingate'in. Kırpılıp birkaç genişlikte yeniden kodlanmış hâlleri `web/assets/photos/` klasöründedir ve kendi sunucumuzdan verilir. Kaynakları ve lisans bağlantısı `web/assets/photos/LICENSE.txt` dosyasındadır.
