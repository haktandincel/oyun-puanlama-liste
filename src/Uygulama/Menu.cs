using System.Globalization;
using Cekirdek;
using Microsoft.Extensions.Logging;

namespace Uygulama;

// Konsol menüsü. Yalnızca kullanıcıyla konuşur: girdiyi okur, servisleri
// çağırır, sonucu yazar. İş kuralları Cekirdek katmanındaki servislerdedir.
public sealed class Menu(IncelemeServis servis, RaporServis raporlar, ILogger<Menu> gunluk)
{
    private string? _aktifOyuncu;

    public async Task CalistirAsync(CancellationToken iptal)
    {
        gunluk.LogInformation("Uygulama başladı");
        servis.OyunBitirildi += OyunBitirildiBildir;
        servis.OyunSiralamayaGirdi += OyunSiralamayaGirdiBildir;

        try
        {
            while (!iptal.IsCancellationRequested)
            {
                Console.WriteLine();
                Console.WriteLine($"Aktif oyuncu: {_aktifOyuncu ?? "(seçilmedi)"}");
                Console.WriteLine("1) Aktif oyuncu seç");
                Console.WriteLine("2) Oyun ekle");
                Console.WriteLine("3) Oyun durumunu güncelle");
                Console.WriteLine("4) Puan ver");
                Console.WriteLine("5) Katalogdaki oyunları listele");
                Console.WriteLine("6) Oyuncu oyun listesi");
                Console.WriteLine("7) En yüksek puanlı oyunlar");
                Console.WriteLine("8) Türe göre özet");
                Console.WriteLine("9) Bir oyunun incelemelerini gör");
                Console.WriteLine("0) Çıkış");
                Console.Write("Seçiminiz: ");

                string? secim = Console.ReadLine();
                if (secim is null or "0")   // null: girdi akışı kapandı
                    break;

                switch (secim.Trim())
                {
                    case "1": AktifOyuncuSec(); break;
                    case "2": await OyunEkleAsync(iptal); break;
                    case "3": await DurumGuncelleAsync(iptal); break;
                    case "4": await PuanVerAsync(iptal); break;
                    case "5": await KatalogListeleAsync(iptal); break;
                    case "6": await OyuncuListesiGosterAsync(iptal); break;
                    case "7": await EnYuksekPuanlilarGosterAsync(iptal); break;
                    case "8": await TureGoreOzetGosterAsync(iptal); break;
                    case "9": await OyunIncelemeleriGosterAsync(iptal); break;
                    default:
                        Console.WriteLine("Geçersiz seçim.");
                        break;
                }
            }
        }
        finally
        {
            servis.OyunBitirildi -= OyunBitirildiBildir;
            servis.OyunSiralamayaGirdi -= OyunSiralamayaGirdiBildir;
            gunluk.LogInformation("Uygulama kapanıyor");
        }
    }

    private static void OyunBitirildiBildir(object? sender, OyunBitirildiEventArgs e)
    {
        Console.WriteLine(
            $"[Bildirim] {e.OyuncuAd}, '{e.OyunAd}' oyununu bitirdi! Artık bu oyuna puan verebilirsiniz.");
    }

    private static void OyunSiralamayaGirdiBildir(object? sender, OyunSiralamayaGirdiEventArgs e)
    {
        Console.WriteLine(
            $"[Bildirim] '{e.OyunAd}' {e.IncelemeSayisi} incelemeye ulaşarak puan sıralamasına girdi! (Ortalama: {e.OrtalamaPuan:F1})");
    }

    private void AktifOyuncuSec()
    {
        string ad = Oku("Oyuncu adı: ");
        if (ad.Length == 0)
        {
            Console.WriteLine("Ad boş olamaz.");
            return;
        }
        _aktifOyuncu = ad;
    }

    private async Task OyunEkleAsync(CancellationToken iptal)
    {
        string ad = Oku("Oyun adı: ");
        string tur = Oku("Tür: ");
        Sonuc<Oyun> sonuc = await servis.OyunEkleAsync(ad, tur, iptal);
        Yaz(sonuc, o => $"Eklendi: {o.Ad} ({o.Tur})");
    }

    private async Task DurumGuncelleAsync(CancellationToken iptal)
    {
        if (!AktifOyuncuVar()) return;

        string ad = Oku("Oyun adı: ");
        Console.WriteLine("Durum: 1) İstek listesi  2) Oynanıyor  3) Bitirildi  4) Bırakıldı");
        OyunDurumu? durum = DurumOku(Oku("Seçiminiz: "));
        if (durum is null)
        {
            Console.WriteLine("Geçersiz durum.");
            return;
        }

        Sonuc<OyunKaydi> sonuc = await servis.DurumGuncelleAsync(ad, _aktifOyuncu!, durum.Value, iptal);
        Yaz(sonuc, k => $"{k.OyunAd}: {k.Durum}");
    }

