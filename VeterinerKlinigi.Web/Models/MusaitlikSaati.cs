using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class MusaitlikSaati
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; }
}
