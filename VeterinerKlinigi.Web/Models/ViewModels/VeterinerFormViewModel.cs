using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.Web.Models.ViewModels;

// Veteriner ekleme/düzenleme formu: veteriner bilgileri + giriş hesabı + hizmet seçimi
public class VeterinerFormViewModel
{
    public static readonly string[] UzmanlikSecenekleri =
    {
        "Küçük hayvan", "Büyük hayvan", "Egzotik hayvan", "Cerrahi",
        "Dermatoloji", "Dahiliye", "Diş", "Göz"
    };

    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Phone]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required, EmailAddress]
    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 3)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<string> SeciliUzmanliklar { get; set; } = new();

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    // Sadece formu çizmek için (formdan gelmez)
    [BindNever]
    public List<Hizmet> TumHizmetler { get; set; } = new();
}
