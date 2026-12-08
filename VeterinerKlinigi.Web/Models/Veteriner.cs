using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required, StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Phone]
    public string? Telefon { get; set; }

    // Veterinerin giriş yaptığı Identity kullanıcısının Id'si
    public string? KullaniciId { get; set; }

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
