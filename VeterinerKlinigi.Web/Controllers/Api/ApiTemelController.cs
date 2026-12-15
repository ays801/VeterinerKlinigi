using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

// Tüm API controller'larının ortak tabanı
[ApiController]
[Produces("application/json")]
public abstract class ApiTemelController : ControllerBase
{
    protected KullaniciBaglami Kullanici => KullaniciBaglami.Olustur(User);

    // Servisin hata türünü doğru HTTP koduna çevirir (RFC 7807 ProblemDetails gövdesiyle)
    protected ObjectResult HataSonucu(IslemSonucu sonuc) => sonuc.HataTuru switch
    {
        HataTuru.Bulunamadi => Problem(detail: sonuc.Hata, statusCode: StatusCodes.Status404NotFound, title: "Bulunamadı"),
        HataTuru.Cakisma => Problem(detail: sonuc.Hata, statusCode: StatusCodes.Status409Conflict, title: "Çakışma"),
        _ => Problem(detail: sonuc.Hata, statusCode: StatusCodes.Status400BadRequest, title: "Geçersiz istek")
    };
}
