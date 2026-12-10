using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace Cekirdek;

public sealed class IncelemeServis(
    IDepo<Oyun> oyunlar,
    IDepo<OyunKaydi> kayitlar,
    IDepo<Inceleme> incelemeler,
    IOptions<PuanlamaAyarlari> ayarlar,
    ILogger<IncelemeServis> gunluk
) 

{

    public const int EnKucukPuan = 1;
    public const int EnBuyukPuan = 10;

}