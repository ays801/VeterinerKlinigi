using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public record UygunSaat(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);

public record RandevuIstegi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic);

// Kullanıcının bu randevu üzerinde yapabileceği işlemler (ekranda hangi butonların görüneceği)
public record RandevuIslemleri(bool Onaylayabilir, bool Reddedebilir, bool Tamamlayabilir, bool IptalEdebilir,
    bool Duzenleyebilir, bool Silebilir, bool NotGirebilir)
{
    public bool HerhangiBiri => Onaylayabilir || Reddedebilir || Tamamlayabilir || IptalEdebilir || Duzenleyebilir || Silebilir || NotGirebilir;
}

// Randevu ile ilgili TÜM iş kuralları burada. MVC, REST API ve MCP bu arayüzü kullanır.
public interface IRandevuService
{
    // Seçilen gün ve hizmet için boş olan hekim/saatler
    Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);

    // Kurallara uyuyorsa "Bekliyor" durumunda randevu oluşturur, uymuyorsa nedenini döner
    Task<IslemSonucu<Randevu>> OlusturAsync(KullaniciBaglami kullanici, RandevuIstegi istek);

    // Saati gelmemiş randevunun hizmet/hekim/tarih/saatini değiştirir (aynı kurallarla); randevu tekrar onaya düşer
    Task<IslemSonucu<Randevu>> GuncelleAsync(KullaniciBaglami kullanici, int randevuId, RandevuIstegi istek);

    // Kalıcı silme (sadece admin)
    Task<IslemSonucu> SilAsync(KullaniciBaglami kullanici, int randevuId);

    // Kullanıcının görebileceği randevular: üye kendi hayvanlarınınkini, veteriner kendisininkini, admin hepsini
    IQueryable<Randevu> GorulebilirRandevular(KullaniciBaglami kullanici);

    // Kullanıcı bu randevuda hangi işlemleri yapabilir? (Veteriner ve EvcilHayvan yüklenmiş olmalı)
    RandevuIslemleri IzinliIslemler(KullaniciBaglami kullanici, Randevu randevu);

    // Onayla / reddet / tamamla / iptal et
    Task<IslemSonucu> DurumDegistirAsync(KullaniciBaglami kullanici, int randevuId, RandevuDurumu yeniDurum);

    // Veteriner muayene notu girer (randevu tamamlanmış sayılır)
    Task<IslemSonucu> MuayeneNotuKaydetAsync(KullaniciBaglami kullanici, int randevuId, string not);
}
