namespace Cekirdek;

// appsettings.json dosyasındaki "Puanlama" bölümü bu sınıfa bağlanır.
public sealed class PuanlamaAyarlari
{
    // Bir oyunun puan sıralamasına girebilmesi için gereken en az inceleme sayısı.
    public int MinimumInceleme { get; set; } = 2;
}
