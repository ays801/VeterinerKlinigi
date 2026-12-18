using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class RandevuService : IRandevuService
{
    // Uygun saatler listelenirken kaç dakikada bir başlangıç önerilsin
    public const int SaatAraligiDakika = 15;

    // Sadece bu durumdaki randevular saati "dolu" yapar
    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    // Aynı anda gelen iki istek aynı saati kapamasın diye oluşturma işlemi sırayla yapılır
    private static readonly SemaphoreSlim OlusturmaKilidi = new(1, 1);

    private readonly ApplicationDbContext _db;

    public RandevuService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ==================== UYGUN SAATLER ====================

    public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await _db.Hizmetler
            .Include(h => h.Veterinerler).ThenInclude(v => v.MusaitlikSaatleri)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null) return new();

        // Bu hizmeti veren hekimler (istenirse tek hekim)
        var veterinerler = hizmet.Veterinerler
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .ToList();
        var veterinerIdleri = veterinerler.Select(v => v.Id).ToList();

        // O gün bu hekimlerin dolu saatleri
        var (gunBasi, gunSonu) = GunAraligi(tarih);
        var doluSaatler = await _db.Randevular
            .Where(r => veterinerIdleri.Contains(r.VeterinerId) &&
                        AktifDurumlar.Contains(r.Durum) &&
                        r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunSonu)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.SureDakika })
            .ToListAsync();

        var simdi = DateTime.Now;
        var sonuc = new List<UygunSaat>();

        foreach (var veteriner in veterinerler)
        {
            foreach (var aralik in veteriner.MusaitlikSaatleri.Where(m => m.Gun == tarih.DayOfWeek))
            {
                var aralikSonu = tarih.ToDateTime(aralik.BitisSaati);

                // Aralığın başından itibaren 15'er dakika ilerle; hizmet süresi aralığa sığmalı
                for (var baslangic = tarih.ToDateTime(aralik.BaslangicSaati);
                     baslangic.AddMinutes(hizmet.SureDakika) <= aralikSonu;
                     baslangic = baslangic.AddMinutes(SaatAraligiDakika))
                {
                    if (baslangic <= simdi) continue;

                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);
                    var dolu = doluSaatler.Any(r =>
                        r.VeterinerId == veteriner.Id &&
                        Cakisiyor(baslangic, bitis, r.BaslangicZamani, r.BaslangicZamani.AddMinutes(r.SureDakika)));

                    if (!dolu)
                        sonuc.Add(new UygunSaat(veteriner.Id, veteriner.AdSoyad, baslangic, bitis));
                }
            }
        }

        return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAdi).ToList();
    }

    // ==================== RANDEVU OLUŞTURMA ====================

    public async Task<IslemSonucu<Randevu>> OlusturAsync(KullaniciBaglami kullanici, RandevuIstegi istek)
    {
        await OlusturmaKilidi.WaitAsync();
        try
        {
            var dogrulama = await DogrulaAsync(kullanici, istek, haricRandevuId: null);
            if (!dogrulama.Basarili) return dogrulama;

            var randevu = dogrulama.Veri!;
            randevu.Durum = RandevuDurumu.Bekliyor;
            randevu.OlusturmaTarihi = DateTime.Now;
            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return IslemSonucu<Randevu>.Tamam(randevu);
        }
        finally
        {
            OlusturmaKilidi.Release();
        }
    }

    // ==================== RANDEVU DEĞİŞTİRME (Update) ====================

    // Sahip veya admin, saati gelmemiş bekleyen/onaylı randevunun hizmetini, hekimini, tarih ve saatini değiştirir.
    // Oluşturmadaki TÜM kurallar aynen uygulanır; randevu kendi eski saatiyle çakışmış sayılmaz.
    // Değişen randevu tekrar "Bekliyor" olur (hekim yeniden onaylar). Evcil hayvan değiştirilemez.
    public async Task<IslemSonucu<Randevu>> GuncelleAsync(KullaniciBaglami kullanici, int randevuId, RandevuIstegi istek)
    {
        await OlusturmaKilidi.WaitAsync();
        try
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            var yetkili = randevu != null && (kullanici.AdminMi || randevu.EvcilHayvan.SahipId == kullanici.KullaniciId);
            if (randevu == null || !yetkili)
                return IslemSonucu<Randevu>.Basarisiz("Randevu bulunamadı.", HataTuru.Bulunamadi);
            if (!IzinliIslemler(kullanici, randevu).Duzenleyebilir)
                return IslemSonucu<Randevu>.Basarisiz("Sadece saati gelmemiş, bekleyen veya onaylanmış randevular değiştirilebilir.");

            var dogrulama = await DogrulaAsync(kullanici, istek with { EvcilHayvanId = randevu.EvcilHayvanId }, randevu.Id);
            if (!dogrulama.Basarili) return dogrulama;

            var yeni = dogrulama.Veri!;
            randevu.HizmetId = yeni.HizmetId;
            randevu.VeterinerId = yeni.VeterinerId;
            randevu.BaslangicZamani = yeni.BaslangicZamani;
            randevu.SureDakika = yeni.SureDakika;
            randevu.Ucret = yeni.Ucret;
            randevu.Durum = RandevuDurumu.Bekliyor;
            await _db.SaveChangesAsync();

            return IslemSonucu<Randevu>.Tamam(randevu);
        }
        finally
        {
            OlusturmaKilidi.Release();
        }
    }

    // ==================== RANDEVU SİLME (Delete) ====================

    // Kalıcı silme sadece admin içindir. Üye randevusunu silmez, iptal eder (kayıt geçmişte kalır).
    public async Task<IslemSonucu> SilAsync(KullaniciBaglami kullanici, int randevuId)
    {
        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null || !kullanici.AdminMi)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.", HataTuru.Bulunamadi);

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // ==================== ORTAK DOĞRULAMA ====================

    // Oluşturma ve değiştirmede kullanılan kurallar. Başarılıysa kaydedilmemiş bir Randevu nesnesi döner.
    // haricRandevuId: değiştirilen randevunun kendisi çakışma kontrolüne dahil edilmez.
    private async Task<IslemSonucu<Randevu>> DogrulaAsync(KullaniciBaglami kullanici, RandevuIstegi istek, int? haricRandevuId)
    {
        var haric = haricRandevuId ?? 0;

        // 1) Evcil hayvan: üye sadece kendi hayvanına, admin herkesin hayvanına randevu alabilir
        var hayvan = await _db.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId);
        if (hayvan == null || (!kullanici.AdminMi && hayvan.SahipId != kullanici.KullaniciId))
            return IslemSonucu<Randevu>.Basarisiz("Evcil hayvan bulunamadı.", HataTuru.Bulunamadi);

        // 2) Hizmet
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == istek.HizmetId);
        if (hizmet == null)
            return IslemSonucu<Randevu>.Basarisiz("Hizmet bulunamadı.", HataTuru.Bulunamadi);

        // 3) Hekim ve bu hizmeti verip vermediği
        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);
        if (veteriner == null)
            return IslemSonucu<Randevu>.Basarisiz("Veteriner bulunamadı.", HataTuru.Bulunamadi);
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
            return IslemSonucu<Randevu>.Basarisiz($"{veteriner.AdSoyad} '{hizmet.Ad}' hizmetini vermiyor.");

        // Saniyeleri at; bitiş = başlangıç + hizmet süresi
        var b = istek.Baslangic;
        var baslangic = new DateTime(b.Year, b.Month, b.Day, b.Hour, b.Minute, 0);
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var tarih = DateOnly.FromDateTime(baslangic);

        // 4) Geçmişe randevu olmaz
        if (baslangic <= DateTime.Now)
            return IslemSonucu<Randevu>.Basarisiz("Geçmiş bir tarih veya saate randevu alınamaz.");

        // 5) Hekimin müsaitliği: hizmetin TAMAMI tek bir çalışma aralığına sığmalı
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);
        var gunAraliklari = veteriner.MusaitlikSaatleri
            .Where(m => m.Gun == baslangic.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .ToList();
        var musait = bitis.Date == baslangic.Date &&
                     gunAraliklari.Any(m => m.BaslangicSaati <= basSaat && bitSaat <= m.BitisSaati);
        if (!musait)
        {
            var gunAdi = GunYardimci.Ad(baslangic.DayOfWeek);
            if (!gunAraliklari.Any())
                return IslemSonucu<Randevu>.Basarisiz($"{veteriner.AdSoyad} {gunAdi} günleri çalışmıyor.");

            var saatler = string.Join(", ", gunAraliklari.Select(m => $"{m.BaslangicSaati:HH:mm}–{m.BitisSaati:HH:mm}"));
            return IslemSonucu<Randevu>.Basarisiz(
                $"{veteriner.AdSoyad} {gunAdi} günü sadece {saatler} saatlerinde çalışıyor. " +
                $"'{hizmet.Ad}' {hizmet.SureDakika} dakika sürdüğü için {baslangic:HH:mm}–{bitis:HH:mm} aralığı uygun değil." +
                await OneriMetniAsync(hizmet.Id, tarih, veteriner.Id));
        }

        // 6) Hekimin başka randevusuyla çakışma (hizmet süreleri dahil)
        var (gunBasi, gunSonu) = GunAraligi(tarih);
        var hekiminRandevulari = await _db.Randevular
            .Where(r => r.VeterinerId == veteriner.Id && r.Id != haric && AktifDurumlar.Contains(r.Durum) &&
                        r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunSonu)
            .AsNoTracking()
            .ToListAsync();
        var cakisan = hekiminRandevulari.FirstOrDefault(r => Cakisiyor(baslangic, bitis, r.BaslangicZamani, r.BitisZamani));
        if (cakisan != null)
            return IslemSonucu<Randevu>.Basarisiz(
                $"{veteriner.AdSoyad} {cakisan.BaslangicZamani:HH:mm}–{cakisan.BitisZamani:HH:mm} arasında başka bir randevuda. " +
                $"'{hizmet.Ad}' {hizmet.SureDakika} dakika sürdüğü için {baslangic:HH:mm}–{bitis:HH:mm} aralığı bu randevuyla çakışıyor." +
                await OneriMetniAsync(hizmet.Id, tarih, veteriner.Id),
                HataTuru.Cakisma);

        // 7) Aynı hayvanın aynı saatte başka randevusu olmasın
        var hayvaninRandevulari = await _db.Randevular
            .Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvanId == hayvan.Id && r.Id != haric && AktifDurumlar.Contains(r.Durum) &&
                        r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunSonu)
            .AsNoTracking()
            .ToListAsync();
        var hayvanCakisan = hayvaninRandevulari.FirstOrDefault(r => Cakisiyor(baslangic, bitis, r.BaslangicZamani, r.BitisZamani));
        if (hayvanCakisan != null)
            return IslemSonucu<Randevu>.Basarisiz(
                $"{hayvan.Ad} için {hayvanCakisan.BaslangicZamani:HH:mm}–{hayvanCakisan.BitisZamani:HH:mm} arasında " +
                $"zaten bir randevu var ({hayvanCakisan.Veteriner.AdSoyad}).",
                HataTuru.Cakisma);

        // Her şey uygun: kaydedilecek randevu hazırlanır. Süre ve ücret o anki değerleriyle saklanır.
        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = veteriner.Id,
            BaslangicZamani = baslangic,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };

        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    // ==================== LİSTELEME ====================

    public IQueryable<Randevu> GorulebilirRandevular(KullaniciBaglami kullanici)
    {
        var sorgu = _db.Randevular.AsQueryable();
        if (kullanici.AdminMi) return sorgu;
        if (kullanici.VeterinerMi) return sorgu.Where(r => r.Veteriner.KullaniciId == kullanici.KullaniciId);
        return sorgu.Where(r => r.EvcilHayvan.SahipId == kullanici.KullaniciId);
    }

    // ==================== DURUM DEĞİŞİKLİKLERİ ====================

    // Ekrandaki butonlar bu metoda göre gösterilir; asıl kontrol aşağıdaki metotlarda tekrar yapılır
    public RandevuIslemleri IzinliIslemler(KullaniciBaglami kullanici, Randevu randevu)
    {
        var simdi = DateTime.Now;
        var ilgiliHekim = kullanici.AdminMi ||
                          (kullanici.VeterinerMi && randevu.Veteriner.KullaniciId == kullanici.KullaniciId);
        var sahibi = randevu.EvcilHayvan.SahipId == kullanici.KullaniciId;
        var aktif = AktifDurumlar.Contains(randevu.Durum);
        var gunuGeldi = randevu.BaslangicZamani.Date <= simdi.Date;

        return new RandevuIslemleri(
            Onaylayabilir: ilgiliHekim && randevu.Durum == RandevuDurumu.Bekliyor && randevu.BaslangicZamani > simdi,
            Reddedebilir: ilgiliHekim && randevu.Durum == RandevuDurumu.Bekliyor,
            Tamamlayabilir: ilgiliHekim && randevu.Durum == RandevuDurumu.Onaylandi && gunuGeldi,
            IptalEdebilir: (sahibi || kullanici.AdminMi) && aktif && randevu.BaslangicZamani > simdi,
            Duzenleyebilir: (sahibi || kullanici.AdminMi) && aktif && randevu.BaslangicZamani > simdi,
            Silebilir: kullanici.AdminMi,
            NotGirebilir: ilgiliHekim && gunuGeldi &&
                          (randevu.Durum == RandevuDurumu.Onaylandi || randevu.Durum == RandevuDurumu.Tamamlandi));
    }

    public async Task<IslemSonucu> DurumDegistirAsync(KullaniciBaglami kullanici, int randevuId, RandevuDurumu yeniDurum)
    {
        var randevu = await _db.Randevular
            .Include(r => r.Veteriner)
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu.Basarisiz("Randevu bulunamadı.", HataTuru.Bulunamadi);

        var ilgiliHekim = kullanici.AdminMi ||
                          (kullanici.VeterinerMi && randevu.Veteriner.KullaniciId == kullanici.KullaniciId);
        var sahibi = randevu.EvcilHayvan.SahipId == kullanici.KullaniciId;

        // Hiç ilgisi olmayan kullanıcıya randevunun varlığını bile belli etme
        if (!ilgiliHekim && !sahibi) return IslemSonucu.Basarisiz("Randevu bulunamadı.", HataTuru.Bulunamadi);

        var simdi = DateTime.Now;
        switch (yeniDurum)
        {
            case RandevuDurumu.Onaylandi:
            case RandevuDurumu.Reddedildi:
                if (!ilgiliHekim)
                    return IslemSonucu.Basarisiz("Randevuyu sadece ilgili veteriner veya admin onaylayabilir/reddedebilir.");
                if (randevu.Durum != RandevuDurumu.Bekliyor)
                    return IslemSonucu.Basarisiz("Sadece 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.");
                if (yeniDurum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani <= simdi)
                    return IslemSonucu.Basarisiz("Saati geçmiş bir randevu onaylanamaz.");
                break;

            case RandevuDurumu.Tamamlandi:
                if (!ilgiliHekim)
                    return IslemSonucu.Basarisiz("Randevuyu sadece ilgili veteriner veya admin tamamlayabilir.");
                if (randevu.Durum != RandevuDurumu.Onaylandi)
                    return IslemSonucu.Basarisiz("Sadece onaylanmış randevular tamamlanabilir.");
                if (randevu.BaslangicZamani.Date > simdi.Date)
                    return IslemSonucu.Basarisiz("İleri tarihli bir randevu tamamlanamaz.");
                break;

            case RandevuDurumu.IptalEdildi:
                if (!sahibi && !kullanici.AdminMi)
                    return IslemSonucu.Basarisiz("Randevuyu sadece hayvan sahibi veya admin iptal edebilir.");
                if (!AktifDurumlar.Contains(randevu.Durum))
                    return IslemSonucu.Basarisiz("Bu randevu zaten sonuçlanmış.");
                if (randevu.BaslangicZamani <= simdi)
                    return IslemSonucu.Basarisiz("Saati geçmiş bir randevu iptal edilemez.");
                break;

            default:
                return IslemSonucu.Basarisiz("Geçersiz durum.");
        }

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(KullaniciBaglami kullanici, int randevuId, string not)
    {
        var randevu = await _db.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu.Basarisiz("Randevu bulunamadı.", HataTuru.Bulunamadi);

        var ilgiliHekim = kullanici.AdminMi ||
                          (kullanici.VeterinerMi && randevu.Veteriner.KullaniciId == kullanici.KullaniciId);
        if (!ilgiliHekim) return IslemSonucu.Basarisiz("Randevu bulunamadı.", HataTuru.Bulunamadi);

        if (string.IsNullOrWhiteSpace(not))
            return IslemSonucu.Basarisiz("Muayene notu boş olamaz.");
        if (not.Length > 2000)
            return IslemSonucu.Basarisiz("Muayene notu en fazla 2000 karakter olabilir.");
        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu.Basarisiz("Muayene notu sadece onaylanmış veya tamamlanmış randevulara girilebilir.");
        if (randevu.BaslangicZamani.Date > DateTime.Today)
            return IslemSonucu.Basarisiz("İleri tarihli bir randevuya muayene notu girilemez.");

        randevu.MuayeneNotu = not.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;   // not girilen randevu tamamlanmış sayılır
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // ==================== YARDIMCILAR ====================

    // İki zaman aralığı çakışıyor mu? [b1, s1) ile [b2, s2)
    // Örnek: 10:00–10:30 ile 10:30–11:00 çakışmaz (biri bitince diğeri başlar).
    public static bool Cakisiyor(DateTime b1, DateTime s1, DateTime b2, DateTime s2) => b1 < s2 && b2 < s1;

    private static (DateTime Basi, DateTime Sonu) GunAraligi(DateOnly tarih)
    {
        var basi = tarih.ToDateTime(TimeOnly.MinValue);
        return (basi, basi.AddDays(1));
    }

    // Hata mesajına "şu saatler boş" önerisi ekler
    private async Task<string> OneriMetniAsync(int hizmetId, DateOnly tarih, int veterinerId)
    {
        var bos = await UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);
        if (!bos.Any()) return " Bu hekimin o gün başka boş saati yok.";
        return " O gün için boş saatler: " + string.Join(", ", bos.Take(5).Select(s => s.Baslangic.ToString("HH:mm"))) + ".";
    }
}
