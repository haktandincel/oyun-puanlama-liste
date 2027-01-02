using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cekirdek;

public sealed record OyunPuanOzeti(
    string OyunAd,
    string Tur,
    double OrtalamaPuan,
    int IncelemeSayisi,
    string Derece);

public sealed record TurOzeti(
    string Tur,
    int OyunSayisi,
    int IncelemeSayisi,
    double? OrtalamaPuan);

public sealed record OyuncuOyunDetayi(
    string OyunAd,
    string Tur,
    OyunDurumu Durum,
    int? Puan);

public sealed class RaporServis
{
    private readonly IDepo<Oyun> _oyunlar;
    private readonly IDepo<OyunKaydi> _kayitlar;
    private readonly IDepo<Inceleme> _incelemeler;
    private readonly PuanlamaAyarlari _ayarlar;
    private readonly ILogger<RaporServis> _gunluk;

    public RaporServis(
        IDepo<Oyun> oyunlar,
        IDepo<OyunKaydi> kayitlar,
        IDepo<Inceleme> incelemeler,
        IOptions<PuanlamaAyarlari> ayarlar,
        ILogger<RaporServis> gunluk)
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

    public static string DereceHesapla(double ortalamaPuan) => ortalamaPuan switch
    {
        >= 9.0 => "Başyapıt",
        >= 7.5 => "Çok İyi",
        >= 5.0 => "Ortalama",
        _ => "Zayıf",
    };

    public static string DetayDurumu(OyuncuOyunDetayi detay)
    {
        ArgumentNullException.ThrowIfNull(detay);

        return detay switch
        {
            { Durum: OyunDurumu.Bitirildi, Puan: >= 9 } => $"Bitirildi (Puan: {detay.Puan} — Başyapıt)",
            { Durum: OyunDurumu.Bitirildi, Puan: int puan } => $"Bitirildi (Puan: {puan})",
            { Durum: OyunDurumu.Bitirildi, Puan: null } => "Bitirildi (Henüz puanlanmadı)",
            { Durum: OyunDurumu.Oynaniyor } => "Oynanıyor",
            { Durum: OyunDurumu.IstekListesi } => "İstek listesi",
            { Durum: OyunDurumu.Birakildi } => "Bırakıldı",
            _ => detay.Durum.ToString(),
        };
    }

