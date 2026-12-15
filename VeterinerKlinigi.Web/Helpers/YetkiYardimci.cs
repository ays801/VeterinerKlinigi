using System.Security.Claims;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Helpers;

// Kim hangi evcil hayvanı görebilir / değiştirebilir? Kural tek yerde.
// MVC ClaimsPrincipal ile, servisler (API/MCP) KullaniciBaglami ile çağırır; ikisi de aynı kuralı kullanır.
public static class YetkiYardimci
{
    public static string? KullaniciId(this ClaimsPrincipal kullanici) =>
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

    public static bool PersonelMi(this ClaimsPrincipal kullanici) =>
        kullanici.IsInRole(Roller.Admin) || kullanici.IsInRole(Roller.Veteriner);

    // Görüntüleme: Admin ve Veteriner tüm hayvanları, üye sadece kendi hayvanlarını görür
    public static IQueryable<EvcilHayvan> GorulebilirHayvanlar(this ApplicationDbContext db, KullaniciBaglami kullanici)
    {
        if (kullanici.AdminMi || kullanici.VeterinerMi) return db.EvcilHayvanlar;
        var id = kullanici.KullaniciId;
        return db.EvcilHayvanlar.Where(h => h.SahipId == id);
    }

    public static IQueryable<EvcilHayvan> GorulebilirHayvanlar(this ApplicationDbContext db, ClaimsPrincipal kullanici) =>
        db.GorulebilirHayvanlar(KullaniciBaglami.Olustur(kullanici));

    // Hayvan bilgisini değiştirme/silme: Admin hepsini, üye sadece kendininkini
    public static IQueryable<EvcilHayvan> DuzenlenebilirHayvanlar(this ApplicationDbContext db, ClaimsPrincipal kullanici)
    {
        if (kullanici.IsInRole(Roller.Admin)) return db.EvcilHayvanlar;
        var id = kullanici.KullaniciId();
        return db.EvcilHayvanlar.Where(h => h.SahipId == id);
    }
}
