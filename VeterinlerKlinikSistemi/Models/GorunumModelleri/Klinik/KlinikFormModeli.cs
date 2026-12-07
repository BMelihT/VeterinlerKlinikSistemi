using System.ComponentModel.DataAnnotations;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Klinik
{
    public class KlinikFormModeli : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Klinik adı 3 ile 150 karakter arasında olmalıdır.")]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres zorunludur.")]
        [StringLength(300, MinimumLength = 5, ErrorMessage = "Adres en az 5, en fazla 300 karakter olmalıdır.")]
        [Display(Name = "Adres")]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(25)]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(150)]
        [Display(Name = "E-Posta")]
        public string? Eposta { get; set; }

        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [Display(Name = "Açılış Saati")]
        public TimeOnly AcilisSaati { get; set; } = new TimeOnly(9, 0);

        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [Display(Name = "Kapanış Saati")]
        public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);

        [Display(Name = "Aktif mi?")]
        public bool AktifMi { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (KapanisSaati <= AcilisSaati)
            {
                yield return new ValidationResult(
                    "Kapanış saati açılış saatinden sonra olmalıdır.",
                    new[] { nameof(KapanisSaati) });
            }
        }
    }
}

