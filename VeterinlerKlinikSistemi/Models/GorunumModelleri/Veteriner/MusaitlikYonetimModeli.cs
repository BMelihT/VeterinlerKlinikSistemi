using System.ComponentModel.DataAnnotations;
using VeterinlerKlinikSistemi.Models.Varliklar;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Veteriner
{
    public class MusaitlikYonetimModeli : IValidatableObject
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string KlinikAd { get; set; } = string.Empty;
        public TimeOnly KlinikAcilisSaati { get; set; }
        public TimeOnly KlinikKapanisSaati { get; set; }

        public List<VeterinerMusaitlik> MevcutMusaitlikler { get; set; } = new();

        [Required(ErrorMessage = "Gün seçimi zorunludur.")]
        [Display(Name = "Haftanın Günü")]
        public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

        [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; } = new TimeOnly(9, 0);

        [Required(ErrorMessage = "Bitiş saati zorunludur.")]
        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; } = new TimeOnly(17, 0);

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BitisSaati <= BaslangicSaati)
            {
                yield return new ValidationResult(
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                    new[] { nameof(BitisSaati) });
            }
        }
    }
}

