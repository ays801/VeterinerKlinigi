using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models.Dto;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

[Route("api/veterinerler")]
public class VeterinerlerApiController : ApiTemelController
{
    private readonly ApplicationDbContext _db;
    private readonly IRandevuService _randevuService;

    public VeterinerlerApiController(ApplicationDbContext db, IRandevuService randevuService)
    {
        _db = db;
        _randevuService = randevuService;
    }

    // GET /api/veterinerler                      -> tüm veteriner hekimler
    // GET /api/veterinerler?uzmanlik=Cerrahi     -> uzmanlığa göre
    // GET /api/veterinerler?hizmetId=3           -> bu hizmeti verenler
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
    {
        var sorgu = _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsNoTracking()
            .AsQueryable();

        // LINQ filtreleri veritabanında (SQL WHERE) çalışır
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.UzmanlikAlani.Contains(uzmanlik.Trim()));
        if (hizmetId != null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        var veterinerler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
        return Ok(veterinerler.Select(v => v.ToDto()).ToList());
    }

    // GET /api/veterinerler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
            return Problem(detail: $"{id} numaralı veteriner bulunamadı.", statusCode: 404, title: "Bulunamadı");
        return Ok(veteriner.ToDto());
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-16
    // Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saatlerini getirir
    [HttpGet("uygun")]
    public async Task<ActionResult<UygunSaatlerDto>> Uygun([FromQuery] int? hizmetId, [FromQuery] DateOnly? tarih, [FromQuery] int? veterinerId)
    {
        if (hizmetId == null || tarih == null)
            return Problem(detail: "hizmetId ve tarih (yyyy-MM-dd) parametreleri zorunludur.", statusCode: 400, title: "Geçersiz istek");
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return Problem(detail: "Geçmiş bir tarih için uygun saat sorgulanamaz.", statusCode: 400, title: "Geçersiz istek");

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null)
            return Problem(detail: $"{hizmetId} numaralı hizmet bulunamadı.", statusCode: 404, title: "Bulunamadı");

        // Kural servis katmanında; MVC sayfası ve MCP de aynı metodu kullanır
        var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmet.Id, tarih.Value, veterinerId);

        var veterinerler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new UygunVeterinerDto(g.Key.VeterinerId, g.Key.VeterinerAdi,
                g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .OrderBy(v => v.VeterinerAdi)
            .ToList();

        return Ok(new UygunSaatlerDto(hizmet.Id, hizmet.Ad, hizmet.SureDakika, tarih.Value, veterinerler));
    }
}
