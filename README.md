# AFTER/FORM Sanatçı Portalı

Trakya Üniversitesi Bilgisayar Mühendisliği bitirme projesi **Kriptografik Özet (Hash) Fonksiyonlarının İncelenmesi**.

AFTER/FORM sanatçı hesabı, parola kurtarma, özel MP3 yükleme ve dinleme, dosya bütünlüğü karşılaştırması ve yönetici değerlendirmesi sunar. Güvenlik İnceleyicisi, altı senaryoda tarayıcı gözlemlerini, redakte sunucu olaylarını ve kurmaca eğitim örneklerini ayırır. Hash Lab, SHA-256 adımlarını, çığ etkisini, PBKDF2 maliyetini ve özet algoritmalarını gösterir. Arayüz Türkçe ve İngilizce kullanılabilir.

Bağımsız olarak onaylanan Faz 5, ASP.NET Core 10 ve MySQL 8.4 ile tek yazıcılı Local çalıştırmayı kapsar. Faz 6 ertelendi. Faz 7, üniversite sunumu için hazırlanmıştır ve bağımsız incelemeye tabidir. [Faz 5 kararı](docs/phases/phase-05/PHASE_5_DECISION.md) · [Sunum akışı](docs/phases/phase-07/PRESENTATION_RUNBOOK.md)

## Gerçek uygulamayı yerelde başlatma

Docker Desktop'ın Linux motoru, Docker Compose v2 ve güncel Chrome kullanın. Windows'ta kurulum adımları PowerShell 7 ile çalışır. MP3 örneklerini üretmek ve JavaScript testlerini çalıştırmak için Node.js 22 veya üzeri gerekir.

[Demo kurulumu](docs/phases/phase-07/DEMO_SETUP.md), ayrı bir Compose projesi için dört yeni gizli dosyayı oluşturmayı, boş port seçmeyi ve uygulama ile MySQL'in hazır olduğunu doğrulamayı gösterir. Belgedeki PowerShell adımlarıyla açılan adres, 5081 seçiliyse **http://127.0.0.1:5081** olur. Mevcut bir kurulumu yeniden başlatırken o kurulumun proje adını, portunu ve orijinal gizli dosya dizinini kullanın.

Sınıf sunumunda tek uygulama örneği bir özel medya birimine yazar. Çoklu sunucu, üretim HTTPS ve proxy kurulumu, dış e-posta, dağıtık hız sınırı, üretim izleme ve felaket kurtarma bu Local kapsamın dışındadır.

## Geliştirme ve doğrulama

~~~powershell
npm ci
npm test
npm run check
npm run openapi
~~~

Compose yapılandırması ve Dockerfile, kilitli .NET paketleriyle derleme, şema geçişi ve gerçek MySQL doğrulama profilini sağlar. `npm run mock` yalnızca Express sözleşme referansını açar. Akademik gösterim için Docker Compose üzerinden ASP.NET Core uygulamasını kullanın. [Mimari](docs/ARCHITECTURE.md) · [OpenAPI](docs/openapi.yaml) · [Test kanıtı ve komutlar](docs/phases/phase-07/FINAL_VALIDATION.md)

## Klasörler

| Klasör | İçerik |
|---|---|
| `web/` | HTML, CSS ve ES modülleri. ASP.NET Core aynı origin üzerinden sunar. |
| `src/Afterform.Web/` | ASP.NET Core uygulaması, Identity, EF Core ve şema geçişleri. |
| `dev-mock/` | Express sözleşme referansı. [Geliştirme sunucusu](dev-mock/README.md) |
| `tests/` | Node ve .NET testleri ile Chrome senaryoları. |
| `docs/` | Mimari, API sözleşmesi ve faz raporları. |

## Lisanslar

Yazı tipleri (Archivo, IBM Plex Mono) kendi sunucumuzdan verilir ve SIL Open Font License 1.1 ile dağıtılır; lisans metinleri `web/assets/fonts/*/OFL.txt` dosyalarındadır.

İkonlar Phosphor Icons setinden (regular ağırlık) bir kez kopyalanmıştır ve MIT lisanslıdır; lisans metni `web/assets/icons-LICENSE.txt` dosyasındadır.

Sitedeki sekiz fotoğraf Unsplash'te yayımlanmıştır ve Unsplash License ile ücretsiz kullanılır; her biri tek bir yerde durur. Ana sayfanın hero'sundaki dördü Gene Brutty, Varun Praveen, Bogomil Mihaylov ve Anya Rokenroll'un; Gönderilerim, Demo yükle, Güvenlik ve yönetim panelinin başındakiler Karsten Winegeart, Leo Wieling, Francisco Moreno ve Rob Wingate'in. Kırpılıp birkaç genişlikte yeniden kodlanmış hâlleri `web/assets/photos/` klasöründedir ve kendi sunucumuzdan verilir. Kaynakları ve lisans bağlantısı `web/assets/photos/LICENSE.txt` dosyasındadır.
