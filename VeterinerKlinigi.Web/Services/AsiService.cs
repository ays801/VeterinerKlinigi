using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Bir hayvanın aşı geçmişi ve her aşının bir sonraki dozu
public record AsiTakvimi(EvcilHayvan Hayvan, List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan);

public interface IAsiService
{
    Task<IslemSonucu<AsiTakvimi>> TakvimGetirAsync(KullaniciBaglami kullanici, int hayvanId);

    // MCP asistanı hayvanı adıyla sorar: "Pamuk'un aşısı ne zaman?"
    Task<IslemSonucu<AsiTakvimi>> TakvimGetirAsync(KullaniciBaglami kullanici, string hayvanAdi);
}

public class AsiService : IAsiService
{
    private readonly ApplicationDbContext _db;

    public AsiService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IslemSonucu<AsiTakvimi>> TakvimGetirAsync(KullaniciBaglami kullanici, int hayvanId)
    {
        var hayvan = await _db.GorulebilirHayvanlar(kullanici)
            .Include(h => h.AsiKayitlari)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hayvanId);

        return hayvan == null
            ? IslemSonucu<AsiTakvimi>.Basarisiz("Evcil hayvan bulunamadı.", HataTuru.Bulunamadi)
            : IslemSonucu<AsiTakvimi>.Tamam(TakvimOlustur(hayvan));
    }

    public async Task<IslemSonucu<AsiTakvimi>> TakvimGetirAsync(KullaniciBaglami kullanici, string hayvanAdi)
    {
        var ad = (hayvanAdi ?? string.Empty).Trim();
        if (ad.Length == 0)
            return IslemSonucu<AsiTakvimi>.Basarisiz("Hayvan adı boş olamaz.");

        // Sadece kullanıcının görebildiği hayvanlar arasında, büyük/küçük harf duyarsız arar
        var adaylar = (await _db.GorulebilirHayvanlar(kullanici)
                .Include(h => h.AsiKayitlari)
                .AsNoTracking()
                .ToListAsync())
            .Where(h => string.Equals(h.Ad, ad, StringComparison.CurrentCultureIgnoreCase))
            .ToList();

        if (adaylar.Count == 0)
            return IslemSonucu<AsiTakvimi>.Basarisiz($"'{ad}' adında bir evcil hayvan bulunamadı.", HataTuru.Bulunamadi);
        if (adaylar.Count > 1)
            return IslemSonucu<AsiTakvimi>.Basarisiz(
                $"'{ad}' adında {adaylar.Count} hayvan var (Id: {string.Join(", ", adaylar.Select(h => h.Id))}). Lütfen hayvan Id'si ile sorun.");

        return IslemSonucu<AsiTakvimi>.Tamam(TakvimOlustur(adaylar[0]));
    }

    private static AsiTakvimi TakvimOlustur(EvcilHayvan hayvan)
    {
        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .ToList();

        // Her aşının EN SON yapılan kaydına bakılır; onun sonraki dozu varsa "yaklaşan" listesine girer.
        // (Eski kayıtların sonraki doz tarihleri, aşı tekrar yapıldıysa artık geçerli değildir.)
        var yaklasan = hayvan.AsiKayitlari
            .GroupBy(a => a.AsiAdi.Trim().ToLowerInvariant())
            .Select(g => g.OrderByDescending(a => a.YapildigiTarih).First())
            .Where(a => a.SonrakiDozTarihi != null)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToList();

        return new AsiTakvimi(hayvan, gecmis, yaklasan);
    }
}
