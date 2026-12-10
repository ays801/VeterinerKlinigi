using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class KliniklerController : Controller
{
    private readonly ApplicationDbContext _context;

    public KliniklerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /Klinikler
    public async Task<IActionResult> Index()
    {
        return View(await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync());
    }

    // GET: /Klinikler/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    // GET: /Klinikler/Create
    public IActionResult Create()
    {
        return View(new Klinik { AcilisSaati = new TimeOnly(9, 0), KapanisSaati = new TimeOnly(18, 0) });
    }

    // POST: /Klinikler/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        SaatleriKontrolEt(klinik);
        if (!ModelState.IsValid) return View(klinik);

        _context.Klinikler.Add(klinik);
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"'{klinik.Ad}' eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Klinikler/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    // POST: /Klinikler/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        if (id != klinik.Id) return NotFound();

        SaatleriKontrolEt(klinik);
        if (!ModelState.IsValid) return View(klinik);

        try
        {
            _context.Update(klinik);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Klinikler.AnyAsync(k => k.Id == klinik.Id)) return NotFound();
            throw;
        }

        TempData["Basari"] = $"'{klinik.Ad}' güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Klinikler/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    // POST: /Klinikler/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik != null)
        {
            _context.Klinikler.Remove(klinik);
            await _context.SaveChangesAsync();
            TempData["Basari"] = $"'{klinik.Ad}' silindi.";
        }
        return RedirectToAction(nameof(Index));
    }

    // Sunucu tarafı ek doğrulama: kapanış saati açılıştan sonra olmalı
    private void SaatleriKontrolEt(Klinik klinik)
    {
        if (klinik.KapanisSaati <= klinik.AcilisSaati)
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
    }
}
