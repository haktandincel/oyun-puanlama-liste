namespace Cekirdek;

// Kurallar:
//   1) Bir oyuncu bir oyuna yalnızca bir inceleme yazar.
//   2) Puan 1–10 arasındadır.
//   3) Bitirilmemiş oyuna puan verilmez.
public sealed class IncelemeServis(
    IDepo<Oyun> oyunlar,
    IDepo<OyunKaydi> kayitlar,
    IDepo<Inceleme> incelemeler)
{
    public const int EnKucukPuan = 1;
    public const int EnBuyukPuan = 10;


    public async Task<Sonuc<Oyun>> OyunEkleAsync(string ad, string tur, CancellationToken iptal = default)
    {
        ad = ad.Trim();
        if (ad.Length == 0)
            return new Hatali<Oyun>("Oyun adı boş olamaz.");

        var katalog = await oyunlar.OkuAsync(iptal);
        if (katalog.Any(o => o.Ad == ad))
            return new Hatali<Oyun>($"'{ad}' zaten katalogda.");

        var oyun = new Oyun(ad, tur.Trim());
        await oyunlar.YazAsync([.. katalog, oyun], iptal);
        return new Basarili<Oyun>(oyun);
    }

    public async Task<Sonuc<OyunKaydi>> DurumGuncelleAsync(
        string oyunAd, string oyuncuAd, OyunDurumu durum, CancellationToken iptal = default)
    {
        Oyun? oyun = (await oyunlar.OkuAsync(iptal)).FirstOrDefault(o => o.Ad == oyunAd);
        if (oyun is null)
            return new Hatali<OyunKaydi>($"'{oyunAd}' katalogda yok.");

        var kayitListesi = await kayitlar.OkuAsync(iptal);
        var yeni = new OyunKaydi(oyunAd, oyuncuAd, durum);
        await kayitlar.YazAsync(
            [.. kayitListesi.Where(k => k.OyunAd != oyunAd || k.OyuncuAd != oyuncuAd), yeni],
            iptal);
        return new Basarili<OyunKaydi>(yeni);
    }

    public async Task<Sonuc<Inceleme>> PuanlaAsync(
        string oyunAd, string oyuncuAd, int puan, CancellationToken iptal = default)
    {
        if (puan is < EnKucukPuan or > EnBuyukPuan)
            return new Hatali<Inceleme>($"Puan {EnKucukPuan}–{EnBuyukPuan} arasında olmalı.");

        var kayit = (await kayitlar.OkuAsync(iptal))
            .FirstOrDefault(k => k.OyunAd == oyunAd && k.OyuncuAd == oyuncuAd);
        if (kayit?.Durum != OyunDurumu.Bitirildi)
            return new Hatali<Inceleme>("Yalnızca bitirilmiş oyunlara puan verilebilir.");

        var incelemeListesi = await incelemeler.OkuAsync(iptal);
        if (incelemeListesi.Any(i => i.OyunAd == oyunAd && i.OyuncuAd == oyuncuAd))
            return new Hatali<Inceleme>("Bu oyun için zaten bir incelemeniz var.");

        var inceleme = new Inceleme(oyunAd, oyuncuAd, puan);
        await incelemeler.YazAsync([.. incelemeListesi, inceleme], iptal);
        return new Basarili<Inceleme>(inceleme);
    }
}
