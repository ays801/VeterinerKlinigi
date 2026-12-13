using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Models.ViewModels;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

// Controller sadece ekranla ilgilenir; kuralların hepsi IRandevuService içinde
[Authorize]
public class RandevularController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly ApplicationDbContext _context;

    public RandevularController(IRandevuService randevuService, ApplicationDbContext context)
    {
        _randevuService = randevuService;
        _context = context;
    }

    // GET: /Randevular
    public async Task<IActionResult> Index()
    {
        var kullanici = KullaniciBaglami.Olustur(User);
        var randevular = await _randevuService.GorulebilirRandevular(kullanici)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .OrderByDescending(r => r.BaslangicZamani)
            .AsNoTracking()
            .ToListAsync();
        return View(randevular);
    }

    // GET: /Randevular/Yeni?EvcilHayvanId=1&HizmetId=2&Tarih=2026-12-14
    [HttpGet]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Yeni(RandevuAlViewModel model)
    {
        ModelState.Clear();   // sayfa ilk açılırken kırmızı uyarı gösterme
        return View(await HazirlaAsync(model));
    }

    // POST: /Randevular/Yeni
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Yeni(RandevuOlusturFormu form)
    {
        if (ModelState.IsValid)
        {
            var istek = new RandevuIstegi(
                form.EvcilHayvanId!.Value,
                form.HizmetId!.Value,
                form.VeterinerId!.Value,
                form.Tarih!.Value.ToDateTime(form.Saat!.Value));

            var sonuc = await _randevuService.OlusturAsync(KullaniciBaglami.Olustur(User), istek);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı. Veteriner onayladığında durumu 'Onaylandı' olacak.";
                return RedirectToAction(nameof(Index));
            }

            // Servisin açıkladığı neden kullanıcıya gösterilir (çakışma, müsaitlik vb.)
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = form.EvcilHayvanId,
            HizmetId = form.HizmetId,
            VeterinerId = form.VeterinerId,
            Tarih = form.Tarih ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            Saat = form.Saat
        };
        return View(await HazirlaAsync(model));
    }

    // Sayfadaki açılır listeleri ve uygun saatleri doldurur
    private async Task<RandevuAlViewModel> HazirlaAsync(RandevuAlViewModel model)
    {
        // Üye sadece kendi hayvanlarını, admin herkesin hayvanını görür
        model.Hayvanlar = (await _context.GorulebilirHayvanlar(User).OrderBy(h => h.Ad).AsNoTracking().ToListAsync())
            .Select(h => new SelectListItem($"{h.Ad} ({h.Tur})", h.Id.ToString()))
            .ToList();

        model.Hizmetler = (await _context.Hizmetler.OrderBy(h => h.Ad).AsNoTracking().ToListAsync())
            .Select(h => new SelectListItem($"{h.Ad} – {h.SureDakika} dk – {h.Ucret:N2} ₺", h.Id.ToString()))
            .ToList();

        if (model.HizmetId != null)
        {
            model.SeciliHizmet = await _context.Hizmetler
                .Include(h => h.Veterinerler)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == model.HizmetId);

            if (model.SeciliHizmet != null)
            {
                model.Veterinerler = model.SeciliHizmet.Veterinerler
                    .OrderBy(v => v.AdSoyad)
                    .Select(v => new SelectListItem(v.AdSoyad, v.Id.ToString(), v.Id == model.VeterinerId))
                    .ToList();

                if (model.Tarih >= DateOnly.FromDateTime(DateTime.Today))
                    model.UygunSaatler = await _randevuService.UygunSaatleriGetirAsync(model.HizmetId.Value, model.Tarih, model.VeterinerId);
            }
        }
        return model;
    }
}
