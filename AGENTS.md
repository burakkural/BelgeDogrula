# AGENTS.md — BelgeDoğrula

Bu dosya, **BelgeDoğrula** deposunda çalışacak geliştiriciler ve AI ajanlar için mimari rehber, komutlar ve kritik teknik kuralları içerir.

## 1. Proje Amacı ve Kapsamı
**BelgeDoğrula**, GİB (Gelir İdaresi Başkanlığı) UBL-TR 1.2.1 standartlarına uygun e-Belge (e-Fatura, e-Arşiv Fatura, e-İrsaliye, e-İrsaliye Yanıtı, Uygulama Yanıtı, CreditNote vb.) ve zarf (`.zip` / SBDH `.xml`) dosyalarını doğrulayan herkese açık (public) bir ASP.NET Core MVC web uygulamasıdır.

Temel ilkeler:
- **Sıfır Veri Saklama:** Yüklenen dosyalar ve zarftan çıkarılan belgeler yalnızca izole geçici klasörde işlenir, `TempWorkspace.Dispose()` ile istek sonunda anında silinir (özel XSLT render isteğinde ise bellek akışından doğrudan işlenip diske yazılmaz); kullanıcı belge içeriği loglanmaz ve veritabanı kullanılmaz.
- **Kapsam:** XSD şema doğrulama, XSLT 2.0/XPath 2.0 tabanlı GİB Şematron doğrulama, çevrimdışı XMLDSig + XAdES e-İmza/Mali Mühür analizi, zarf ayrıştırma ve istemci tarafında XML indirme, gömülü veya GİB varsayılan XSLT ile güvenli HTML önizleme ve özel XML + XSLT → HTML dönüştürücü.

