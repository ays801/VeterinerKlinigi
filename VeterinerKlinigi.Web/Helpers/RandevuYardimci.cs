using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Helpers;

public static class RandevuYardimci
{
    public static (string Metin, string Renk) Durum(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => ("Bekliyor", "warning"),
        RandevuDurumu.Onaylandi => ("Onaylandı", "success"),
        RandevuDurumu.Reddedildi => ("Reddedildi", "danger"),
        RandevuDurumu.Tamamlandi => ("Tamamlandı", "primary"),
        RandevuDurumu.IptalEdildi => ("İptal Edildi", "secondary"),
        _ => (durum.ToString(), "light")
    };
}
