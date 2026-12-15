using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Models.Dto;

namespace VeterinerKlinigi.Web.Controllers.Api;

[Authorize(Roles = Roller.Admin)]
[Route("api/raporlar")]
public class RaporlarApiController : ApiTemelController
{
    private readonly ApplicationDbContext _db;

    public RaporlarApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // Hizmet türüne göre randevu sayısı ve ciro (ciro = tamamlanan randevuların ücret toplamı)
    [HttpGet("hizmetler")]
    public async Task<ActionResult<HizmetRaporuDto>> Hizmetler([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (baslangic != null && bitis != null && bitis < baslangic)
            return Problem(detail: "bitis, baslangic tarihinden önce olamaz.", statusCode: 400, title: "Geçersiz istek");

        // 1) Tarih aralığına göre filtre (veritabanında)
        var sorgu = _db.Randevular.AsNoTracking().AsQueryable();
        if (baslangic != null)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis != null)
        {
            var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < son);
        }

        var randevular = await sorgu
            .Select(r => new { r.HizmetId, r.Durum, r.Ucret })
            .ToListAsync();
        var hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();

        // 2) LINQ GroupBy ile hizmet bazında özet
        //    (SQLite decimal toplamayı desteklemediği için gruplama bellekte yapılıyor)
        var gruplar = randevular
            .GroupBy(r => r.HizmetId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var satirlar = hizmetler
            .Select(h =>
            {
                var liste = gruplar.GetValueOrDefault(h.Id) ?? new();
                return new HizmetRaporDto(
                    h.Id,
                    h.Ad,
                    ToplamRandevu: liste.Count,
                    Bekleyen: liste.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                    Onaylanan: liste.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                    Tamamlanan: liste.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                    ReddedilenVeyaIptal: liste.Count(r => r.Durum is RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi),
                    Ciro: liste.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret));
            })
            .OrderByDescending(s => s.ToplamRandevu)
            .ThenBy(s => s.HizmetAdi)
            .ToList();

        return Ok(new HizmetRaporuDto(
            baslangic, bitis,
            satirlar.Sum(s => s.ToplamRandevu),
            satirlar.Sum(s => s.Ciro),
            satirlar));
    }
}
