# BelgeDoğrula

**BelgeDoğrula**, Gelir İdaresi Başkanlığı (GİB) **UBL-TR 1.2.1** standartlarına uygun e-Belge (`e-Fatura`, `e-Arşiv Fatura`, `e-İrsaliye`, `e-İrsaliye Yanıtı`, `Uygulama Yanıtı`, `CreditNote`) ve zarf (`.zip` / SBDH `.xml`) dosyalarını doğrulayan açık kaynaklı **.NET 11** Web (ASP.NET Core MVC) ve Masaüstü (Windows Forms) uygulamasıdır.

> **Sıfır Veri Saklama:** Yüklenen veya seçilen belgeler yalnızca izole geçici klasörde işlenir ve işlem tamamlandığı anda kalıcı olarak silinir. Veritabanı kullanılmaz, kullanıcı belge içerikleri kaydedilmez veya loglanmaz.

---

## Özellikler

- **XSD Şema Doğrulama:** Tüm UBL-TR 1.2.1 ana belge ve SBDH zarf şemalarına karşı satır/sütun numaralı yapısal doğrulama.
- **GİB Şematron Doğrulama (XSLT 2.0 / XPath 2.0):** Harici Java kurulumu gerektirmeyen saf .NET içindeki `SaxonHE12s9apiExtensions` (IKVM) + `SchXslt 1.10.1` motoru ile iş kuralı denetimi ve SVRL konumlarının XML satır numarasına eşlenmesi.
- **Çevrimdışı e-İmza / Mali Mühür Analizi:** XMLDSig kriptografik bütünlük kontrolü, XAdES `SigningTime` & `SigningCertificate` özet doğrulaması, sertifika sahibi/VKN/geçerlilik tarihleri ve çevrimdışı `X509Chain` analizi.
- **Zarf Ayrıştırma (`.zip` & SBDH `.xml`):** Zarf içindeki belgeleri otomatik çıkarma, tek tek doğrulama ve ayrıştırılan XML dosyalarını tekil veya toplu olarak indirme/kaydetme.
- **Güvenli HTML Önizleme:** Belge içindeki `<cbc:DocumentType>XSLT</cbc:DocumentType>` gömülü Base64 XSLT şablonuyla veya yoksa `GibPackage/xslt/` altındaki statik GİB varsayılan XSLT şablonlarıyla (`general.xslt`, `irsaliye.xslt`, `irsaliyeyaniti.xslt`, `appResponse.xslt`) HTML önizleme (`<script>` ve `on*` olay nitelikleri temizlenir).
- **XML + XSLT → HTML Dönüştürücü:** Herhangi bir `.xml` belgesini kendi `.xslt` / `.xsl` şablonunuzla HTML'e dönüştürme, indirme ve yazdırma.
- **Web & Masaüstü Deneyimi:** Her iki uygulamada da tarayıcı/Windows sistem temasını (`prefers-color-scheme: dark` / `AppsUseLightTheme`) varsayılan olarak algılayan **Açık / Koyu Tema** desteği.
- **Güvenlik Korumaları:** Tüm kullanıcı XML/XSLT okumalarında XXE/DTD engelleme (`DtdProcessing.Prohibit`), Zip-Bomb limitleri (`50 MB` yükleme, `150 MB` açılmış boyut, `100` dosya), path traversal kontrolü, IP bazlı rate-limiting ve CSRF koruması.

---

## Çözüm Yapısı

```text
BelgeDogrula.slnx
├── BelgeDogrula.Core/       # Ortak çekirdek servisler, modeller, seçenekler ve GibPackage varlıkları
├── BelgeDogrula.Web/        # ASP.NET Core MVC web uygulaması (Windows IIS / Linux Kestrel uyumlu)
├── BelgeDogrula.Desktop/    # Windows Forms masaüstü uygulaması (WebView2 + Windows tema uyumu)
└── BelgeDogrula.Tests/      # xUnit birim ve entegrasyon testleri (TestData/ GİB örnekleri)
```

---

## Gereksinimler

- [.NET 11 SDK](https://dotnet.microsoft.com/) (`11.0.100` veya üzeri)
- Masaüstü uygulaması (`BelgeDogrula.Desktop`) için Windows ve [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) (güncel Windows 10/11 sistemlerde yerleşik olarak bulunur).

---

## Kurulum ve Çalıştırma

Depoyu klonlayın ve çözüm dizinine geçin:

```powershell
git clone https://github.com/burakkural/BelgeDogrula.git
cd BelgeDogrula
```

Çözümü derleyin ve tüm testleri çalıştırın:

```powershell
dotnet build BelgeDogrula.slnx
dotnet test BelgeDogrula.slnx --no-restore
```

### Web Uygulamasını Başlatma

```powershell
dotnet run --project BelgeDogrula.Web
```

### Masaüstü Uygulamasını Başlatma (Windows)

```powershell
dotnet run --project BelgeDogrula.Desktop
```

---

## Web API Uç Noktaları

| Yöntem | Yol | Açıklama |
|---|---|---|
| `GET` | `/` | Ana doğrulama ve XML + XSLT önizleme arayüzü |
| `GET` | `/api/package-info` | Yüklü GİB şema sayısı ve şematron güncelleme bilgisini döner |
| `POST` | `/api/validate` | `.xml` veya `.zip` zarf doğrulama ve ayrıştırma (CSRF + Rate-Limit + 50 MB limit) |
| `POST` | `/api/render-xslt` | Özel `.xml` + `.xslt`/`.xsl` ikilisini HTML'e dönüştürür (CSRF + Rate-Limit + 50 MB limit) |

---

## GİB Şema ve Şematron Paketini Güncelleme

GİB tarafından yeni bir `UBL-TR` veya `e-Fatura` paketi yayımlandığında ilgili dosyaları doğrudan aşağıdaki klasörlere kopyalayabilirsiniz:

- `BelgeDogrula.Core/GibPackage/xsd/` (`maindoc/`, `common/`, `Envelope/`, `HRXML/`)
- `BelgeDogrula.Core/GibPackage/schematron/` (`UBL-TR_Main_Schematron.xml`, `UBL-TR_Common_Schematron.xml`, `UBL-TR_Codelist.xml`)
- `BelgeDogrula.Core/GibPackage/xslt/` (`general.xslt`, `irsaliye.xslt`, `irsaliyeyaniti.xslt`, `appResponse.xslt`, `ubl.css`)

Uygulama `FileSystemWatcher` ile klasördeki değişiklikleri otomatik olarak algılayıp yeniden yükler (yeniden başlatmaya gerek kalmaz).
