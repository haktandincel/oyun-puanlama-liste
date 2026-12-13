# Oyun Puanlama Listesi

![Testler](https://github.com/haktandincel/oyun-puanlama-liste/actions/workflows/test.yml/badge.svg)

Oyunları bitirdikçe puanlayabildiğiniz, incelemeleri tutan bir konsol uygulaması. Film ve dizi listesinin oyun sürümüdür.

**Alan:** Oyun puanlama ve inceleme listesi · **Geliştiren:** haktandincel

İleri Programlama I (C# · .NET 10) dersinin dönem projesi olarak geliştirildi.

## Alan

- **Oyun:** Ad ve tür (`Oyun`).
- **Oyun durumu:** Bir oyuncunun bir oyundaki aşaması: istek listesi, oynanıyor, bitirildi, bırakıldı (`OyunDurumu`, `OyunKaydi`).
- **İnceleme:** Bir oyuncunun bitirdiği bir oyuna verdiği puan (`Inceleme`).

## Kurallar

Kurallar `src/Cekirdek/IncelemeServis.cs` içinde uygulanır.

1. **Bir oyuncu bir oyuna yalnızca bir inceleme yazar.**
2. **Puan 1–10 arasındadır.**
3. **Bitirilmemiş oyuna puan verilmez.** Puan yalnızca oyuncunun durumu *bitirildi* olan oyunlara verilebilir.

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
| `src/Cekirdek` | Kayıtlar (`Oyun`, `OyunKaydi`, `Inceleme`), `OyunDurumu`, `IncelemeServis` (üç kural) |
| `src/Altyapi` | JSON dosya deposu |
| `src/Uygulama` | Konsol uygulaması, DI kayıtları, `appsettings.json` |
| `tests/Testler` | xUnit testleri (`IncelemeServisTestleri` ve şablon testleri) |

Kurallar ihlal edildiğinde servis `Hatali<T>` döndürür (istisna fırlatmaz); `Basarili<T>` başarıyı bildirir.

## Yapay zekâ kullanımı

Bu projede yapay zekâ araçlarını nasıl kullandığım [`YAPAY-ZEKA.md`](YAPAY-ZEKA.md) dosyasında.
