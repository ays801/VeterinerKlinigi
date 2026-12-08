using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class EvcilHayvan
{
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
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0.01 ile 500 arasında olmalı.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    // Hayvan sahibinin Identity kullanıcı Id'si
    public string SahipId { get; set; } = string.Empty;

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}