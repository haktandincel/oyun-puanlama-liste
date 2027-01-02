using Altyapi;
using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public sealed class KatalogBaslaticiTestleri : IDisposable
{
    private readonly string _klasor =
        Path.Combine(Path.GetTempPath(), "sd329-katalog-test-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Katalog_bossa_baslangic_json_dosyasindan_oyunlari_yukler()
    {
        Directory.CreateDirectory(_klasor);
        string dosya = Path.Combine(_klasor, "baslangic.json");
        await File.WriteAllTextAsync(
            dosya,
            """
            [
              { "Ad": "Hades", "Tur": "Roguelike" },
              { "Ad": "Portal 2", "Tur": "Bulmaca" }
            ]
            """);

        var depo = new BellekDepo<Oyun>();
        var baslatici = new KatalogBaslatici(
            depo,
            Options.Create(new DepoAyarlari { BaslangicKatalogDosyasi = dosya }),
            NullLogger<KatalogBaslatici>.Instance);

        await baslatici.BaslatAsync();

        Assert.Equal([new Oyun("Hades", "Roguelike"), new Oyun("Portal 2", "Bulmaca")], depo.Ogeler);
    }

    [Fact]
    public async Task Katalog_doluysa_mevcut_oyunlarin_uzerine_yazmaz()
    {
        Directory.CreateDirectory(_klasor);
        string dosya = Path.Combine(_klasor, "baslangic.json");
        await File.WriteAllTextAsync(dosya, """[{ "Ad": "Hades", "Tur": "Roguelike" }]""");

        var depo = new BellekDepo<Oyun>();
        depo.Ogeler.Add(new Oyun("Celeste", "Platformer"));

        var baslatici = new KatalogBaslatici(
            depo,
            Options.Create(new DepoAyarlari { BaslangicKatalogDosyasi = dosya }),
            NullLogger<KatalogBaslatici>.Instance);

        await baslatici.BaslatAsync();

        Assert.Equal([new Oyun("Celeste", "Platformer")], depo.Ogeler);
    }

    [Fact]
    public async Task Baslangic_dosyasi_yoksa_hata_vermeden_bos_birakir()
    {
        var depo = new BellekDepo<Oyun>();
        var baslatici = new KatalogBaslatici(
            depo,
            Options.Create(new DepoAyarlari { BaslangicKatalogDosyasi = Path.Combine(_klasor, "yok.json") }),
            NullLogger<KatalogBaslatici>.Instance);

        await baslatici.BaslatAsync();

        Assert.Empty(depo.Ogeler);
    }

    public void Dispose()
    {
        if (Directory.Exists(_klasor))
            Directory.Delete(_klasor, recursive: true);
    }
}
