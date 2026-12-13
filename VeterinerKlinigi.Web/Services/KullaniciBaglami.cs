using System.Security.Claims;
using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Servisler HttpContext'e bağlı olmasın diye "kim işlem yapıyor" bilgisini bu nesneyle alır.
// MVC, REST API ve MCP aynı şekilde ClaimsPrincipal'dan üretir.
public sealed record KullaniciBaglami(string KullaniciId, bool AdminMi, bool VeterinerMi)
{
    public static KullaniciBaglami Olustur(ClaimsPrincipal kullanici) =>
        new(kullanici.KullaniciId() ?? throw new InvalidOperationException("Giriş yapılmamış."),
            kullanici.IsInRole(Roller.Admin),
            kullanici.IsInRole(Roller.Veteriner));
}
