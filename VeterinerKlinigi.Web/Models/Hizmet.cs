using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalı.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
