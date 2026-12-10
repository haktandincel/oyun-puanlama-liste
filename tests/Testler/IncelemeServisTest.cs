using Cekirdek;

namespace Testler;

public sealed class IncelemeServisTestleri
{
    private sealed class BellekDepo<T> : IDepo<T>
    {
        public List<T> Ogeler { get; } = [];

        public Task<IReadOnlyList<T>> OkuAsync(CancellationToken iptal = default)
            => Task.FromResult<IReadOnlyList<T>>([.. Ogeler]);

        public Task YazAsync(IReadOnlyList<T> ogeler, CancellationToken iptal = default)
        {
            Ogeler.Clear();
            Ogeler.AddRange(ogeler);
            return Task.CompletedTask;
        }
    }

    private readonly BellekDepo<Inceleme> _incelemeler = new();
    private readonly IncelemeServis _servis;

    public IncelemeServisTestleri()
    {
        var oyunlar = new BellekDepo<Oyun>();
        oyunlar.Ogeler.Add(new Oyun("The Last Of Us", "Action-Adventure"));
        _servis = new IncelemeServis(oyunlar, new BellekDepo<OyunKaydi>(), _incelemeler);
    }

    private async Task<Sonuc<Inceleme>> BitirVePuanlaAsync(string oyuncu, int puan)
    {
        await _servis.DurumGuncelleAsync("The Last Of Us", oyuncu, OyunDurumu.Bitirildi);
        return await _servis.PuanlaAsync("The Last Of Us", oyuncu, puan);
    }

    [Fact]
    public async Task Bitirilmemis_oyuna_puan_verilemez()
    {
        await _servis.DurumGuncelleAsync("The Last Of Us", "Turgay", OyunDurumu.Oynaniyor);

        Sonuc<Inceleme> sonuc = await _servis.PuanlaAsync("The Last Of Us", "Turgay", 8);

        Assert.IsType<Hatali<Inceleme>>(sonuc);
        Assert.Empty(_incelemeler.Ogeler);
    }

    [Fact]
    public async Task Puan_0_reddedilir()
    {
        Sonuc<Inceleme> sonuc = await BitirVePuanlaAsync("Turgay", 0);

        Assert.IsType<Hatali<Inceleme>>(sonuc);
    }

    [Fact]
    public async Task Puan_11_reddedilir()
    {
        Sonuc<Inceleme> sonuc = await BitirVePuanlaAsync("Turgay", 11);

        Assert.IsType<Hatali<Inceleme>>(sonuc);
    }

    [Fact]
    public async Task Puan_1_ve_10_kabul_edilir()
    {
        Sonuc<Inceleme> birinci = await BitirVePuanlaAsync("Turgay", 1);
        Sonuc<Inceleme> onuncu = await BitirVePuanlaAsync("Haktan", 10);

        Assert.IsType<Basarili<Inceleme>>(birinci);
        Assert.IsType<Basarili<Inceleme>>(onuncu);
    }

    [Fact]
    public async Task Ayni_oyuncu_ikinci_inceleme_yazamaz()
    {
        await BitirVePuanlaAsync("Turgay", 7);

        Sonuc<Inceleme> ikinci = await _servis.PuanlaAsync("The Last Of Us", "Turgay", 9);

        Assert.IsType<Hatali<Inceleme>>(ikinci);
        Assert.Single(_incelemeler.Ogeler);
    }
}
