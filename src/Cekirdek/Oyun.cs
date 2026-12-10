namespace Cekirdek;

public sealed record Oyun(string Ad, string Tur); // Oyun Kaydı

public sealed record Inceleme(string OyunAd, string OyuncuAd, int Puan); // İnceleme Kaydı

public sealed record OyunKaydi(string OyunAd, string OyuncuAd, OyunDurumu Durum);