## 2. Teknoloji Yığını ve Çözüm Yapısı
- **Hedef Çerçeve:** `.NET 11` (`net11.0` & `net11.0-windows`), ASP.NET Core MVC + WinForms (Web cross-platform: Windows IIS & Linux Kestrel/Docker uyumlu; Desktop: Windows).
- **Çözüm Dosyası:** `BelgeDogrula.slnx`
  - `BelgeDogrula.Core/` — Ortak sınıf kütüphanesi: doğrulama, zarf ayrıştırma, e-imza, XSLT/HTML önizleme servisleri, modeller, seçenekler ve tek kaynak `GibPackage/` varlıkları.
  - `BelgeDogrula.Web/` — Herkese açık ASP.NET Core MVC web uygulaması (`Controllers/HomeController.cs`, `Views/`, `wwwroot/js/validator.js`, `wwwroot/css/site.css`).
  - `BelgeDogrula.Desktop/` — Windows Forms masaüstü uygulaması (`MainForm.cs`, `ThemeManager.cs`, yerleşik `WebView2` HTML önizleme ve Windows sistem teması destekli Koyu/Açık mod).
  - `BelgeDogrula.Tests/` — xUnit birim ve entegrasyon testleri (`TestData/` altında GİB örnek XML'leri).
- **Şematron / XSLT 2.0 Motoru:** `SaxonHE12s9apiExtensions` (`12.10.1`, MPL-2.0, IKVM tabanlı — harici Java kurulumu gerektirmez) + `SchXslt 1.10.1` (`BelgeDogrula.Core/GibPackage/iso-schematron/`).
- **UI Tasarım Sistemi (`.agents/skills/ui-ux-pro-max/`):**
  - Web: `IBM Plex Sans` + `IBM Plex Mono` tipografi, `#1E3A5F` kurumsal palet token'ları (`site.css` `:root` & `[data-theme="dark"]`), tutarlı SVG ikonlar (yapısal emoji kullanılmaz), WCAG 2.2 `:focus-visible` halkaları, minimum `44px` tıklama hedefleri ve `prefers-reduced-motion` desteği.
  - Desktop (`BelgeDogrula.Desktop`): `ThemeManager` ile Windows `AppsUseLightTheme` uyumlu Açık/Koyu tema ve DWM koyu başlık çubuğu.
  - Her iki uygulama da iki çalışma modu sunar: **Belge Doğrula & Zarf Ayrıştır** ve **XML + XSLT HTML Önizleme**.

## 3. Sık Kullanılan Komutlar
```powershell
# Çözümü derle
dotnet build BelgeDogrula.slnx

# Tüm testleri çalıştır (birim + entegrasyon)
dotnet test BelgeDogrula.slnx --no-restore

# Web uygulamasını yerel olarak başlat
dotnet run --project BelgeDogrula.Web

# Masaüstü (WinForms) uygulamasını başlat
dotnet run --project BelgeDogrula.Desktop
```

## 4. Çekirdek Servisler (`BelgeDogrula.Core/Services/`) ve Web Endpoint'leri
- **`GibPackageManager`** (Singleton): `GibPackage/` altındaki XSD'leri ve `UBL-TR_Main_Schematron.xml` dosyasını derleyip bellekte önbelleğe alır. `FileSystemWatcher` (2 sn debounce) ile klasördeki güncellemeleri atomik olarak yeniden yükler.
- **`DocumentValidationOrchestrator`**: İstek başına `ITempWorkspaceFactory.CreateWorkspace()` açar, zarf ayrıştırmayı ve seçilen doğrulama/önizleme adımlarını koordine eder, `using` bloğu çıkışında geçici klasörü siler.
- **`EnvelopeExtractorService`**: `.zip` arşivlerini ve `StandardBusinessDocument` (SBDH) zarflarını ayrıştırır; üst zarf namespace bildirimlerini iç belgelere taşır.
- **`XmlSchemaValidationService`**: Kök namespace'e göre derlenmiş `XmlSchemaSet` ile XSD doğrulaması yapar; satır/sütun numaralarını toplar.
- **`SchematronValidationService`**: Saxon-HE ile SVRL çıktısı üretir ve konumları XML satır/sütun numarasına eşler.
- **`SignatureValidationService`**: `UblSignedXml` ile XMLDSig kriptografik doğrulama, XAdES `SigningTime` / `SigningCertificate` özeti ve çevrimdışı `X509Chain` (`RevocationMode = NoCheck`) analizi yapar.
- **`HtmlPreviewService`**: `PreviewResult(Html, XsltSource)` döner. Öncelikle `cac:AdditionalDocumentReference` içinde `<cbc:DocumentType>XSLT</cbc:DocumentType>` (ardından `DocumentTypeCode`, `.xslt`/`.xsl` dosya adı veya `mimeCode`) ile gömülü Base64 XSLT'yi çözer; yoksa `GibPackage/xslt/` altındaki statik GİB varsayılan XSLT şablonuna (`general.xslt`, `irsaliye.xslt`, `irsaliyeyaniti.xslt`, `appResponse.xslt`) düşer. `RenderCustomXslt(xmlContent, xsltContent)` ile kullanıcı tarafından verilen XML + XSLT ikilisini güvenli şekilde HTML'e dönüştürür; tüm HTML çıktılarından `<script>` ve `on*` niteliklerini temizler.
- **`TempWorkspaceService` & `OrphanTempCleanupService`**: İstek bazlı geçici çalışma alanı ve yetim klasörler için arka plan temizleyici (`BackgroundService`).
- **`HomeController` API Endpoint'leri:**
  - `POST /api/validate`: Zarf/XML doğrulama ve önizleme (`50 MB` limit, `"validate"` rate-limit, `[ValidateAntiForgeryToken]`).
  - `POST /api/render-xslt`: Özel `.xml` + `.xslt`/`.xsl` → HTML dönüştürücü (`50 MB` limit, `"validate"` rate-limit, `[ValidateAntiForgeryToken]`).
  - `GET /api/package-info`: Yüklü GİB paket meta bilgisini döner.

## 5. GİB Paket Güncelleme Kuralı
- Şema ve şematron dosyaları `BelgeDogrula.Core/GibPackage/` altında manuel yönetilir (admin/upload endpoint'i yoktur ve eklenmemelidir):
  - `GibPackage/xsd/maindoc/`, `common/`, `Envelope/`, `HRXML/`
  - `GibPackage/schematron/` (`UBL-TR_Main_Schematron.xml`, `UBL-TR_Common_Schematron.xml`, `UBL-TR_Codelist.xml`, `History.txt`)
  - `GibPackage/xslt/` (`general.xslt`, `irsaliye.xslt`, `irsaliyeyaniti.xslt`, `appResponse.xslt`, `ubl.css`)
- Güncel GİB dosyaları bu klasörlere kopyalandığında uygulama yeniden başlatmaya gerek kalmadan `FileSystemWatcher` ile yeniden yükler.

## 6. Kritik Teknik Kurallar ve Bilinen Tuzaklar (Pitfalls)
1. **XXE ve DTD Koruması:**
   - Kullanıcıdan gelen tüm XML ve XSLT okumalarında `DtdProcessing = DtdProcessing.Prohibit` ve `XmlResolver = null` **zorunludur** (`EnvelopeExtractorService.ParseSecureXml`, `XmlSchemaValidationService`, `SignatureValidationService`, `HtmlPreviewService.RenderCustomXslt`).
   - **İstisna:** Yalnızca sunucudaki güvenilir `GibPackage/xsd/` dosyaları yüklenirken `GibPackageManager.AddSchemaFile` içinde `DtdProcessing = DtdProcessing.Parse` ve `LocalXsdResolver` kullanılır; çünkü resmi `UBL-xmldsig-core-schema-2.1.xsd` dosyası içsel DTD (`<!ENTITY dsig ...>`) içerir.
2. **Zip-Bomb ve DoS Limitleri (`ValidationOptions`):**
   - Maksimum yükleme: `50 MB` (`MaxUploadSizeBytes`), açılmış toplam ZIP boyutu: `150 MB` (`MaxUncompressedZipBytes`), maksimum arşiv dosyası: `100` (`MaxZipEntries`).
   - ZIP çıkarmada her girdi için `Path.GetFullPath` ile path traversal kontrolü korunmalıdır.
   - `/api/validate` ve `/api/render-xslt` endpoint'lerinde IP bazlı Rate-Limiting (`"validate"`, dakikada 30 istek) ve `[ValidateAntiForgeryToken]` aktiftir.
3. **GİB Şematron & SchXslt 1.10.1 Detayları:**
   - `UBL-TR_Main_Schematron.xml` `queryBinding` belirtmediği için SchXslt derlemesinde `schxslt.compile.default-query-binding = 'xslt2'` parametresi verilmelidir.
   - `UBL-TR_Main_Schematron.xml` içinde `<let name="type" value="efatura"/>` tırnaksız yazılmıştır; `GibPackageManager.CompileSchematron()` bunu `value="'efatura'"` yapıp derlenen XSLT'de `<xsl:param>`'a çevirir (`SchematronValidationService` ise e-Arşiv için `earchive` geçer).
   - `Xslt30Transformer.applyTemplates(...)` öncesinde `transformer.setGlobalContextItem(inputNode)` çağrısı **zorunludur**; aksi halde `/sh:StandardBusinessDocument/...` kullanan global `<let>` değişkenleri `context item is absent` hatası verir.
   - SchXslt SVRL `location` özniteliğini Clark notation (`Q{namespace}LocalName[idx]`) ile üretir; `SchematronValidationService.StepRegex()` hem Clark notation hem `*:LocalName[namespace-uri()='...']` formatını desteklemelidir.
4. **XSLT HTML Önizleme Detayları (`HtmlPreviewService`):**
   - GİB'in `general.xslt` ve diğer XSLT 2.0 şablonları üst düzeyde `<xsl:variable name="XML" select="/"/>` tanımladığı için `TransformWithSaxon` içinde de `transformer.setGlobalContextItem(inputNode)` çağrısı **zorunludur**.
   - Base64'ten çözülen gömülü XSLT içeriklerinde UTF-8 BOM (`\uFEFF`) bulunabileceğinden `TrimStart('\uFEFF')` uygulanmalıdır.
5. **XAdES & `.NET SignedXml`:**
   - `SignatureValidationService` içindeki `UblSignedXml.GetIdElement` override'ı `xades:SignedProperties` üzerindeki `Id` özniteliğini çözmek için gereklidir; kaldırılmamalıdır.
6. **İstemci Önizleme & İndirme:**
   - HTML önizleme `<iframe sandbox="allow-same-origin">` içinde gösterilmelidir.
   - Zarftan çıkan XML'ler ve oluşturulan HTML çıktıları sunucuda saklanmaz; `validator.js` içindeki `Blob` indirme akışı korunmalıdır.
