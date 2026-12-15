using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Models.Dto;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

[Authorize]
[Route("api/evcilhayvanlar")]
public class EvcilHayvanlarApiController : ApiTemelController
{
    private readonly IAsiService _asiService;

    public EvcilHayvanlarApiController(IAsiService asiService)
    {
        _asiService = asiService;
    }

    // GET /api/evcilhayvanlar/5/asilar
    // Aşı geçmişi + yaklaşan aşılar. Başkasının hayvanı istenirse 404.
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var sonuc = await _asiService.TakvimGetirAsync(Kullanici, id);
        if (!sonuc.Basarili) return HataSonucu(sonuc);
        return Ok(sonuc.Veri!.ToDto());
    }
}
