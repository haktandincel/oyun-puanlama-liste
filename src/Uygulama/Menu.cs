using Microsoft.Extensions.Logging;
using Cekirdek;

namespace Uygulama;

// Konsol menüsü. Yalnızca kullanıcıyla konuşur: girdiyi okur, servisi
// çağırır, sonucu yazar. İş kuralı BURADA DEĞİL, Cekirdek'teki servislerde
// durur; böylece kurallar konsol olmadan test edilebilir.
//
// TODO: Kendi servislerinizi kurucuya parametre olarak ekleyin; DI kabı
// onları kendisi verir. Örnek:
//   public sealed class Menu(RezervasyonServisi rezervasyonlar, ILogger<Menu> gunluk)
public sealed class Menu(IncelemeServis servis ,ILogger<Menu> gunluk)
{
    private string? _aktifOyuncu;

    public async Task CalistirAsync(CancellationToken iptal)
    {
        gunluk.LogInformation("Uygulama başladı");

        while (!iptal.IsCancellationRequested)
        {
            Console.WriteLine();
            Console.WriteLine($"Aktif oyuncu: {_aktifOyuncu ?? "(seçilmedi)"}");
            Console.WriteLine("1) Aktif oyuncu seç");
            Console.WriteLine("2) Oyun ekle");
            Console.WriteLine("3) Oyun durumunu güncelle");
            Console.WriteLine("4) Puan ver");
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
                default:
                    Console.WriteLine("Geçersiz seçim.");
                    break;
            }
        }

        gunluk.LogInformation("Uygulama kapanıyor");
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
        OyunDurumu? durum = Oku("Seçiminiz: ") switch
        {
            "1" => OyunDurumu.IstekListesi,
            "2" => OyunDurumu.Oynaniyor,
            "3" => OyunDurumu.Bitirildi,
            "4" => OyunDurumu.Birakildi,
            _ => null,
        };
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
        if (!int.TryParse(Oku("Puan (1–10): "), out int puan))
        {
            Console.WriteLine("Puan bir sayı olmalı.");
            return;
        }

        Sonuc<Inceleme> sonuc = await servis.PuanlaAsync(ad, _aktifOyuncu!, puan, iptal);
        Yaz(sonuc, i => $"Puan kaydedildi: {i.OyunAd} → {i.Puan}");
    }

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
