# Oyun Puanlama Listesi

![Testler](https://github.com/haktandincel/oyun-puanlama-liste/actions/workflows/test.yml/badge.svg)

Oyunları bitirdikçe puanlayabildiğiniz, incelemeleri tutan ve raporlayan bir konsol uygulaması. Film ve dizi listesinin oyun sürümüdür.

**Alan:** Oyun puanlama ve inceleme listesi · **Geliştiren:** haktandincel

İleri Programlama I (C# · .NET 10) dersinin dönem projesi olarak geliştirildi.

## Alan

- **Oyun:** Ad ve tür (`Oyun`).
- **Oyun durumu:** Bir oyuncunun bir oyundaki aşaması: istek listesi, oynanıyor, bitirildi, bırakıldı (`OyunDurumu`, `OyunKaydi`).
- **İnceleme:** Bir oyuncunun bitirdiği bir oyuna verdiği 1–10 arası puan (`Inceleme`).
- **Rapor kayıtları:** Sıralama, tür özeti ve oyuncu detay görünümleri (`OyunPuanOzeti`, `TurOzeti`, `OyuncuOyunDetayi`).

Tek makinede çalışır; kullanıcı girişi ya da şifre yoktur. Menüden **Aktif oyuncu seç** ile oyuncu değiştirilir ve herkesin kayıtları ile incelemeleri aynı JSON deposunda saklanır. Dış API veya ağ bağlantısı yoktur; oyun kataloğu ilk açılışta başlangıç JSON dosyasından (`baslangic-oyunlar.json`) yüklenir ve menüden yeni oyun eklenebilir.

## Kurallar

İş kuralları `src/Cekirdek` katmanında (`IncelemeServis` ve `RaporServis`) uygulanır; konsol menüsü kural içermez.

1. **Bir oyuncu bir oyuna yalnızca bir inceleme yazar.**
2. **Puan 1–10 arasındadır.**
3. **Bitirilmemiş oyuna puan verilmez.** Puan yalnızca oyuncunun durumu *bitirildi* olan oyunlara verilebilir (`istek listesi → oynanıyor → bitirildi / bırakıldı`).
4. **En yüksek puanlı oyunlar eşiği:** Sıralamaya yalnızca en az `N` incelemesi olan oyunlar girer. `N` değeri `appsettings.json` dosyasındaki `Puanlama:MinimumInceleme` ayarından okunur (varsayılan `2`).

Kurallar ihlal edildiğinde servisler istisna fırlatmak yerine `Hatali<T>` döndürür; geçersiz/null argümanlarda koruma cümleleri (`ArgumentNullException`, `ArgumentOutOfRangeException`) devreye girer.

## Olaylar ve Raporlar

- **Olaylar (`IncelemeServis`):**
  - `OyunBitirildi`: Bir oyuncu bir oyunu ilk kez *bitirildi* durumuna getirdiğinde tetiklenir; menüde puan verilebileceğini bildirir.
  - `OyunSiralamayaGirdi`: Bir oyun `MinimumInceleme` inceleme sayısına ulaştığında tetiklenir; menüde ortalama puanla bildirilir.
- **LINQ Raporları ve Desen Eşleme (`RaporServis`):**
  - **Katalog listesi:** İsteğe bağlı tür filtresiyle alfabetik oyun listesi.
  - **Oyuncu oyun listesi:** İsteğe bağlı durum filtresi ve özellik deseniyle (`DetayDurumu`) puan/durum özeti.
  - **Bir oyunun incelemeleri:** Seçilen oyuna yazılan tüm incelemeleri (başka oyuncuların puanları dâhil) puana göre azalan sırada listeler.
  - **En yüksek puanlı oyunlar:** Eşik altı oyunları eler, ortalama puana göre sıralar ve ilişkisel desenle (`DereceHesapla`) derece atar (*Başyapıt*, *Çok İyi*, *Ortalama*, *Zayıf*).
  - **Türe göre özet:** Oyunları türe göre gruplar; oyun sayısı, inceleme sayısı ve ortalama puanı hesaplar.

## Çalıştırma

.NET 10 SDK gerekir (`dotnet --version`).

```
dotnet run --project src/Uygulama
```

Testler:

```
dotnet test
```

## Mimari

| Proje | Sorumluluk |
| ----- | ---------- |
| `src/Cekirdek` | Kayıtlar (`Oyun`, `OyunKaydi`, `Inceleme`), `OyunDurumu`, `Sonuc<T>`, `IDepo<T>`, `PuanlamaAyarlari`, olaylar (`OyunBitirildi`, `OyunSiralamayaGirdi`), `IncelemeServis`, `RaporServis` |
| `src/Altyapi` | JSON dosya deposu (`JsonDepo<T>`), `DepoAyarlari`, başlangıç kataloğu yükleyicisi (`KatalogBaslatici`) |
| `src/Uygulama` | Konsol menüsü (`Menu`), Generic Host / DI kayıtları (`Program.cs`), `appsettings.json`, `baslangic-oyunlar.json` |
| `tests/Testler` | xUnit testleri (`IncelemeServisTestleri`, `RaporServisTestleri`, `KatalogBaslaticiTestleri`, `BellekDepo<T>` ve şablon testleri — toplam 47 test) |

## Yapay zekâ kullanımı

Bu projede yapay zekâ araçlarını nasıl kullandığım [`YAPAY-ZEKA.md`](YAPAY-ZEKA.md) dosyasında.
