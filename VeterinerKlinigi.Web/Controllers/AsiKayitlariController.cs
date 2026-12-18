using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Models.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

// Aşı kaydını hayvanı görebilen herkes yönetebilir: sahibi, veteriner, admin
[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly ApplicationDbContext _context;

    public AsiKayitlariController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /AsiKayitlari/Create?hayvanId=5
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await _context.GorulebilirHayvanlar(User).AsNoTracking().FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null) return NotFound();

        return View(new AsiKaydiFormViewModel { EvcilHayvanId = hayvan.Id, HayvanAdi = hayvan.Ad });
    }

    // POST: /AsiKayitlari/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydiFormViewModel model)
    {
        var hayvan = await _context.GorulebilirHayvanlar(User).AsNoTracking().FirstOrDefaultAsync(h => h.Id == model.EvcilHayvanId);
        if (hayvan == null) return NotFound();

        TarihleriKontrolEt(model, hayvan.DogumTarihi);
        if (!ModelState.IsValid)
        {
            model.HayvanAdi = hayvan.Ad;
            return View(model);
        }

        _context.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi
        });
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{model.AsiAdi} aşısı kaydedildi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = hayvan.Id });
    }

    // GET: /AsiKayitlari/Edit/3
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await ErisilebilirAsiAsync(id);
        if (asi == null) return NotFound();

        return View(new AsiKaydiFormViewModel
        {
            Id = asi.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            HayvanAdi = asi.EvcilHayvan.Ad,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi
        });
    }

    // POST: /AsiKayitlari/Edit/3
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AsiKaydiFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        var asi = await ErisilebilirAsiAsync(id);
        if (asi == null) return NotFound();

        TarihleriKontrolEt(model, asi.EvcilHayvan.DogumTarihi);
        if (!ModelState.IsValid)
        {
            model.HayvanAdi = asi.EvcilHayvan.Ad;
            model.EvcilHayvanId = asi.EvcilHayvanId;
            return View(model);
        }

        // Kaydın hangi hayvana ait olduğu formdan değiştirilemez
        asi.AsiAdi = model.AsiAdi.Trim();
        asi.YapildigiTarih = model.YapildigiTarih;
        asi.SonrakiDozTarihi = model.SonrakiDozTarihi;
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    // GET: /AsiKayitlari/Delete/3
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await ErisilebilirAsiAsync(id);
        if (asi == null) return NotFound();
        return View(asi);
    }

    // POST: /AsiKayitlari/Delete/3
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await ErisilebilirAsiAsync(id);
        if (asi == null) return NotFound();

        var hayvanId = asi.EvcilHayvanId;
        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = hayvanId });
    }

    // ==================== YARDIMCILAR ====================

    // Aşı kaydını, sadece kullanıcının görebildiği bir hayvana aitse getirir
    private async Task<AsiKaydi?> ErisilebilirAsiAsync(int id)
    {
        var hayvanlar = _context.GorulebilirHayvanlar(User);
        return await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && hayvanlar.Any(h => h.Id == a.EvcilHayvanId));
    }

    private void TarihleriKontrolEt(AsiKaydiFormViewModel model, DateOnly dogumTarihi)
    {
        if (model.YapildigiTarih > HayvanYardimci.Bugun)
            ModelState.AddModelError(nameof(model.YapildigiTarih), "Yapıldığı tarih gelecekte olamaz.");
        else if (model.YapildigiTarih < dogumTarihi)
            ModelState.AddModelError(nameof(model.YapildigiTarih), $"Aşı, hayvanın doğum tarihinden ({dogumTarihi:dd.MM.yyyy}) önce yapılmış olamaz.");

        if (model.SonrakiDozTarihi != null && model.SonrakiDozTarihi <= model.YapildigiTarih)
            ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz, yapıldığı tarihten sonra olmalıdır.");
    }
}
