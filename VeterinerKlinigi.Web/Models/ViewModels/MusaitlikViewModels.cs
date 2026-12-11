using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models.ViewModels;

// Yeni çalışma saati ekleme formu
public class MusaitlikEkleViewModel
{
    public int VeterinerId { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required]
    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; } = new(9, 0);

    [Required]
    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; } = new(17, 0);
}

// Müsaitlik sayfasının tamamı: veteriner, klinik saatleri ve ekleme formu
public class MusaitlikSayfaViewModel
{
    public Veteriner Veteriner { get; set; } = null!;
    public Klinik? Klinik { get; set; }
    public MusaitlikEkleViewModel Yeni { get; set; } = new();
}
