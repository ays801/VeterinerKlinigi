using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Models.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerlerController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Veterinerler  (herkes görebilir)
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .OrderBy(v => v.AdSoyad)
            .AsNoTracking()
            .ToListAsync();
        return View(veterinerler);
    }

    // GET: /Veterinerler/Details/5  (herkes görebilir)
    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        // Giriş e-postasını sadece admin görür
        if (User.IsInRole(Roller.Admin) && veteriner.KullaniciId != null)
            ViewBag.Email = (await _userManager.FindByIdAsync(veteriner.KullaniciId))?.Email;

        return View(veteriner);
    }

    // GET: /Veterinerler/Create
    public async Task<IActionResult> Create()
    {
        return View(await FormHazirlaAsync(new VeterinerFormViewModel()));
    }

    // POST: /Veterinerler/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni veteriner için şifre zorunludur.");
        if (await _userManager.FindByEmailAsync(model.Email) != null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kullanılıyor.");
        UzmanlikKontrolEt(model);

        if (!ModelState.IsValid) return View(await FormHazirlaAsync(model));

        // Kullanıcı hesabı ve veteriner kaydı birlikte oluşsun ya da hiçbiri oluşmasın
        await using var islem = await _context.Database.BeginTransactionAsync();

        var kullanici = new IdentityUser { UserName = model.Email, Email = model.Email, EmailConfirmed = true };
        if (!IdentitySonucu(await _userManager.CreateAsync(kullanici, model.Sifre!), nameof(model.Sifre)))
            return View(await FormHazirlaAsync(model));
        await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            Telefon = model.Telefon,
            UzmanlikAlani = string.Join(", ", model.SeciliUzmanliklar),
            KullaniciId = kullanici.Id,
            Hizmetler = await _context.Hizmetler
                .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
                .ToListAsync()
        };
        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();
        await islem.CommitAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi. Şimdi çalışma saatlerini tanımlayın.";
        return RedirectToAction(nameof(Musaitlik), new { id = veteriner.Id });
    }

    // GET: /Veterinerler/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        var kullanici = veteriner.KullaniciId != null
            ? await _userManager.FindByIdAsync(veteriner.KullaniciId)
            : null;

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            Telefon = veteriner.Telefon,
            Email = kullanici?.Email ?? string.Empty,
            SeciliUzmanliklar = veteriner.UzmanlikAlani
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList(),
            SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        return View(await FormHazirlaAsync(model));
    }

    // POST: /Veterinerler/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        var kullanici = veteriner.KullaniciId != null
            ? await _userManager.FindByIdAsync(veteriner.KullaniciId)
            : null;

        var ayniEpostali = await _userManager.FindByEmailAsync(model.Email);
        if (ayniEpostali != null && ayniEpostali.Id != kullanici?.Id)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi başka bir kullanıcıya ait.");
        if (kullanici == null && string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Bu veterinerin giriş hesabı yok. Hesap oluşturmak için şifre girin.");
        UzmanlikKontrolEt(model);

        if (!ModelState.IsValid) return View(await FormHazirlaAsync(model));

        await using var islem = await _context.Database.BeginTransactionAsync();

        if (kullanici == null)
        {
            // Hesabı olmayan veterinere hesap aç
            kullanici = new IdentityUser { UserName = model.Email, Email = model.Email, EmailConfirmed = true };
            if (!IdentitySonucu(await _userManager.CreateAsync(kullanici, model.Sifre!), nameof(model.Sifre)))
                return View(await FormHazirlaAsync(model));
            await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
            veteriner.KullaniciId = kullanici.Id;
        }
        else
        {
            // E-posta değiştiyse kullanıcı adını da değiştir
            if (!string.Equals(kullanici.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                if (!IdentitySonucu(await _userManager.SetEmailAsync(kullanici, model.Email), nameof(model.Email)) ||
                    !IdentitySonucu(await _userManager.SetUserNameAsync(kullanici, model.Email), nameof(model.Email)))
                    return View(await FormHazirlaAsync(model));
                kullanici.EmailConfirmed = true;
                await _userManager.UpdateAsync(kullanici);
            }

            // Şifre alanı doluysa şifreyi değiştir
            if (!string.IsNullOrWhiteSpace(model.Sifre))
            {
                await _userManager.RemovePasswordAsync(kullanici);
                if (!IdentitySonucu(await _userManager.AddPasswordAsync(kullanici, model.Sifre), nameof(model.Sifre)))
                    return View(await FormHazirlaAsync(model));
            }
        }

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.Telefon = model.Telefon;
        veteriner.UzmanlikAlani = string.Join(", ", model.SeciliUzmanliklar);

        // Hizmetler: seçilmeyenleri çıkar, yeni seçilenleri ekle
        var secili = model.SeciliHizmetIdleri.ToHashSet();
        foreach (var hizmet in veteriner.Hizmetler.Where(h => !secili.Contains(h.Id)).ToList())
            veteriner.Hizmetler.Remove(hizmet);

        var mevcut = veteriner.Hizmetler.Select(h => h.Id).ToHashSet();
        var eklenecekler = await _context.Hizmetler
            .Where(h => secili.Contains(h.Id) && !mevcut.Contains(h.Id))
            .ToListAsync();
        foreach (var hizmet in eklenecekler)
            veteriner.Hizmetler.Add(hizmet);

        await _context.SaveChangesAsync();
        await islem.CommitAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Veterinerler/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _context.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        ViewBag.RandevuSayisi = await _context.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    // POST: /Veterinerler/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu veterinere ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return RedirectToAction(nameof(Index));

        await using var islem = await _context.Database.BeginTransactionAsync();

        veteriner.Hizmetler.Clear();
        _context.MusaitlikSaatleri.RemoveRange(veteriner.MusaitlikSaatleri);
        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        // Giriş hesabını da sil
        if (veteriner.KullaniciId != null)
        {
            var kullanici = await _userManager.FindByIdAsync(veteriner.KullaniciId);
            if (kullanici != null) await _userManager.DeleteAsync(kullanici);
        }

        await islem.CommitAsync();
        TempData["Basari"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ==================== MÜSAİTLİK SAATLERİ ====================

    // GET: /Veterinerler/Musaitlik/5
    public async Task<IActionResult> Musaitlik(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.MusaitlikSaatleri)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        return View(new MusaitlikSayfaViewModel
        {
            Veteriner = veteriner,
            Klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
            Yeni = new MusaitlikEkleViewModel { VeterinerId = id }
        });
    }

    // POST: /Veterinerler/MusaitlikEkle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle([Bind(Prefix = "Yeni")] MusaitlikEkleViewModel yeni)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == yeni.VeterinerId);
        if (veteriner == null) return NotFound();

        var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync();

        if (yeni.BitisSaati <= yeni.BaslangicSaati)
        {
            ModelState.AddModelError("Yeni.BitisSaati", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }
        else
        {
            // Klinik çalışma saatlerinin dışına taşmasın
            if (klinik != null && (yeni.BaslangicSaati < klinik.AcilisSaati || yeni.BitisSaati > klinik.KapanisSaati))
                ModelState.AddModelError(string.Empty,
                    $"Saatler klinik çalışma saatleri ({klinik.AcilisSaati:HH:mm} – {klinik.KapanisSaati:HH:mm}) içinde olmalıdır.");

            // Aynı gündeki başka bir aralıkla çakışmasın
            var cakisan = veteriner.MusaitlikSaatleri.FirstOrDefault(m =>
                m.Gun == yeni.Gun &&
                yeni.BaslangicSaati < m.BitisSaati &&
                m.BaslangicSaati < yeni.BitisSaati);
            if (cakisan != null)
                ModelState.AddModelError(string.Empty,
                    $"{GunYardimci.Ad(yeni.Gun)} günündeki {cakisan.BaslangicSaati:HH:mm} – {cakisan.BitisSaati:HH:mm} aralığıyla çakışıyor.");
        }

        if (!ModelState.IsValid)
            return View("Musaitlik", new MusaitlikSayfaViewModel { Veteriner = veteriner, Klinik = klinik, Yeni = yeni });

        _context.MusaitlikSaatleri.Add(new MusaitlikSaati
        {
            VeterinerId = veteriner.Id,
            Gun = yeni.Gun,
            BaslangicSaati = yeni.BaslangicSaati,
            BitisSaati = yeni.BitisSaati
        });
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{GunYardimci.Ad(yeni.Gun)} {yeni.BaslangicSaati:HH:mm} – {yeni.BitisSaati:HH:mm} eklendi.";
        return RedirectToAction(nameof(Musaitlik), new { id = veteriner.Id });
    }

    // POST: /Veterinerler/MusaitlikSil/12
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var dilim = await _context.MusaitlikSaatleri.FindAsync(id);
        if (dilim == null) return NotFound();

        var veterinerId = dilim.VeterinerId;
        _context.MusaitlikSaatleri.Remove(dilim);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Musaitlik), new { id = veterinerId });
    }

    // ==================== YARDIMCILAR ====================

    private async Task<VeterinerFormViewModel> FormHazirlaAsync(VeterinerFormViewModel model)
    {
        model.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).AsNoTracking().ToListAsync();
        return model;
    }

    private void UzmanlikKontrolEt(VeterinerFormViewModel model)
    {
        model.SeciliUzmanliklar = model.SeciliUzmanliklar
            .Where(u => VeterinerFormViewModel.UzmanlikSecenekleri.Contains(u))
            .ToList();
        if (model.SeciliUzmanliklar.Count == 0)
            ModelState.AddModelError(nameof(model.SeciliUzmanliklar), "En az bir uzmanlık alanı seçin.");
    }

    private bool IdentitySonucu(IdentityResult sonuc, string alan)
    {
        foreach (var hata in sonuc.Errors)
            ModelState.AddModelError(alan, hata.Description);
        return sonuc.Succeeded;
    }
}
