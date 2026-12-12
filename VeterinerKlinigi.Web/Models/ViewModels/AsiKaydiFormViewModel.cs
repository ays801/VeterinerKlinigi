using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.Web.Models.ViewModels;

public class AsiKaydiFormViewModel
{
    public static readonly string[] YayginAsilar =
    {
        "Karma Aşı", "Kuduz", "Lösemi (FeLV)", "Leptospiroz", "Bronchine (Bordetella)",
        "Corona", "İç Parazit", "Dış Parazit"
    };

    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    [BindNever]
    public string HayvanAdi { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }
}
