using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Models.ViewModels;

// Randevu Al sayfası: seçimler (adres çubuğundan gelir) + ekranda gösterilecek listeler
public class RandevuAlViewModel
{
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Display(Name = "Tarih")]
    public DateOnly Tarih { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [BindNever] public List<SelectListItem> Hayvanlar { get; set; } = new();
    [BindNever] public List<SelectListItem> Hizmetler { get; set; } = new();
    [BindNever] public List<SelectListItem> Veterinerler { get; set; } = new();
    [BindNever] public Hizmet? SeciliHizmet { get; set; }
    [BindNever] public List<UygunSaat> UygunSaatler { get; set; } = new();
}

// Randevu listesi: seçili filtre, randevular ve sekmelerdeki sayılar
public class RandevuListeViewModel
{
    public static readonly (string Kod, string Ad)[] Filtreler =
    {
        ("yaklasan", "Yaklaşan"), ("bekleyen", "Onay Bekleyen"), ("gecmis", "Geçmiş"), ("tumu", "Tümü")
    };

    public string Filtre { get; set; } = "yaklasan";
    public List<Randevu> Randevular { get; set; } = new();
    public Dictionary<string, int> Sayilar { get; set; } = new();
    public Dictionary<string, string> Sahipler { get; set; } = new();
}

// Randevu detay sayfası
public class RandevuDetayViewModel
{
    public Randevu Randevu { get; set; } = null!;
    public RandevuIslemleri Islemler { get; set; } = null!;
    public string? SahipEposta { get; set; }
}

// Randevu değiştirme formu
public class RandevuDuzenleViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [BindNever] public Randevu? Randevu { get; set; }
    [BindNever] public List<SelectListItem> Hizmetler { get; set; } = new();
    [BindNever] public List<SelectListItem> Veterinerler { get; set; } = new();
}

// Randevu oluşturma formu (POST)
public class RandevuOlusturFormu
{
    [Required(ErrorMessage = "Evcil hayvan seçin.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçin.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    public TimeOnly? Saat { get; set; }
}
