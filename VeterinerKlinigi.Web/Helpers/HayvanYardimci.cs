namespace VeterinerKlinigi.Web.Helpers;

public static class HayvanYardimci
{
    public static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    // "2 yaş 3 ay", "5 aylık", "3 haftalık"
    public static string Yas(DateOnly dogum)
    {
        var bugun = Bugun;
        var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month;
        if (bugun.Day < dogum.Day) ay--;
        if (ay < 1) return $"{Math.Max(0, (bugun.DayNumber - dogum.DayNumber) / 7)} haftalık";
        if (ay < 12) return $"{ay} aylık";
        return ay % 12 == 0 ? $"{ay / 12} yaş" : $"{ay / 12} yaş {ay % 12} ay";
    }

    public static string Emoji(string tur) => tur switch
    {
        "Kedi" => "🐱",
        "Köpek" => "🐶",
        "Kuş" => "🐦",
        "Tavşan" => "🐰",
        "Hamster" => "🐹",
        "Balık" => "🐟",
        "Sürüngen" => "🦎",
        _ => "🐾"
    };

    // Bir sonraki doz tarihine göre aşı durumu ve Bootstrap rengi
    public static (string Metin, string Renk) AsiDurumu(DateOnly? sonrakiDoz)
    {
        if (sonrakiDoz == null) return ("Tamamlandı", "secondary");
        var bugun = Bugun;
        if (sonrakiDoz < bugun) return ("Gecikti", "danger");
        if (sonrakiDoz <= bugun.AddDays(30)) return ("Yaklaşıyor", "warning");
        return ("Planlandı", "success");
    }
}
