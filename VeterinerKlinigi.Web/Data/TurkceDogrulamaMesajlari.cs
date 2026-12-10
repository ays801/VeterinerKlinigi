using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VeterinerKlinigi.Web.Data;

// [Required], [Range] vb. için kendi mesajı yazılmamışsa Türkçe varsayılan mesaj atar
public class TurkceDogrulamaMesajlari : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var attr in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (!string.IsNullOrEmpty(attr.ErrorMessage) || attr.ErrorMessageResourceType != null)
                continue;

            string? mesaj = attr switch
            {
                RequiredAttribute => "{0} alanı zorunludur.",
                StringLengthAttribute s when s.MinimumLength > 0 => "{0} en az {2}, en fazla {1} karakter olmalıdır.",
                StringLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                RangeAttribute => "{0} {1} ile {2} arasında olmalıdır.",
                EmailAddressAttribute => "Geçerli bir e-posta adresi giriniz.",
                PhoneAttribute => "Geçerli bir telefon numarası giriniz.",
                CompareAttribute => "{0} ile {1} eşleşmiyor.",
                _ => null
            };

            if (mesaj != null)
                attr.ErrorMessage = mesaj;
        }
    }
}
