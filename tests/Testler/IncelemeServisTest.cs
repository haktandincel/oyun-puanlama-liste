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

    private readonly BellekDepo<Oyun> _oyunlar = new();
    private readonly BellekDepo<OyunKaydi> _kayitlar = new();
    private readonly BellekDepo<Inceleme> _incelemeler = new();
    private readonly IncelemeServis _servis;

    public IncelemeServisTestleri()
    {
        _oyunlar.Ogeler.Add(new Oyun("The Last Of Us", "Action-Adventure"));
        _servis = new IncelemeServis(_oyunlar, _kayitlar, _incelemeler);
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

    [Fact]
    public async Task Gecerli_oyun_eklenir_ve_bosluklar_kirpilir()
    {
        Sonuc<Oyun> sonuc = await _servis.OyunEkleAsync("  Hades  ", "  Roguelike  ");

        Basarili<Oyun> basarili = Assert.IsType<Basarili<Oyun>>(sonuc);
        Assert.Equal(new Oyun("Hades", "Roguelike"), basarili.Deger);
        Assert.Contains(new Oyun("Hades", "Roguelike"), _oyunlar.Ogeler);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Bos_oyun_adi_reddedilir(string bosAd)
    {
        Sonuc<Oyun> sonuc = await _servis.OyunEkleAsync(bosAd, "RPG");

        Assert.IsType<Hatali<Oyun>>(sonuc);
        Assert.Single(_oyunlar.Ogeler);
    }

    [Fact]
    public async Task Ayni_oyun_iki_kez_eklenemez()
    {
        Sonuc<Oyun> sonuc = await _servis.OyunEkleAsync("  The Last Of Us  ", "Action-Adventure");

        Assert.IsType<Hatali<Oyun>>(sonuc);
        Assert.Single(_oyunlar.Ogeler);
    }

    [Fact]
    public async Task Katalogda_olmayan_oyunun_durumu_guncellenemez()
    {
        Sonuc<OyunKaydi> sonuc = await _servis.DurumGuncelleAsync("Olmayan Oyun", "Turgay", OyunDurumu.Oynaniyor);

        Assert.IsType<Hatali<OyunKaydi>>(sonuc);
        Assert.Empty(_kayitlar.Ogeler);
    }

    [Fact]
    public async Task Oyun_durumu_guncellenince_eski_kayit_degisir_cift_kayit_olmaz()
    {
        await _servis.DurumGuncelleAsync("The Last Of Us", "Turgay", OyunDurumu.Oynaniyor);
        Sonuc<OyunKaydi> guncel = await _servis.DurumGuncelleAsync("The Last Of Us", "Turgay", OyunDurumu.Bitirildi);

        Basarili<OyunKaydi> basarili = Assert.IsType<Basarili<OyunKaydi>>(guncel);
        Assert.Equal(new OyunKaydi("The Last Of Us", "Turgay", OyunDurumu.Bitirildi), basarili.Deger);
        Assert.Single(_kayitlar.Ogeler);
    }

    [Fact]
    public async Task Farkli_oyuncularin_durumlari_birbirini_ezmez()
    {
        await _servis.DurumGuncelleAsync("The Last Of Us", "Turgay", OyunDurumu.Oynaniyor);
        await _servis.DurumGuncelleAsync("The Last Of Us", "Haktan", OyunDurumu.Bitirildi);

        Assert.Equal(2, _kayitlar.Ogeler.Count);
        Assert.Contains(new OyunKaydi("The Last Of Us", "Turgay", OyunDurumu.Oynaniyor), _kayitlar.Ogeler);
        Assert.Contains(new OyunKaydi("The Last Of Us", "Haktan", OyunDurumu.Bitirildi), _kayitlar.Ogeler);
    }

    [Fact]
    public async Task Kaydi_olmayan_oyuna_puan_verilemez()
    {
        Sonuc<Inceleme> sonuc = await _servis.PuanlaAsync("The Last Of Us", "Turgay", 8);

        Assert.IsType<Hatali<Inceleme>>(sonuc);
        Assert.Empty(_incelemeler.Ogeler);
    }

    [Theory]
    [InlineData(OyunDurumu.IstekListesi)]
    [InlineData(OyunDurumu.Birakildi)]
    public async Task Istek_listesi_ve_birakildi_durumundaki_oyuna_puan_verilemez(OyunDurumu durum)
    {
        await _servis.DurumGuncelleAsync("The Last Of Us", "Turgay", durum);

        Sonuc<Inceleme> sonuc = await _servis.PuanlaAsync("The Last Of Us", "Turgay", 8);

        Assert.IsType<Hatali<Inceleme>>(sonuc);
        Assert.Empty(_incelemeler.Ogeler);
    }

    [Fact]
    public async Task Negatif_puan_reddedilir()
    {
        Sonuc<Inceleme> sonuc = await BitirVePuanlaAsync("Turgay", -3);

        Assert.IsType<Hatali<Inceleme>>(sonuc);
        Assert.Empty(_incelemeler.Ogeler);
    }

    [Fact]
    public async Task Ayni_oyuncu_farkli_oyunlari_puanlayabilir()
    {
        await _servis.OyunEkleAsync("Hades", "Roguelike");
        await _servis.DurumGuncelleAsync("The Last Of Us", "Haktan", OyunDurumu.Bitirildi);
        await _servis.DurumGuncelleAsync("Hades", "Haktan", OyunDurumu.Bitirildi);

        Sonuc<Inceleme> ilk = await _servis.PuanlaAsync("The Last Of Us", "Haktan", 9);
        Sonuc<Inceleme> ikinci = await _servis.PuanlaAsync("Hades", "Haktan", 10);

        Basarili<Inceleme> ilkBasarili = Assert.IsType<Basarili<Inceleme>>(ilk);
        Basarili<Inceleme> ikinciBasarili = Assert.IsType<Basarili<Inceleme>>(ikinci);
        Assert.Equal(new Inceleme("The Last Of Us", "Haktan", 9), ilkBasarili.Deger);
        Assert.Equal(new Inceleme("Hades", "Haktan", 10), ikinciBasarili.Deger);
        Assert.Equal(2, _incelemeler.Ogeler.Count);
    }
}
