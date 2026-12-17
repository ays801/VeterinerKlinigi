namespace VeterinerKlinigi.Web.Models.ViewModels;

public record YaklasanAsiSatiri(int HayvanId, string HayvanAdi, string Tur, string AsiAdi, DateOnly SonrakiDoz);

public class AdminPanelViewModel
{
    public int UyeSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int BekleyenRandevu { get; set; }
    public decimal AylikCiro { get; set; }
    public int AylikTamamlanan { get; set; }
    public List<Randevu> BugunkuRandevular { get; set; } = new();
    public List<YaklasanAsiSatiri> YaklasanAsilar { get; set; } = new();
}

public record KullaniciSatiri(string Id, string Email, IList<string> Roller, int HayvanSayisi, bool McpTokenVar);
