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

    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    // GET: /Randevular?filtre=bekleyen
    public async Task<IActionResult> Index(string filtre = "yaklasan")
    {
        if (!RandevuListeViewModel.Filtreler.Any(f => f.Kod == filtre)) filtre = "yaklasan";

        var kullanici = KullaniciBaglami.Olustur(User);
        var temel = _randevuService.GorulebilirRandevular(kullanici);
        var simdi = DateTime.Now;

        // LINQ ile filtreleme
        IQueryable<Randevu> Filtrele(string f) => f switch
        {
            "bekleyen" => temel.Where(r => r.Durum == RandevuDurumu.Bekliyor),
            "gecmis" => temel.Where(r => r.BaslangicZamani < simdi || !AktifDurumlar.Contains(r.Durum)),
            "tumu" => temel,
            _ => temel.Where(r => r.BaslangicZamani >= simdi && AktifDurumlar.Contains(r.Durum))
        };

        IQueryable<Randevu> sorgu = Filtrele(filtre)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner);
        sorgu = filtre is "gecmis" or "tumu"
            ? sorgu.OrderByDescending(r => r.BaslangicZamani)
            : sorgu.OrderBy(r => r.BaslangicZamani);

        var model = new RandevuListeViewModel
        {
            Filtre = filtre,
            Randevular = await sorgu.AsNoTracking().ToListAsync()
        };
        foreach (var (kod, _) in RandevuListeViewModel.Filtreler)
            model.Sayilar[kod] = await Filtrele(kod).CountAsync();

        if (User.PersonelMi())
        {
            var sahipIdleri = model.Randevular.Select(r => r.EvcilHayvan.SahipId).Distinct().ToList();
            model.Sahipler = await _context.Users
                .Where(u => sahipIdleri.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.Email ?? "-");
        }

        return View(model);
    }

    // GET: /Randevular/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var kullanici = KullaniciBaglami.Olustur(User);

        // Sadece görebileceği randevulardan aranır; başkasınınki 404 döner
        var randevu = await _randevuService.GorulebilirRandevular(kullanici)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        var model = new RandevuDetayViewModel
        {
            Randevu = randevu,
            Islemler = _randevuService.IzinliIslemler(kullanici, randevu)
        };
        if (User.PersonelMi())
            model.SahipEposta = (await _context.Users.FindAsync(randevu.EvcilHayvan.SahipId))?.Email;

        return View(model);
    }

    // ==================== DEĞİŞTİRME VE SİLME ====================

    // GET: /Randevular/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await DuzenlenecekRandevuAsync(id);
        if (randevu == null) return NotFound();
        if (!_randevuService.IzinliIslemler(KullaniciBaglami.Olustur(User), randevu).Duzenleyebilir)
        {
            TempData["Hata"] = "Bu randevu artık değiştirilemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var model = new RandevuDuzenleViewModel
        {
            Id = randevu.Id,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.BaslangicZamani),
            Saat = TimeOnly.FromDateTime(randevu.BaslangicZamani)
        };
        return View(await DuzenleHazirlaAsync(model, randevu));
    }

    // POST: /Randevular/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuDuzenleViewModel model)
    {
        if (id != model.Id) return NotFound();
        var randevu = await DuzenlenecekRandevuAsync(id);
        if (randevu == null) return NotFound();

        if (ModelState.IsValid)
        {
            var istek = new RandevuIstegi(randevu.EvcilHayvanId, model.HizmetId!.Value, model.VeterinerId!.Value,
                model.Tarih!.Value.ToDateTime(model.Saat!.Value));
            var sonuc = await _randevuService.GuncelleAsync(KullaniciBaglami.Olustur(User), id, istek);
            if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu değiştirildi. Veteriner onaylayana kadar durumu 'Bekliyor'.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        return View(await DuzenleHazirlaAsync(model, randevu));
    }

    // POST: /Randevular/Sil/5  (sadece admin)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _randevuService.SilAsync(KullaniciBaglami.Olustur(User), id);
        if (!sonuc.Basarili) return NotFound();
        TempData["Basari"] = $"#{id} numaralı randevu kalıcı olarak silindi.";
        return RedirectToAction(nameof(Index), new { filtre = "tumu" });
    }

    private Task<Randevu?> DuzenlenecekRandevuAsync(int id) =>
        _randevuService.GorulebilirRandevular(KullaniciBaglami.Olustur(User))
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

    private async Task<RandevuDuzenleViewModel> DuzenleHazirlaAsync(RandevuDuzenleViewModel model, Randevu randevu)
    {
        model.Randevu = randevu;
        model.Hizmetler = (await _context.Hizmetler.OrderBy(h => h.Ad).AsNoTracking().ToListAsync())
            .Select(h => new SelectListItem($"{h.Ad} – {h.SureDakika} dk – {h.Ucret:N2} ₺", h.Id.ToString()))
            .ToList();
        model.Veterinerler = (await _context.Veterinerler.Include(v => v.Hizmetler).OrderBy(v => v.AdSoyad).AsNoTracking().ToListAsync())
            .Select(v => new SelectListItem($"{v.AdSoyad} ({string.Join(", ", v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad))})", v.Id.ToString()))
            .ToList();
        return model;
    }

    // ==================== DURUM İŞLEMLERİ (hepsi servise gider) ====================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Onayla(int id, string? donus) =>
        DurumDegistirAsync(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.", donus);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reddet(int id, string? donus) =>
        DurumDegistirAsync(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.", donus);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Tamamla(int id, string? donus) =>
        DurumDegistirAsync(id, RandevuDurumu.Tamamlandi, "Randevu tamamlandı olarak işaretlendi.", donus);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Iptal(int id, string? donus) =>
        DurumDegistirAsync(id, RandevuDurumu.IptalEdildi, "Randevu iptal edildi.", donus);

    // POST: /Randevular/MuayeneNotu/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(int id, string? muayeneNotu)
    {
        var sonuc = await _randevuService.MuayeneNotuKaydetAsync(KullaniciBaglami.Olustur(User), id, muayeneNotu ?? string.Empty);
        if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();

        if (sonuc.Basarili) TempData["Basari"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<IActionResult> DurumDegistirAsync(int id, RandevuDurumu yeniDurum, string basariMesaji, string? donus)
    {
        var sonuc = await _randevuService.DurumDegistirAsync(KullaniciBaglami.Olustur(User), id, yeniDurum);
        if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();

        if (sonuc.Basarili) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;

        // Listeden gelindiyse listeye dön (sadece site içi adreslere)
        if (!string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus)) return LocalRedirect(donus);
        return RedirectToAction(nameof(Detay), new { id });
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
