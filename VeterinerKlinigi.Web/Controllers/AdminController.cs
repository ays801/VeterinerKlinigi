using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Models.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

// Admin paneli: özet bilgiler ve tüm yönetim sayfalarına giriş
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // GET: /Admin
    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        var bugunDate = DateOnly.FromDateTime(bugun);

        // Bu ay tamamlanan randevular (ciro bellekte toplanır: SQLite decimal SUM desteklemez)
        var buAyTamamlanan = await _db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi && r.BaslangicZamani >= ayBasi && r.BaslangicZamani < ayBasi.AddMonths(1))
            .Select(r => r.Ucret)
            .ToListAsync();

        // Her hayvanın her aşısının EN SON kaydına bakılır; sonraki dozu 14 gün içinde olan veya geçmiş olanlar
        var asilar = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).AsNoTracking().ToListAsync();
        var yaklasan = asilar
            .GroupBy(a => new { a.EvcilHayvanId, Ad = a.AsiAdi.Trim().ToLowerInvariant() })
            .Select(g => g.OrderByDescending(a => a.YapildigiTarih).First())
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi <= bugunDate.AddDays(14))
            .OrderBy(a => a.SonrakiDozTarihi)
            .Take(10)
            .Select(a => new YaklasanAsiSatiri(a.EvcilHayvanId, a.EvcilHayvan.Ad, a.EvcilHayvan.Tur, a.AsiAdi, a.SonrakiDozTarihi!.Value))
            .ToList();

        var model = new AdminPanelViewModel
        {
            UyeSayisi = (await _userManager.GetUsersInRoleAsync(Roller.Uye)).Count,
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            HayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            HizmetSayisi = await _db.Hizmetler.CountAsync(),
            BekleyenRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            AylikTamamlanan = buAyTamamlanan.Count,
            AylikCiro = buAyTamamlanan.Sum(),
            BugunkuRandevular = await _db.Randevular
                .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
                .Where(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < bugun.AddDays(1))
                .OrderBy(r => r.BaslangicZamani)
                .AsNoTracking()
                .ToListAsync(),
            YaklasanAsilar = yaklasan
        };
        return View(model);
    }

    // GET: /Admin/Kullanicilar
    public async Task<IActionResult> Kullanicilar()
    {
        var kullanicilar = await _db.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();
        var hayvanSayilari = await _db.EvcilHayvanlar
            .GroupBy(h => h.SahipId)
            .Select(g => new { SahipId = g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(x => x.SahipId, x => x.Sayi);
        var tokenSahipleri = await _db.UserTokens
            .Where(t => t.LoginProvider == "VeterinerMcp" && t.Name == "AnahtarHash")
            .Select(t => t.UserId)
            .ToListAsync();

        var satirlar = new List<KullaniciSatiri>();
        foreach (var k in kullanicilar)
        {
            satirlar.Add(new KullaniciSatiri(
                k.Id,
                k.Email ?? k.UserName ?? "-",
                await _userManager.GetRolesAsync(k),
                hayvanSayilari.GetValueOrDefault(k.Id),
                tokenSahipleri.Contains(k.Id)));
        }
        return View(satirlar);
    }
}
