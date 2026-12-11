using System.Globalization;

namespace VeterinerKlinigi.Web.Helpers;

// Gün adlarını Türkçe yazar ve haftayı Pazartesi'den başlatır
public static class GunYardimci
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string Ad(DayOfWeek gun) => Tr.DateTimeFormat.GetDayName(gun);

    // Pazartesi = 0 ... Pazar = 6 (sıralama için)
    public static int Sira(DayOfWeek gun) => ((int)gun + 6) % 7;

    public static IEnumerable<DayOfWeek> Hafta =>
        Enumerable.Range(0, 7).Select(i => (DayOfWeek)((i + 1) % 7));
}
