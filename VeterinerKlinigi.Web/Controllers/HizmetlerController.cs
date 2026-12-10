using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers;

// Ekleme / düzenleme / silme sadece Admin'e açık
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetlerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /Hizmetler  (herkes görebilir)
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    // GET: /Hizmetler/Details/5  (herkes görebilir)
    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var hizmet = await _context.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    // GET: /Hizmetler/Create
    public IActionResult Create()
    {
        return View(new Hizmet { SureDakika = 30 });
    }

    // POST: /Hizmetler/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (await _context.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu isimde bir hizmet zaten var.");

        if (!ModelState.IsValid) return View(hizmet);

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Hizmetler/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    // POST: /Hizmetler/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (id != hizmet.Id) return NotFound();

        if (await _context.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad && h.Id != hizmet.Id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu isimde bir hizmet zaten var.");

        if (!ModelState.IsValid) return View(hizmet);

        try
        {
            _context.Update(hizmet);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Hizmetler.AnyAsync(h => h.Id == hizmet.Id)) return NotFound();
            throw;
        }

        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Hizmetler/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();

        ViewBag.RandevuSayisi = await _context.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    // POST: /Hizmetler/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // Randevusu olan hizmet silinemez (Restrict ilişkisi)
        if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var hizmet = await _context.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet != null)
        {
            hizmet.Veterinerler.Clear();   // veteriner-hizmet bağlantılarını kaldır
            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();
            TempData["Basari"] = $"'{hizmet.Ad}' hizmeti silindi.";
        }
        return RedirectToAction(nameof(Index));
    }
}
