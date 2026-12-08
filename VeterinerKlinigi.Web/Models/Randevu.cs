using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;

    [Display(Name = "Tarih / Saat")]
    public DateTime BaslangicZamani { get; set; }

    // Randevu anındaki süre ve ücret saklanır (hizmet sonradan değişse de kayıt bozulmaz)
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);
}
