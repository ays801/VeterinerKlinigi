using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Models.Dto;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

[Authorize]
[Route("api/randevular")]
public class RandevularApiController : ApiTemelController
{
    private readonly IRandevuService _randevuService;

    public RandevularApiController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    // GET /api/randevular?durum=Bekliyor&baslangic=2026-12-01&bitis=2026-12-31
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(
        [FromQuery] RandevuDurumu? durum, [FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (baslangic != null && bitis != null && bitis < baslangic)
            return Problem(detail: "bitis, baslangic tarihinden önce olamaz.", statusCode: 400, title: "Geçersiz istek");

        var sorgu = _randevuService.GorulebilirRandevular(Kullanici);

        // LINQ filtreleri (SQL WHERE)
        if (durum != null)
            sorgu = sorgu.Where(r => r.Durum == durum);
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
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .OrderBy(r => r.BaslangicZamani)
            .AsNoTracking()
            .ToListAsync();

        return Ok(randevular.Select(r => r.ToDto()).ToList());
    }

    // GET /api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _randevuService.GorulebilirRandevular(Kullanici)
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
            return Problem(detail: $"{id} numaralı randevu bulunamadı.", statusCode: 404, title: "Bulunamadı");
        return Ok(randevu.ToDto());
    }

    // POST /api/randevular   -> 201 Created (+ Location başlığı)
    // Çakışma varsa 409, geçersizse 400, hayvan/hizmet/hekim yoksa 404
    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
    {
        var istek = new RandevuIstegi(dto.EvcilHayvanId!.Value, dto.HizmetId!.Value, dto.VeterinerId!.Value, dto.Baslangic!.Value);
        var sonuc = await _randevuService.OlusturAsync(Kullanici, istek);
        if (!sonuc.Basarili) return HataSonucu(sonuc);

        var randevu = await _randevuService.GorulebilirRandevular(Kullanici)
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .AsNoTracking()
            .FirstAsync(r => r.Id == sonuc.Veri!.Id);

        return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, randevu.ToDto());
    }

    // PUT /api/randevular/5   -> 200 (güncel randevu) / 400 / 404 / 409
    // Hizmet, hekim, tarih/saat değişir; aynı kurallar uygulanır ve randevu tekrar "Bekliyor" olur
    [HttpPut("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Guncelle(int id, [FromBody] RandevuGuncelleDto dto)
    {
        var istek = new RandevuIstegi(0, dto.HizmetId!.Value, dto.VeterinerId!.Value, dto.Baslangic!.Value);
        var sonuc = await _randevuService.GuncelleAsync(Kullanici, id, istek);
        if (!sonuc.Basarili) return HataSonucu(sonuc);
        return await Getir(id);
    }

    // DELETE /api/randevular/5   -> 204 (sadece admin; diğerleri için 404)
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _randevuService.SilAsync(Kullanici, id);
        if (!sonuc.Basarili) return HataSonucu(sonuc);
        return NoContent();
    }

    // PATCH /api/randevular/5/durum   { "durum": "Onaylandi" }  -> 204 No Content
    [HttpPatch("{id:int}/durum")]
    public async Task<IActionResult> DurumDegistir(int id, [FromBody] DurumDegistirDto dto)
    {
        var sonuc = await _randevuService.DurumDegistirAsync(Kullanici, id, dto.Durum!.Value);
        if (!sonuc.Basarili) return HataSonucu(sonuc);
        return NoContent();
    }
}
