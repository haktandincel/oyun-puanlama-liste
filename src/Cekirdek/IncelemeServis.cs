using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cekirdek;

// Kurallar:
//   1) Bir oyuncu bir oyuna yalnızca bir inceleme yazar.
//   2) Puan 1–10 arasındadır.
//   3) Bitirilmemiş oyuna puan verilmez.
public sealed class IncelemeServis
{
    public const int EnKucukPuan = 1;
    public const int EnBuyukPuan = 10;

    private readonly IDepo<Oyun> _oyunlar;
    private readonly IDepo<OyunKaydi> _kayitlar;
    private readonly IDepo<Inceleme> _incelemeler;
    private readonly PuanlamaAyarlari _ayarlar;
    private readonly ILogger<IncelemeServis> _gunluk;

    public event EventHandler<OyunBitirildiEventArgs>? OyunBitirildi;
    public event EventHandler<OyunSiralamayaGirdiEventArgs>? OyunSiralamayaGirdi;

    public IncelemeServis(
        IDepo<Oyun> oyunlar,
        IDepo<OyunKaydi> kayitlar,
        IDepo<Inceleme> incelemeler,
        IOptions<PuanlamaAyarlari> ayarlar,
        ILogger<IncelemeServis> gunluk)
    {
        ArgumentNullException.ThrowIfNull(oyunlar);
        ArgumentNullException.ThrowIfNull(kayitlar);
        ArgumentNullException.ThrowIfNull(incelemeler);
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(gunluk);

        if (ayarlar.Value.MinimumInceleme < 1)
            throw new ArgumentOutOfRangeException(nameof(ayarlar), "MinimumInceleme en az 1 olmalıdır.");

        _oyunlar = oyunlar;
        _kayitlar = kayitlar;
        _incelemeler = incelemeler;
        _ayarlar = ayarlar.Value;
        _gunluk = gunluk;
    }

    public async Task<Sonuc<Oyun>> OyunEkleAsync(string ad, string tur, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(ad);
        ArgumentNullException.ThrowIfNull(tur);

        ad = ad.Trim();
        tur = tur.Trim();

        if (ad.Length == 0)
            return new Hatali<Oyun>("Oyun adı boş olamaz.");

        if (tur.Length == 0)
            return new Hatali<Oyun>("Oyun türü boş olamaz.");

        var katalog = await _oyunlar.OkuAsync(iptal);
        if (katalog.Any(o => o.Ad == ad))
            return new Hatali<Oyun>($"'{ad}' zaten katalogda.");

        var oyun = new Oyun(ad, tur);
        await _oyunlar.YazAsync([.. katalog, oyun], iptal);
        _gunluk.LogInformation("Yeni oyun eklendi: {OyunAd} ({Tur})", oyun.Ad, oyun.Tur);
        return new Basarili<Oyun>(oyun);
    }

    public async Task<Sonuc<OyunKaydi>> DurumGuncelleAsync(
        string oyunAd, string oyuncuAd, OyunDurumu durum, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(oyunAd);
        ArgumentNullException.ThrowIfNull(oyuncuAd);

        if (!Enum.IsDefined(durum))
            throw new ArgumentOutOfRangeException(nameof(durum), "Geçersiz oyun durumu.");

        oyunAd = oyunAd.Trim();
        oyuncuAd = oyuncuAd.Trim();

        if (oyunAd.Length == 0)
            return new Hatali<OyunKaydi>("Oyun adı boş olamaz.");

        if (oyuncuAd.Length == 0)
            return new Hatali<OyunKaydi>("Oyuncu adı boş olamaz.");

        Oyun? oyun = (await _oyunlar.OkuAsync(iptal)).FirstOrDefault(o => o.Ad == oyunAd);
        if (oyun is null)
            return new Hatali<OyunKaydi>($"'{oyunAd}' katalogda yok.");

        var kayitListesi = await _kayitlar.OkuAsync(iptal);
        OyunKaydi? onceki = kayitListesi.FirstOrDefault(k => k.OyunAd == oyunAd && k.OyuncuAd == oyuncuAd);
        var yeni = new OyunKaydi(oyunAd, oyuncuAd, durum);
        await _kayitlar.YazAsync(
            [.. kayitListesi.Where(k => k.OyunAd != oyunAd || k.OyuncuAd != oyuncuAd), yeni],
            iptal);
        _gunluk.LogInformation("{OyuncuAd} için '{OyunAd}' durumu {Durum} olarak güncellendi", oyuncuAd, oyunAd, durum);

        if (durum == OyunDurumu.Bitirildi && onceki?.Durum != OyunDurumu.Bitirildi)
        {
            _gunluk.LogInformation("{OyuncuAd}, '{OyunAd}' oyununu bitirdi", oyuncuAd, oyunAd);
            OyunBitirildi?.Invoke(this, new OyunBitirildiEventArgs(oyunAd, oyuncuAd));
        }

        return new Basarili<OyunKaydi>(yeni);
    }

    public async Task<Sonuc<Inceleme>> PuanlaAsync(
        string oyunAd, string oyuncuAd, int puan, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(oyunAd);
        ArgumentNullException.ThrowIfNull(oyuncuAd);

        oyunAd = oyunAd.Trim();
        oyuncuAd = oyuncuAd.Trim();

        if (oyunAd.Length == 0)
            return new Hatali<Inceleme>("Oyun adı boş olamaz.");

        if (oyuncuAd.Length == 0)
            return new Hatali<Inceleme>("Oyuncu adı boş olamaz.");

        if (puan is < EnKucukPuan or > EnBuyukPuan)
            return new Hatali<Inceleme>($"Puan {EnKucukPuan}–{EnBuyukPuan} arasında olmalı.");

        var kayit = (await _kayitlar.OkuAsync(iptal))
            .FirstOrDefault(k => k.OyunAd == oyunAd && k.OyuncuAd == oyuncuAd);
        if (kayit?.Durum != OyunDurumu.Bitirildi)
            return new Hatali<Inceleme>("Yalnızca bitirilmiş oyunlara puan verilebilir.");

        var incelemeListesi = await _incelemeler.OkuAsync(iptal);
        if (incelemeListesi.Any(i => i.OyunAd == oyunAd && i.OyuncuAd == oyuncuAd))
            return new Hatali<Inceleme>("Bu oyun için zaten bir incelemeniz var.");

        var inceleme = new Inceleme(oyunAd, oyuncuAd, puan);
        IReadOnlyList<Inceleme> guncelListe = [.. incelemeListesi, inceleme];
        await _incelemeler.YazAsync(guncelListe, iptal);
        _gunluk.LogInformation("{OyuncuAd}, '{OyunAd}' oyununa {Puan} puan verdi", oyuncuAd, oyunAd, puan);

        var oyunIncelemeleri = guncelListe.Where(i => i.OyunAd == oyunAd).ToList();
        if (oyunIncelemeleri.Count == _ayarlar.MinimumInceleme)
        {
            double ortalama = oyunIncelemeleri.Average(i => i.Puan);
            _gunluk.LogInformation(
                "'{OyunAd}' {Sayi} incelemeye ulaşarak sıralamaya girdi (ortalama: {Ortalama:F1})",
                oyunAd, oyunIncelemeleri.Count, ortalama);
            OyunSiralamayaGirdi?.Invoke(this, new OyunSiralamayaGirdiEventArgs(oyunAd, oyunIncelemeleri.Count, ortalama));
        }

        return new Basarili<Inceleme>(inceleme);
    }
}
