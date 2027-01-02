# Yapay Zekâ Kullanım Günlüğü

Bu projede yapay zekâ araçlarını kullanmanız serbesttir. Bu dosya, onları
**nasıl** kullandığınızı gösterir: ne istediniz, ne aldınız, neyi kabul
ettiniz, neyi düzelttiniz ya da reddettiniz ve doğru olduğundan nasıl emin
oldunuz.

İyi bir kayıt kısa ve dürüsttür. "Hepsini yapay zekâ yazdı, çalıştı" bir
kayıt değildir; "testim kırıldı, nedeni şuydu, şöyle düzelttim" bir
kayıttır. **Reddettiğiniz ya da düzelttiğiniz öneriler, kabul ettiklerinizden
daha değerlidir.**

Her önemli adımda (yeni bir servis, bir hata, bir tasarım kararı) tabloya
bir satır ekleyin. Commit'lerinizle aynı gün yazın; sonradan hatırlamak zordur.

| Tarih | Araç | Ne istedim | Ne aldım | Ne yaptım: kabul / düzelttim / reddettim, neden | Nasıl doğruladım |
| ----- | ---- | ---------- | -------- | ----------------------------------------------- | ---------------- |
| 24.12 | Yapay zekâ asistanı | `OyunEkleAsync`, `DurumGuncelleAsync` ve `PuanlaAsync` için sınır ve geçersiz girdi testleri önerisi | Boşluklu girişler, çift kayıt, katalogda olmayan oyun, negatif/sınır puan ve farklı durumlara yönelik xUnit testleri | Kabul ettim; var olan `IncelemeServisTestleri` yapısına ve sahte bellek deposuna uyarladım | `dotnet test` ile tüm testlerin geçtiğini doğruladım |
| 31.12 | Antigravity | `appsettings.json` eşik kuralı (`MinimumInceleme`), olay bildirimi, günlükleme ve DI bağlantısını kurma | `PuanlamaAyarlari`, `OyunSiralamayaGirdi` olayı, `IOptions`/`ILogger` enjeksiyonu ve `BellekDepo<T>` ortak test sınıfı | Kabul ettim; olayın eşik geçildikten sonra her yeni puanda tekrar tetiklenmemesi için yalnızca tam eşik sayısında bir kez tetiklenmesini doğruladım | `dotnet test` (`Minimum_inceleme_esigine_ulasilinca_olay_bir_kez_tetiklenir`) ve `dotnet build` (0 uyarı) |
| 31.12 | Antigravity | En az 3 LINQ raporu, desen eşleme ve menü seçeneklerini ekleme | `RaporServis` (katalog, oyuncu listesi, en yüksek puanlılar, türe göre özet), `DereceHesapla`/`DetayDurumu` `switch` ifadeleri ve `Menu.cs` güncellemesi | Kabul ettim; çözümleyici kültür uyarısı çıkmaması için `int.TryParse` çağrısını `CultureInfo.InvariantCulture` ile düzelttim ve iş kurallarının `Menu.cs`'e sızmadığını kontrol ettim | `dotnet build --no-incremental` (0 uyarı) ve `RaporServisTestleri` |
| 02.01 | Antigravity | Proje kılavuzu ve alan onay slaytına göre eksik kontrolü; `OyunBitirildi` olayı, bir oyunun tüm incelemelerini listeleme ve başlangıç kataloğu JSON'u | `OyunBitirildi` olayı, `OyunIncelemeleriAsync` LINQ sorgusu, `baslangic-oyunlar.json` ve `KatalogBaslatici` | **Düzelttim/reddettim:** Başlangıç JSON okuma işini `Cekirdek` yerine dosya katmanı olan `Altyapi`'ye koydum; `Menu.cs` içinde inceleme ortalaması hesaplama fikrini katman ayrımını korumak için reddettim; zaten `Bitirildi` olan oyunda olayın tekrar tetiklenmemesini ve dolu katalogda başlangıç JSON'unun üzerine yazmamasını ekledim | `dotnet build --no-incremental` (0 uyarı, 0 hata) ve `dotnet test` (47/47 geçti) |
| 02.01 | Antigravity | `README.md` ve `YAPAY-ZEKA.md` dosyalarını son proje durumuna göre güncelleme | Güncel kurallar, olaylar, raporlar, başlangıç kataloğu, mimari tablosu ve kullanım günlüğü | Kabul ettim; kılavuz ve git geçmişiyle birebir örtüşecek şekilde gözden geçirdim | Dosyaları ve `git log` geçmişini kontrol ettim |

## Değişiklik isteği

Son teslimden sonra reponuza bir **issue** açılacak ve sizden bir değişiklik
istenecek. O değişikliği yaparken kullandığınız yapay zekâ adımlarını da bu
tabloya ekleyin ve pull request açıklamasında bu bölüme bağlantı verin.
