using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigi.Web.Models.ViewModels;

public class EvcilHayvanFormViewModel
{
    public static readonly string[] TurSecenekleri =
        { "Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Balık", "Sürüngen", "Diğer" };

    public int Id { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Türü")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today).AddYears(-1);

    [Range(0.01, 500)]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    // Sadece admin seçer; üye eklerken sahip otomatik olarak kendisidir
    [Display(Name = "Sahibi")]
    public string? SahipId { get; set; }

    [BindNever]
    public string? MevcutFotograf { get; set; }

    [BindNever]
    public List<SelectListItem> Sahipler { get; set; } = new();
}
