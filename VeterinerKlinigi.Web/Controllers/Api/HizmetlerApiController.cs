using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models.Dto;

namespace VeterinerKlinigi.Web.Controllers.Api;

[Route("api/hizmetler")]
public class HizmetlerApiController : ApiTemelController
{
    private readonly ApplicationDbContext _db;

    public HizmetlerApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /api/hizmetler?maksUcret=1000
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele([FromQuery] decimal? maksUcret)
    {
        var hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();

        // LINQ ile filtreleme (SQLite decimal karşılaştırmasını desteklemediği için bellekte)
        if (maksUcret != null)
            hizmetler = hizmetler.Where(h => h.Ucret <= maksUcret).ToList();

        return Ok(hizmetler.Select(h => h.ToDto()).ToList());
    }

    // GET /api/hizmetler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null)
            return Problem(detail: $"{id} numaralı hizmet bulunamadı.", statusCode: 404, title: "Bulunamadı");
        return Ok(hizmet.ToDto());
    }
}
