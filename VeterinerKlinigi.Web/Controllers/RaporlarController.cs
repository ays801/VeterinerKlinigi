using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers;

// Sayfa boş gelir; veriler tarayıcıdan /api/raporlar/hizmetler çağrılarak doldurulur
[Authorize(Roles = Roller.Admin)]
public class RaporlarController : Controller
{
    public IActionResult Index() => View();
}
