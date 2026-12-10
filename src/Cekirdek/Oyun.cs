namespace Cekirdek;

public sealed record Oyun(string Ad, string Tur); // Oyun Kaydı

public sealed record Inceleme(string OyunAd, string OyuncuAd, int Puan); // İnceleme Kaydı