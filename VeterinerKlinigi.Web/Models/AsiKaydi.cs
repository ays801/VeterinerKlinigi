using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [Required, StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; }

    [Display(Name = "Sonraki Doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }
}
