namespace Cekirdek;

public sealed class OyunSiralamayaGirdiEventArgs(string oyunAd, int incelemeSayisi, double ortalamaPuan) : EventArgs
{
    public string OyunAd { get; } = oyunAd;

    public int IncelemeSayisi { get; } = incelemeSayisi;

    public double OrtalamaPuan { get; } = ortalamaPuan;
}
