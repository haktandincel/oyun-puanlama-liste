using System.Text.Json;
using Cekirdek;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Altyapi;

// Uygulama ilk kez açıldığında oyun kataloğu boşsa başlangıç JSON dosyasından
// oyunları IDepo<Oyun> deposuna yükler.
public sealed class KatalogBaslatici
{
    private readonly IDepo<Oyun> _oyunlar;
    private readonly DepoAyarlari _ayarlar;
    private readonly ILogger<KatalogBaslatici> _gunluk;

    public KatalogBaslatici(
        IDepo<Oyun> oyunlar,
        IOptions<DepoAyarlari> ayarlar,
        ILogger<KatalogBaslatici> gunluk)
    {
        ArgumentNullException.ThrowIfNull(oyunlar);
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(gunluk);

        _oyunlar = oyunlar;
        _ayarlar = ayarlar.Value;
        _gunluk = gunluk;
    }

    public async Task BaslatAsync(CancellationToken iptal = default)
    {
        var mevcut = await _oyunlar.OkuAsync(iptal);
        if (mevcut.Count > 0)
            return;

        string? dosyaYolu = _ayarlar.BaslangicKatalogDosyasi;
        if (string.IsNullOrWhiteSpace(dosyaYolu))
            return;

        string tamYol = Path.IsPathRooted(dosyaYolu)
            ? dosyaYolu
            : Path.Combine(AppContext.BaseDirectory, dosyaYolu);

        if (!File.Exists(tamYol))
        {
            _gunluk.LogWarning("Başlangıç oyun kataloğu dosyası bulunamadı: {Dosya}", tamYol);
            return;
        }

        await using var akis = File.OpenRead(tamYol);
        var baslangicOyunlar = await JsonSerializer.DeserializeAsync<List<Oyun>>(akis, cancellationToken: iptal);
        if (baslangicOyunlar is null or { Count: 0 })
            return;

        await _oyunlar.YazAsync(baslangicOyunlar, iptal);
        _gunluk.LogInformation("Başlangıç oyun kataloğundan {Sayi} oyun yüklendi", baslangicOyunlar.Count);
    }
}
