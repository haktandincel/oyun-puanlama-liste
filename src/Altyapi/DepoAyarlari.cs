namespace Altyapi;

// appsettings.json dosyasındaki "Depo" bölümü bu sınıfa bağlanır.
public sealed class DepoAyarlari
{
    // Kayıt dosyalarının yazılacağı klasör, çalışma klasörüne göre
    public string Klasor { get; set; } = "veri";

    // İlk açılışta oyun kataloğu boşsa yüklenecek başlangıç JSON dosyası
    public string? BaslangicKatalogDosyasi { get; set; }
}
