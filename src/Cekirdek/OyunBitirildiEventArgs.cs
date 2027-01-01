namespace Cekirdek;

public sealed class OyunBitirildiEventArgs(string oyunAd, string oyuncuAd) : EventArgs
{
    public string OyunAd { get; } = oyunAd;

    public string OyuncuAd { get; } = oyuncuAd;
}
