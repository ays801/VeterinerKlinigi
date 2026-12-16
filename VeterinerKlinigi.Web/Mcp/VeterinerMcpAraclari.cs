using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Models.Dto;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Mcp;

// Yapay zekâ asistanının çağırabileceği araçlar.
// Kurallar burada YAZILMAZ: hepsi MVC ve REST API'nin de kullandığı IRandevuService / IAsiService'e gider.
// Kullanıcı, isteğin Bearer token'ından tanınır; araçlar sadece o kullanıcının verisini döndürür.
[McpServerToolType]
public static class VeterinerMcpAraclari
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // Türkçe karakterler ç gibi görünmesin
        Converters = { new JsonStringEnumConverter() }
    };

    // ==================== OKUYAN ARAÇLAR ====================

    [McpServerTool(Name = "hizmetleri_listele", Title = "Hizmetleri listele",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Klinikte verilen hizmetleri (id, ad, süre, ücret) listeler.")]
    public static async Task<string> HizmetleriListele(ApplicationDbContext db)
    {
        var hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return Yaz(hizmetler.Select(h => h.ToDto()));
    }

    [McpServerTool(Name = "evcil_hayvanlarim", Title = "Evcil hayvanlarım",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Giriş yapan kullanıcının evcil hayvanlarını listeler.")]
    public static async Task<string> EvcilHayvanlarim(ApplicationDbContext db, IHttpContextAccessor http)
    {
        var kullanici = Kullanici(http);
        var hayvanlar = await db.GorulebilirHayvanlar(kullanici).AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return Yaz(hayvanlar.Select(h => new
        {
            h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi,
            Yas = HayvanYardimci.Yas(h.DogumTarihi),
            KiloKg = h.Kilo
        }));
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun saatler",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Seçilen gün ve hizmet için boş olan veteriner hekimleri ve başlangıç saatlerini listeler. " +
                 "Hizmet süresi hesaba katılır; saati dolu veya çalışma saati dışında kalanlar listelenmez.")]
    public static async Task<string> UygunSaatler(
        IRandevuService randevuService,
        ApplicationDbContext db,
        IHttpContextAccessor http,
        [Description("Hizmetin id'si ya da adı, ör. 1 veya 'Genel Muayene'")] string hizmet,
        [Description("Tarih, yyyy-MM-dd biçiminde, ör. 2026-12-17")] string tarih,
        [Description("İsteğe bağlı: sadece bu veterinerin saatleri")] int? veterinerId = null)
    {
        Kullanici(http);
        var secilenHizmet = await HizmetBulAsync(db, hizmet);
        var gun = TarihCoz(tarih);
        if (gun < DateOnly.FromDateTime(DateTime.Today))
            throw new McpException("Geçmiş bir tarih için uygun saat sorgulanamaz.");

        var saatler = await randevuService.UygunSaatleriGetirAsync(secilenHizmet.Id, gun, veterinerId);
        var veterinerler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new UygunVeterinerDto(g.Key.VeterinerId, g.Key.VeterinerAdi,
                g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .ToList();

        return Yaz(new
        {
            Hizmet = secilenHizmet.Ad,
            secilenHizmet.SureDakika,
            Tarih = gun.ToString("yyyy-MM-dd"),
            Gun = GunYardimci.Ad(gun.DayOfWeek),
            Mesaj = veterinerler.Count == 0 ? "Bu tarihte uygun saat yok. Başka bir gün deneyin." : null,
            Veterinerler = veterinerler
        });
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Evcil hayvanın geçmiş aşılarını ve yaklaşan aşılarını (sonraki doz tarihleri ve durumları) döner. " +
                 "Ör. \"Pamuk'un bir sonraki aşısı ne zaman?\" sorusu için kullanılır.")]
    public static async Task<string> AsiTakvimi(
        IAsiService asiService,
        IHttpContextAccessor http,
        [Description("Evcil hayvanın adı, ör. Pamuk")] string hayvanAdi)
    {
        var sonuc = await asiService.TakvimGetirAsync(Kullanici(http), hayvanAdi);
        if (!sonuc.Basarili) throw new McpException(sonuc.Hata!);
        return Yaz(sonuc.Veri!.ToDto());
    }

    [McpServerTool(Name = "randevularim", Title = "Randevularım",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Kullanıcının yaklaşan (bekleyen veya onaylanmış) randevularını listeler.")]
    public static async Task<string> Randevularim(IRandevuService randevuService, IHttpContextAccessor http)
    {
        var simdi = DateTime.Now;
        var randevular = await randevuService.GorulebilirRandevular(Kullanici(http))
            .Where(r => r.BaslangicZamani >= simdi &&
                        (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .OrderBy(r => r.BaslangicZamani)
            .AsNoTracking()
            .ToListAsync();
        return Yaz(randevular.Select(r => r.ToDto()));
    }

    // ==================== VERİ YAZAN ARAÇ ====================

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur",
        ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Evcil hayvan için 'Bekliyor' durumunda randevu talebi oluşturur (veteriner sonradan onaylar). " +
                 "Saat uygun değilse (çakışma, hekimin çalışmadığı saat, hizmetin süreye sığmaması vb.) " +
                 "nedenini ve o gün için boş saatleri açıklar. Önce uygun_saatler aracıyla boş saatlere bakmak önerilir.")]
    public static async Task<string> RandevuOlustur(
        IRandevuService randevuService,
        ApplicationDbContext db,
        IHttpContextAccessor http,
        [Description("Evcil hayvanın adı veya id'si, ör. Pamuk")] string hayvan,
        [Description("Hizmetin adı veya id'si, ör. 'Aşı'")] string hizmet,
        [Description("Veterinerin id'si (uygun_saatler sonucundaki veterinerId)")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd, ör. 2026-12-17")] string tarih,
        [Description("Saat, HH:mm, ör. 14:30")] string saat)
    {
        var kullanici = Kullanici(http);
        var hayvanId = await HayvanIdBulAsync(db, kullanici, hayvan);
        var secilenHizmet = await HizmetBulAsync(db, hizmet);
        var baslangic = TarihCoz(tarih).ToDateTime(SaatCoz(saat));

        // Tüm kurallar (sahiplik, müsaitlik, hizmet süresiyle çakışma) servis katmanında
        var sonuc = await randevuService.OlusturAsync(kullanici,
            new RandevuIstegi(hayvanId, secilenHizmet.Id, veterinerId, baslangic));
        if (!sonuc.Basarili)
            throw new McpException("Randevu oluşturulamadı: " + sonuc.Hata);

        var randevu = await randevuService.GorulebilirRandevular(kullanici)
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .AsNoTracking()
            .FirstAsync(r => r.Id == sonuc.Veri!.Id);

        return Yaz(new
        {
            Mesaj = "Randevu talebi oluşturuldu. Durumu 'Bekliyor'; veteriner onayladığında 'Onaylandi' olacak.",
            Randevu = randevu.ToDto()
        });
    }

    // ==================== YARDIMCILAR ====================

    private static string Yaz(object veri) => JsonSerializer.Serialize(veri, Json);

    private static KullaniciBaglami Kullanici(IHttpContextAccessor http)
    {
        var kullanici = http.HttpContext?.User;
        if (kullanici?.Identity?.IsAuthenticated != true)
            throw new McpException("Yetkisiz istek. Geçerli bir MCP token'ı gerekli.");
        return KullaniciBaglami.Olustur(kullanici);
    }

    private static async Task<Hizmet> HizmetBulAsync(ApplicationDbContext db, string hizmet)
    {
        var aranan = (hizmet ?? string.Empty).Trim();
        var hizmetler = await db.Hizmetler.AsNoTracking().ToListAsync();

        var bulunan = int.TryParse(aranan, out var id)
            ? hizmetler.FirstOrDefault(h => h.Id == id)
            : hizmetler.FirstOrDefault(h => string.Equals(h.Ad, aranan, StringComparison.CurrentCultureIgnoreCase));

        // Tam eşleşme yoksa "içeren" tek bir hizmet varsa onu al (ör. "muayene" -> "Genel Muayene")
        if (bulunan == null && !int.TryParse(aranan, out _))
        {
            var benzer = hizmetler.Where(h => h.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)).ToList();
            if (benzer.Count == 1) bulunan = benzer[0];
        }

        return bulunan ?? throw new McpException(
            $"'{aranan}' hizmeti bulunamadı. Mevcut hizmetler: {string.Join(", ", hizmetler.Select(h => $"{h.Id}={h.Ad}"))}");
    }

    private static async Task<int> HayvanIdBulAsync(ApplicationDbContext db, KullaniciBaglami kullanici, string hayvan)
    {
        var aranan = (hayvan ?? string.Empty).Trim();
        var hayvanlar = await db.GorulebilirHayvanlar(kullanici).AsNoTracking().ToListAsync();

        var eslesenler = int.TryParse(aranan, out var id)
            ? hayvanlar.Where(h => h.Id == id).ToList()
            : hayvanlar.Where(h => string.Equals(h.Ad, aranan, StringComparison.CurrentCultureIgnoreCase)).ToList();

        return eslesenler.Count switch
        {
            1 => eslesenler[0].Id,
            0 => throw new McpException($"'{aranan}' adında bir evcil hayvanınız bulunamadı."),
            _ => throw new McpException(
                $"'{aranan}' adında birden fazla hayvan var (Id: {string.Join(", ", eslesenler.Select(h => h.Id))}). Id ile belirtin.")
        };
    }

    private static DateOnly TarihCoz(string tarih)
    {
        string[] bicimler = { "yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy" };
        if (DateOnly.TryParseExact((tarih ?? string.Empty).Trim(), bicimler, CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return gun;
        throw new McpException($"'{tarih}' geçerli bir tarih değil. yyyy-MM-dd biçiminde girin, ör. 2026-12-17.");
    }

    private static TimeOnly SaatCoz(string saat)
    {
        string[] bicimler = { "HH:mm", "H:mm" };
        if (TimeOnly.TryParseExact((saat ?? string.Empty).Trim(), bicimler, CultureInfo.InvariantCulture, DateTimeStyles.None, out var s))
            return s;
        throw new McpException($"'{saat}' geçerli bir saat değil. HH:mm biçiminde girin, ör. 14:30.");
    }
}
