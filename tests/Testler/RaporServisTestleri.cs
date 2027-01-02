using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public sealed class RaporServisTestleri
{
    private readonly BellekDepo<Oyun> _oyunlar = new();
    private readonly BellekDepo<OyunKaydi> _kayitlar = new();
    private readonly BellekDepo<Inceleme> _incelemeler = new();

    private RaporServis ServisKur(int minimumInceleme = 2)
        => new(
            _oyunlar,
            _kayitlar,
            _incelemeler,
            Options.Create(new PuanlamaAyarlari { MinimumInceleme = minimumInceleme }),
            NullLogger<RaporServis>.Instance);

    [Fact]
    public async Task En_yuksek_puanli_oyunlar_esik_altindakileri_eler_ve_azalan_siralar()
    {
        _oyunlar.Ogeler.AddRange([
            new Oyun("Hades", "Roguelike"),
            new Oyun("The Last Of Us", "Action-Adventure"),
            new Oyun("Celeste", "Platformer"),
        ]);
        _incelemeler.Ogeler.AddRange([
            new Inceleme("Hades", "Haktan", 8),
            new Inceleme("Hades", "Turgay", 7),
            new Inceleme("The Last Of Us", "Haktan", 9),
            new Inceleme("The Last Of Us", "Turgay", 10),
            new Inceleme("Celeste", "Haktan", 10), // yalnızca 1 inceleme → elenir
        ]);

        var rapor = await ServisKur(minimumInceleme: 2).EnYuksekPuanliOyunlarAsync();

        Assert.Equal(2, rapor.Count);
        Assert.Equal("The Last Of Us", rapor[0].OyunAd);
        Assert.Equal(9.5, rapor[0].OrtalamaPuan, precision: 2);
        Assert.Equal("Başyapıt", rapor[0].Derece);
        Assert.Equal("Hades", rapor[1].OyunAd);
        Assert.Equal(7.5, rapor[1].OrtalamaPuan, precision: 2);
        Assert.Equal("Çok İyi", rapor[1].Derece);
    }

    [Theory]
    [InlineData(10.0, "Başyapıt")]
    [InlineData(9.0, "Başyapıt")]
    [InlineData(8.9, "Çok İyi")]
    [InlineData(7.5, "Çok İyi")]
    [InlineData(7.4, "Ortalama")]
    [InlineData(5.0, "Ortalama")]
    [InlineData(4.9, "Zayıf")]
    [InlineData(1.0, "Zayıf")]
    public void Derece_hesaplama_sinir_degerlerini_dogru_esler(double ortalama, string beklenen)
    {
        Assert.Equal(beklenen, RaporServis.DereceHesapla(ortalama));
    }

    [Fact]
    public void Detay_durumu_ozellik_deseniyle_dogru_metin_uretir()
    {
        Assert.Equal(
            "Bitirildi (Puan: 10 — Başyapıt)",
            RaporServis.DetayDurumu(new OyuncuOyunDetayi("Hades", "Roguelike", OyunDurumu.Bitirildi, 10)));
        Assert.Equal(
            "Bitirildi (Puan: 7)",
            RaporServis.DetayDurumu(new OyuncuOyunDetayi("Hades", "Roguelike", OyunDurumu.Bitirildi, 7)));
        Assert.Equal(
            "Bitirildi (Henüz puanlanmadı)",
            RaporServis.DetayDurumu(new OyuncuOyunDetayi("Hades", "Roguelike", OyunDurumu.Bitirildi, null)));
        Assert.Equal(
            "Oynanıyor",
            RaporServis.DetayDurumu(new OyuncuOyunDetayi("Hades", "Roguelike", OyunDurumu.Oynaniyor, null)));
    }

    [Fact]
    public async Task Ture_gore_ozet_oyunlari_gruplar_ve_ortalamalari_hesaplar()
    {
        _oyunlar.Ogeler.AddRange([
            new Oyun("Elden Ring", "RPG"),
            new Oyun("Witcher 3", "RPG"),
            new Oyun("Portal 2", "Bulmaca"),
        ]);
        _incelemeler.Ogeler.AddRange([
            new Inceleme("Elden Ring", "Haktan", 10),
            new Inceleme("Witcher 3", "Turgay", 8),
        ]);

        var ozet = await ServisKur().TureGoreOzetAsync();

        Assert.Equal(2, ozet.Count);
        Assert.Equal("RPG", ozet[0].Tur);
        Assert.Equal(2, ozet[0].OyunSayisi);
        Assert.Equal(2, ozet[0].IncelemeSayisi);
        Assert.Equal(9.0, ozet[0].OrtalamaPuan!.Value, precision: 2);

        Assert.Equal("Bulmaca", ozet[1].Tur);
        Assert.Equal(1, ozet[1].OyunSayisi);
        Assert.Equal(0, ozet[1].IncelemeSayisi);
        Assert.Null(ozet[1].OrtalamaPuan);
    }

    [Fact]
    public async Task Oyuncu_listesi_yalnizca_ilgili_oyuncuyu_ve_durum_filtresini_getirir()
    {
        _oyunlar.Ogeler.AddRange([
            new Oyun("Hades", "Roguelike"),
            new Oyun("Celeste", "Platformer"),
        ]);
        _kayitlar.Ogeler.AddRange([
            new OyunKaydi("Hades", "Haktan", OyunDurumu.Bitirildi),
            new OyunKaydi("Celeste", "Haktan", OyunDurumu.Oynaniyor),
            new OyunKaydi("Hades", "Turgay", OyunDurumu.Bitirildi),
        ]);
        _incelemeler.Ogeler.Add(new Inceleme("Hades", "Haktan", 9));

        var tumu = await ServisKur().OyuncuListesiAsync("Haktan");
        var sadeceBitirilen = await ServisKur().OyuncuListesiAsync("Haktan", OyunDurumu.Bitirildi);

        Assert.Equal(2, tumu.Count);
        OyuncuOyunDetayi bitirilen = Assert.Single(sadeceBitirilen);
        Assert.Equal(new OyuncuOyunDetayi("Hades", "Roguelike", OyunDurumu.Bitirildi, 9), bitirilen);
    }

    [Fact]
    public async Task Katalog_alfabetik_siralar_ve_ture_gore_filtreler()
    {
        _oyunlar.Ogeler.AddRange([
            new Oyun("Witcher 3", "RPG"),
            new Oyun("Celeste", "Platformer"),
            new Oyun("Baldur's Gate 3", "RPG"),
        ]);

        var tumu = await ServisKur().KatalogAsync();
        var rpg = await ServisKur().KatalogAsync("rpg");

        Assert.Equal(["Baldur's Gate 3", "Celeste", "Witcher 3"], tumu.Select(o => o.Ad));
        Assert.Equal(["Baldur's Gate 3", "Witcher 3"], rpg.Select(o => o.Ad));
    }

    [Fact]
    public async Task Oyun_incelemeleri_yalnizca_secilen_oyunu_puana_gore_azalan_siralar()
    {
        _incelemeler.Ogeler.AddRange([
            new Inceleme("Hades", "Turgay", 8),
            new Inceleme("Hades", "Haktan", 10),
            new Inceleme("Hades", "Ayse", 8),
            new Inceleme("Celeste", "Haktan", 9),
        ]);

        var incelemeler = await ServisKur().OyunIncelemeleriAsync("  hades  ");

        Assert.Equal(3, incelemeler.Count);
        Assert.Equal(new Inceleme("Hades", "Haktan", 10), incelemeler[0]);
        Assert.Equal(new Inceleme("Hades", "Ayse", 8), incelemeler[1]);
        Assert.Equal(new Inceleme("Hades", "Turgay", 8), incelemeler[2]);
    }

    [Fact]
    public async Task Oyun_incelemeleri_bos_ve_null_girdileri_dogru_yonetir()
    {
        _incelemeler.Ogeler.Add(new Inceleme("Hades", "Haktan", 9));
        var servis = ServisKur();

        Assert.Empty(await servis.OyunIncelemeleriAsync("   "));
        await Assert.ThrowsAsync<ArgumentNullException>(() => servis.OyunIncelemeleriAsync(null!));
    }

    [Fact]
    public async Task Bos_depolarda_raporlar_bos_liste_doner()
    {
        var servis = ServisKur();

        Assert.Empty(await servis.EnYuksekPuanliOyunlarAsync());
        Assert.Empty(await servis.TureGoreOzetAsync());
        Assert.Empty(await servis.OyuncuListesiAsync("Haktan"));
        Assert.Empty(await servis.OyunIncelemeleriAsync("Hades"));
        Assert.Empty(await servis.KatalogAsync());
    }
}