    private async Task PuanVerAsync(CancellationToken iptal)
    {
        if (!AktifOyuncuVar()) return;

        string ad = Oku("Oyun adı: ");
        if (!int.TryParse(Oku("Puan (1–10): "), CultureInfo.InvariantCulture, out int puan))
        {
            Console.WriteLine("Puan bir sayı olmalı.");
            return;
        }

        Sonuc<Inceleme> sonuc = await servis.PuanlaAsync(ad, _aktifOyuncu!, puan, iptal);
        Yaz(sonuc, i => $"Puan kaydedildi: {i.OyunAd} → {i.Puan}");
    }

    private async Task KatalogListeleAsync(CancellationToken iptal)
    {
        string turFiltre = Oku("Tür filtresi (tümü için boş bırakın): ");
        var oyunlar = await raporlar.KatalogAsync(turFiltre.Length == 0 ? null : turFiltre, iptal);

        if (oyunlar.Count == 0)
        {
            Console.WriteLine("Katalogda eşleşen oyun yok.");
            return;
        }

        foreach (var oyun in oyunlar)
            Console.WriteLine($"- {oyun.Ad} ({oyun.Tur})");
    }

    private async Task OyuncuListesiGosterAsync(CancellationToken iptal)
    {
        if (!AktifOyuncuVar()) return;

        Console.WriteLine("Filtre: 0) Tümü  1) İstek listesi  2) Oynanıyor  3) Bitirildi  4) Bırakıldı");
        string secim = Oku("Seçiminiz: ");
        OyunDurumu? filtre = null;

        if (secim != "0" && secim.Length > 0)
        {
            filtre = DurumOku(secim);
            if (filtre is null)
            {
                Console.WriteLine("Geçersiz filtre.");
                return;
            }
        }

        var liste = await raporlar.OyuncuListesiAsync(_aktifOyuncu!, filtre, iptal);
        if (liste.Count == 0)
        {
            Console.WriteLine("Listede kayıt bulunamadı.");
            return;
        }

        foreach (var kayit in liste)
            Console.WriteLine($"- {kayit.OyunAd} ({kayit.Tur}) — {RaporServis.DetayDurumu(kayit)}");
    }

    private async Task EnYuksekPuanlilarGosterAsync(CancellationToken iptal)
    {
        var siralama = await raporlar.EnYuksekPuanliOyunlarAsync(iptal);
        if (siralama.Count == 0)
        {
            Console.WriteLine("Henüz sıralamaya giren oyun yok.");
            return;
        }

        for (int i = 0; i < siralama.Count; i++)
        {
            var o = siralama[i];
            Console.WriteLine($"{i + 1}. {o.OyunAd} ({o.Tur}) — {o.OrtalamaPuan:F1}/10 ({o.IncelemeSayisi} inceleme) [{o.Derece}]");
        }
    }

    private async Task TureGoreOzetGosterAsync(CancellationToken iptal)
    {
        var ozetler = await raporlar.TureGoreOzetAsync(iptal);
        if (ozetler.Count == 0)
        {
            Console.WriteLine("Katalogda henüz oyun yok.");
            return;
        }

        foreach (var t in ozetler)
        {
            string ortalamaMetni = t.OrtalamaPuan is { } ort
                ? $"{ort:F1}/10"
                : "henüz puan yok";
            Console.WriteLine($"- {t.Tur}: {t.OyunSayisi} oyun, {t.IncelemeSayisi} inceleme, ortalama {ortalamaMetni}");
        }
    }

    private async Task OyunIncelemeleriGosterAsync(CancellationToken iptal)
    {
        string oyunAd = Oku("Oyun adı: ");
        if (oyunAd.Length == 0)
        {
            Console.WriteLine("Oyun adı boş olamaz.");
            return;
        }

        var incelemeler = await raporlar.OyunIncelemeleriAsync(oyunAd, iptal);
        if (incelemeler.Count == 0)
        {
            Console.WriteLine($"'{oyunAd}' için henüz inceleme yok.");
            return;
        }

        Console.WriteLine($"{incelemeler[0].OyunAd} ({incelemeler.Count} inceleme):");
        foreach (var inceleme in incelemeler)
            Console.WriteLine($"- {inceleme.OyuncuAd}: {inceleme.Puan}/10");
    }

    private static OyunDurumu? DurumOku(string secim) => secim switch
    {
        "1" => OyunDurumu.IstekListesi,
        "2" => OyunDurumu.Oynaniyor,
        "3" => OyunDurumu.Bitirildi,
        "4" => OyunDurumu.Birakildi,
        _ => null,
    };

    private bool AktifOyuncuVar()
    {
        if (_aktifOyuncu is not null)
            return true;
        Console.WriteLine("Önce 'Aktif oyuncu seç' ile bir oyuncu seçin.");
        return false;
    }

    private static string Oku(string mesaj)
    {
        Console.Write(mesaj);
        return (Console.ReadLine() ?? string.Empty).Trim();
    }

    private static void Yaz<T>(Sonuc<T> sonuc, Func<T, string> basarili)
    {
        Console.WriteLine(sonuc switch
        {
            Basarili<T>(var deger) => basarili(deger),
            Hatali<T>(var neden) => $"Olmadı: {neden}",
            _ => throw new InvalidOperationException(),
        });
    }
}
