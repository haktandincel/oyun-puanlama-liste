using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public sealed class IncelemeServisTestleri
{
    private readonly BellekDepo<Oyun> _oyunlar = new();
    private readonly BellekDepo<OyunKaydi> _kayitlar = new();
    private readonly BellekDepo<Inceleme> _incelemeler = new();
    private readonly IncelemeServis _servis;

    public IncelemeServisTestleri()
    {
        _oyunlar.Ogeler.Add(new Oyun("The Last Of Us", "Action-Adventure"));
        _servis = new IncelemeServis(
            _oyunlar,
            _kayitlar,
            _incelemeler,
            Options.Create(new PuanlamaAyarlari { MinimumInceleme = 2 }),
            NullLogger<IncelemeServis>.Instance);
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
    public async Task Bos_oyun_turu_reddedilir()
    {
        Sonuc<Oyun> sonuc = await _servis.OyunEkleAsync("Hades", "   ");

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
    public async Task Bos_oyuncu_adiyla_durum_guncellenemez_ve_puan_verilemez()
    {
        Sonuc<OyunKaydi> durumSonucu = await _servis.DurumGuncelleAsync("The Last Of Us", "  ", OyunDurumu.Bitirildi);
        Sonuc<Inceleme> puanSonucu = await _servis.PuanlaAsync("The Last Of Us", "  ", 8);

        Assert.IsType<Hatali<OyunKaydi>>(durumSonucu);
        Assert.IsType<Hatali<Inceleme>>(puanSonucu);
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

    [Fact]
    public async Task Minimum_inceleme_esigine_ulasilinca_olay_bir_kez_tetiklenir()
    {
        List<OyunSiralamayaGirdiEventArgs> olaylar = [];
        _servis.OyunSiralamayaGirdi += (_, e) => olaylar.Add(e);

        await BitirVePuanlaAsync("Turgay", 8);
        Assert.Empty(olaylar);

        await BitirVePuanlaAsync("Haktan", 9);
        OyunSiralamayaGirdiEventArgs olay = Assert.Single(olaylar);
        Assert.Equal("The Last Of Us", olay.OyunAd);
        Assert.Equal(2, olay.IncelemeSayisi);
        Assert.Equal(8.5, olay.OrtalamaPuan, precision: 2);

        await BitirVePuanlaAsync("Ayse", 10);
        Assert.Single(olaylar);
    }

    [Fact]
    public async Task Oyun_bitirildiginde_OyunBitirildi_olayi_bir_kez_tetiklenir()
    {
        List<OyunBitirildiEventArgs> olaylar = [];
        _servis.OyunBitirildi += (_, e) => olaylar.Add(e);

        await _servis.DurumGuncelleAsync("The Last Of Us", "Haktan", OyunDurumu.Oynaniyor);
        Assert.Empty(olaylar);

        await _servis.DurumGuncelleAsync("The Last Of Us", "Haktan", OyunDurumu.Bitirildi);
        OyunBitirildiEventArgs olay = Assert.Single(olaylar);
        Assert.Equal("The Last Of Us", olay.OyunAd);
        Assert.Equal("Haktan", olay.OyuncuAd);

        await _servis.DurumGuncelleAsync("The Last Of Us", "Haktan", OyunDurumu.Bitirildi);
        Assert.Single(olaylar);
    }

    [Fact]
    public async Task Null_argumanlar_ve_gecersiz_durum_istisna_firlatir()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _servis.OyunEkleAsync(null!, "RPG"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => _servis.PuanlaAsync("The Last Of Us", null!, 8));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _servis.DurumGuncelleAsync("The Last Of Us", "Haktan", (OyunDurumu)99));
    }

    [Fact]
    public void Gecersiz_minimum_inceleme_ayari_istisna_firlatir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new IncelemeServis(
            _oyunlar,
            _kayitlar,
            _incelemeler,
            Options.Create(new PuanlamaAyarlari { MinimumInceleme = 0 }),
            NullLogger<IncelemeServis>.Instance));
    }
}
