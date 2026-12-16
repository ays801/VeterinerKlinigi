using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

// Kullanıcı kendi MCP token'ını burada oluşturur / iptal eder
[Authorize]
public class McpErisimController : Controller
{
    private readonly IMcpTokenService _tokenService;
    private readonly UserManager<IdentityUser> _userManager;

    public McpErisimController(IMcpTokenService tokenService, UserManager<IdentityUser> userManager)
    {
        _tokenService = tokenService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        ViewBag.Bilgi = await _tokenService.BilgiGetirAsync(kullanici);
        ViewBag.YeniToken = TempData["YeniToken"] as string;   // sadece bir kez gösterilir
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        TempData["YeniToken"] = await _tokenService.YeniTokenOlusturAsync(kullanici);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        await _tokenService.IptalEtAsync(kullanici);
        TempData["Basari"] = "MCP token'ı iptal edildi. Bu token'la bağlanan istemciler artık erişemez.";
        return RedirectToAction(nameof(Index));
    }
}
