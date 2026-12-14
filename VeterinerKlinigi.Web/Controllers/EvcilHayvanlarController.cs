using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Models.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

// Giriş yapmış herkes girebilir; kimin neyi göreceğini YetkiYardimci belirler
[Authorize]
public class EvcilHayvanlarController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksFotografBoyutu = 2 * 1024 * 1024; // 2 MB

    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanlarController(ApplicationDbContext context, UserManager<IdentityUser> userManager, IWebHostEnvironment env)
    {
        _context = context;
        _userManager = userManager;
        _env = env;
    }

    // GET: /EvcilHayvanlar?ara=pamuk
    public async Task<IActionResult> Index(string? ara)
    {
        var sorgu = _context.GorulebilirHayvanlar(User).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(ara))
        {
            var aranan = ara.Trim();
            sorgu = sorgu.Where(h => h.Ad.Contains(aranan) || h.Tur.Contains(aranan) ||
                                     (h.Irk != null && h.Irk.Contains(aranan)));
        }

        var hayvanlar = await sorgu
            .Include(h => h.AsiKayitlari)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        ViewBag.Ara = ara;
        if (User.PersonelMi())
            ViewBag.Sahipler = await SahipEpostalariAsync(hayvanlar.Select(h => h.SahipId));

        return View(hayvanlar);
    }

    // GET: /EvcilHayvanlar/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        // Başkasının hayvanının id'si yazılırsa kayıt bulunamaz -> 404
        var hayvan = await _context.GorulebilirHayvanlar(User)
            .Include(h => h.AsiKayitlari)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        if (User.PersonelMi())
            ViewBag.SahipEposta = (await _userManager.FindByIdAsync(hayvan.SahipId))?.Email;
        ViewBag.Duzenleyebilir = User.IsInRole(Roller.Admin) || hayvan.SahipId == User.KullaniciId();

        // Randevu geçmişi ve muayene notları (hayvanı görebilen herkes görebilir)
        ViewBag.Randevular = await _context.Randevular
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvanId == hayvan.Id)
            .OrderByDescending(r => r.BaslangicZamani)
            .AsNoTracking()
            .ToListAsync();

        return View(hayvan);
    }

    // GET: /EvcilHayvanlar/Create
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Create()
    {
        return View(await SahipListesiAsync(new EvcilHayvanFormViewModel()));
    }

    // POST: /EvcilHayvanlar/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
    {
        await FormKontrolEtAsync(model);
        if (!ModelState.IsValid) return View(await SahipListesiAsync(model));

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad.Trim(),
            Tur = model.Tur,
            Irk = model.Irk?.Trim(),
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            // Üye her zaman kendi adına ekler; formdan gelen SahipId'ye sadece admin için bakılır
            SahipId = User.IsInRole(Roller.Admin) ? model.SahipId! : User.KullaniciId()!
        };
        if (model.Fotograf != null)
            hayvan.FotografYolu = await FotografKaydetAsync(model.Fotograf);

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    // GET: /EvcilHayvanlar/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await _context.DuzenlenebilirHayvanlar(User).AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            SahipId = hayvan.SahipId,
            MevcutFotograf = hayvan.FotografYolu
        };
        return View(await SahipListesiAsync(model));
    }

    // POST: /EvcilHayvanlar/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        var hayvan = await _context.DuzenlenebilirHayvanlar(User).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        await FormKontrolEtAsync(model);
        if (!ModelState.IsValid)
        {
            model.MevcutFotograf = hayvan.FotografYolu;
            return View(await SahipListesiAsync(model));
        }

        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk?.Trim();
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;
        if (User.IsInRole(Roller.Admin))
            hayvan.SahipId = model.SahipId!;

        if (model.Fotograf != null)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydetAsync(model.Fotograf);
        }
        else if (model.FotografiKaldir)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = null;
        }

        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    // GET: /EvcilHayvanlar/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await _context.DuzenlenebilirHayvanlar(User).AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        ViewBag.RandevuSayisi = await _context.Randevular.CountAsync(r => r.EvcilHayvanId == id);
        ViewBag.AsiSayisi = await _context.AsiKayitlari.CountAsync(a => a.EvcilHayvanId == id);
        return View(hayvan);
    }

    // POST: /EvcilHayvanlar/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await _context.DuzenlenebilirHayvanlar(User).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        if (await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = $"{hayvan.Ad} için randevu kayıtları olduğu için silinemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Aşı kayıtları ilişki gereği (cascade) birlikte silinir
        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        FotografSil(hayvan.FotografYolu);

        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ==================== YARDIMCILAR ====================

    private async Task FormKontrolEtAsync(EvcilHayvanFormViewModel model)
    {
        if (!EvcilHayvanFormViewModel.TurSecenekleri.Contains(model.Tur))
            ModelState.AddModelError(nameof(model.Tur), "Listeden bir tür seçin.");

        var bugun = HayvanYardimci.Bugun;
        if (model.DogumTarihi > bugun)
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        else if (model.DogumTarihi < bugun.AddYears(-50))
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi çok eski görünüyor.");

        if (model.Fotograf != null)
        {
            var uzanti = Path.GetExtension(model.Fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError(nameof(model.Fotograf), "Sadece JPG, PNG veya WEBP yükleyebilirsiniz.");
            else if (model.Fotograf.Length > MaksFotografBoyutu)
                ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");
        }

        // Admin sahibi seçmek zorunda ve seçilen kişi "Üye" olmalı
        if (User.IsInRole(Roller.Admin))
        {
            var sahip = string.IsNullOrEmpty(model.SahipId) ? null : await _userManager.FindByIdAsync(model.SahipId);
            if (sahip == null || !await _userManager.IsInRoleAsync(sahip, Roller.Uye))
                ModelState.AddModelError(nameof(model.SahipId), "Geçerli bir hayvan sahibi seçin.");
        }
    }

    private async Task<EvcilHayvanFormViewModel> SahipListesiAsync(EvcilHayvanFormViewModel model)
    {
        if (User.IsInRole(Roller.Admin))
        {
            var uyeler = await _userManager.GetUsersInRoleAsync(Roller.Uye);
            model.Sahipler = uyeler
                .OrderBy(u => u.Email)
                .Select(u => new SelectListItem(u.Email, u.Id, u.Id == model.SahipId))
                .ToList();
        }
        return model;
    }

    private async Task<Dictionary<string, string>> SahipEpostalariAsync(IEnumerable<string> idler)
    {
        var liste = idler.Distinct().ToList();
        return await _context.Users
            .Where(u => liste.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? "-");
    }

    private async Task<string> FotografKaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        // Dosya adını kullanıcıdan almıyoruz (güvenlik); rastgele ad veriyoruz
        var dosyaAdi = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        await using (var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi)))
        {
            await dosya.CopyToAsync(akis);
        }
        return $"/uploads/hayvanlar/{dosyaAdi}";
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith("/uploads/hayvanlar/")) return;
        var tamYol = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar", Path.GetFileName(yol));
        if (System.IO.File.Exists(tamYol)) System.IO.File.Delete(tamYol);
    }
}
