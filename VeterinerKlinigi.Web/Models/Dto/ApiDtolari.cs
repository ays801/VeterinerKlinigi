using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models.Dto;

// API entity yerine bu sınıfları döndürür: şifre/kullanıcı Id gibi alanlar dışarı çıkmaz,
// döngüsel ilişkiler (Veteriner -> Hizmet -> Veteriner ...) JSON'u bozmaz.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record HizmetOzetDto(int Id, string Ad);

public record CalismaSaatiDto(string Gun, string Baslangic, string Bitis);

public record VeterinerDto(
    int Id,
    string AdSoyad,
    string[] UzmanlikAlanlari,
    List<HizmetOzetDto> Hizmetler,
    List<CalismaSaatiDto> CalismaSaatleri);

public record UygunVeterinerDto(int VeterinerId, string VeterinerAdi, List<string> Saatler);

public record UygunSaatlerDto(
    int HizmetId,
    string HizmetAdi,
    int SureDakika,
    DateOnly Tarih,
    List<UygunVeterinerDto> Veterinerler);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi, string Durum);

public record AsiTakvimiDto(int EvcilHayvanId, string EvcilHayvanAdi, string Tur, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record RandevuDto(
    int Id,
    DateTime Baslangic,
    DateTime Bitis,
    string Durum,
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    int HizmetId,
    string HizmetAdi,
    int VeterinerId,
    string VeterinerAdi,
    int SureDakika,
    decimal Ucret,
    string? MuayeneNotu);

public class RandevuOlusturDto
{
    [Required] public int? EvcilHayvanId { get; set; }
    [Required] public int? HizmetId { get; set; }
    [Required] public int? VeterinerId { get; set; }
    [Required] public DateTime? Baslangic { get; set; }
}

public class RandevuGuncelleDto
{
    [Required] public int? HizmetId { get; set; }
    [Required] public int? VeterinerId { get; set; }
    [Required] public DateTime? Baslangic { get; set; }
}

public class DurumDegistirDto
{
    [Required] public RandevuDurumu? Durum { get; set; }
}

public record HizmetRaporDto(
    int HizmetId,
    string HizmetAdi,
    int ToplamRandevu,
    int Bekleyen,
    int Onaylanan,
    int Tamamlanan,
    int ReddedilenVeyaIptal,
    decimal Ciro);

public record HizmetRaporuDto(
    DateOnly? Baslangic,
    DateOnly? Bitis,
    int ToplamRandevu,
    decimal ToplamCiro,
    List<HizmetRaporDto> Hizmetler);