    // 1. LINQ Raporu (Filtreleme + Sıralama): En az MinimumInceleme incelemeye sahip oyunlar,
    // ortalama puana göre azalan sırada.
    public async Task<IReadOnlyList<OyunPuanOzeti>> EnYuksekPuanliOyunlarAsync(CancellationToken iptal = default)
    {
        var oyunListesi = await _oyunlar.OkuAsync(iptal);
        var incelemeListesi = await _incelemeler.OkuAsync(iptal);

        var oyunSozlugu = oyunListesi.ToDictionary(o => o.Ad, o => o.Tur);

        var sonuc = incelemeListesi
            .GroupBy(i => i.OyunAd)
            .Where(g => g.Count() >= _ayarlar.MinimumInceleme)
            .Select(g =>
            {
                double ortalama = g.Average(i => i.Puan);
                string tur = oyunSozlugu.GetValueOrDefault(g.Key, "Bilinmiyor");
                return new OyunPuanOzeti(g.Key, tur, ortalama, g.Count(), DereceHesapla(ortalama));
            })
            .OrderByDescending(o => o.OrtalamaPuan)
            .ThenByDescending(o => o.IncelemeSayisi)
            .ThenBy(o => o.OyunAd, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _gunluk.LogInformation("En yüksek puanlı oyunlar raporu hazırlandı: {Sayi} oyun", sonuc.Count);
        return sonuc;
    }

    // 2. LINQ Raporu (Gruplama): Katalogdaki oyunları türe göre gruplar,
    // her türün oyun sayısını, inceleme sayısını ve ortalama puanını hesaplar.
    public async Task<IReadOnlyList<TurOzeti>> TureGoreOzetAsync(CancellationToken iptal = default)
    {
        var oyunListesi = await _oyunlar.OkuAsync(iptal);
        var incelemeListesi = await _incelemeler.OkuAsync(iptal);

        var incelemeGruplari = incelemeListesi.ToLookup(i => i.OyunAd);

        var sonuc = oyunListesi
            .GroupBy(o => o.Tur, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var turIncelemeleri = g.SelectMany(o => incelemeGruplari[o.Ad]).ToList();
                double? ortalama = turIncelemeleri.Count > 0
                    ? turIncelemeleri.Average(i => i.Puan)
                    : null;

                return new TurOzeti(g.First().Tur, g.Count(), turIncelemeleri.Count, ortalama);
            })
            .OrderByDescending(t => t.OyunSayisi)
            .ThenBy(t => t.Tur, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _gunluk.LogInformation("Türe göre özet raporu hazırlandı: {Sayi} tür", sonuc.Count);
        return sonuc;
    }

    // 3. LINQ Raporu (Filtreleme): Bir oyuncunun oyun listesini isteğe bağlı
    // durum filtresiyle ve varsa verdiği puanla birlikte getirir.
    public async Task<IReadOnlyList<OyuncuOyunDetayi>> OyuncuListesiAsync(
        string oyuncuAd, OyunDurumu? durum = null, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(oyuncuAd);

        if (durum is { } seciliDurum && !Enum.IsDefined(seciliDurum))
            throw new ArgumentOutOfRangeException(nameof(durum), "Geçersiz oyun durumu.");

        oyuncuAd = oyuncuAd.Trim();
        if (oyuncuAd.Length == 0)
            return [];

        var oyunListesi = await _oyunlar.OkuAsync(iptal);
        var kayitListesi = await _kayitlar.OkuAsync(iptal);
        var incelemeListesi = await _incelemeler.OkuAsync(iptal);

        var oyunSozlugu = oyunListesi.ToDictionary(o => o.Ad, o => o.Tur);
        var puanSozlugu = incelemeListesi
            .Where(i => i.OyuncuAd == oyuncuAd)
            .ToDictionary(i => i.OyunAd, i => i.Puan);

        var sonuc = kayitListesi
            .Where(k => k.OyuncuAd == oyuncuAd && (durum is null || k.Durum == durum.Value))
            .Select(k => new OyuncuOyunDetayi(
                k.OyunAd,
                oyunSozlugu.GetValueOrDefault(k.OyunAd, "Bilinmiyor"),
                k.Durum,
                puanSozlugu.TryGetValue(k.OyunAd, out int puan) ? puan : null))
            .OrderBy(d => d.Durum)
            .ThenBy(d => d.OyunAd, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _gunluk.LogInformation("{OyuncuAd} oyun listesi hazırlandı: {Sayi} kayıt", oyuncuAd, sonuc.Count);
        return sonuc;
    }

    // 4. LINQ Raporu (Filtreleme + Sıralama): Seçilen bir oyuna yazılan tüm incelemeleri
    // (başka oyuncuların puanları dâhil) puana göre azalan sırada listeler.
    public async Task<IReadOnlyList<Inceleme>> OyunIncelemeleriAsync(
        string oyunAd, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(oyunAd);

        oyunAd = oyunAd.Trim();
        if (oyunAd.Length == 0)
            return [];

        var incelemeListesi = await _incelemeler.OkuAsync(iptal);

        var sonuc = incelemeListesi
            .Where(i => string.Equals(i.OyunAd, oyunAd, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(i => i.Puan)
            .ThenBy(i => i.OyuncuAd, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _gunluk.LogInformation("'{OyunAd}' incelemeleri hazırlandı: {Sayi} kayıt", oyunAd, sonuc.Count);
        return sonuc;
    }

    // Katalogdaki oyunları alfabetik sırada (isteğe bağlı tür filtresiyle) listeler.
    public async Task<IReadOnlyList<Oyun>> KatalogAsync(string? tur = null, CancellationToken iptal = default)
    {
        var oyunListesi = await _oyunlar.OkuAsync(iptal);
        string? temizTur = tur?.Trim();

        IEnumerable<Oyun> sorgu = oyunListesi;
        if (!string.IsNullOrEmpty(temizTur))
            sorgu = sorgu.Where(o => string.Equals(o.Tur, temizTur, StringComparison.OrdinalIgnoreCase));

        return [.. sorgu.OrderBy(o => o.Ad, StringComparer.OrdinalIgnoreCase)];
    }
}
