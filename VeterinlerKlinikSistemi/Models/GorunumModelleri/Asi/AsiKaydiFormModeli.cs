using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Asi
{
    public class AsiKaydiFormModeli : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Display(Name = "Uygulayan Veteriner Hekim")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 120 karakter arasında olmalıdır.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [Display(Name = "Yapıldığı Tarih")]
        public DateOnly YapildigiTarih { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [Display(Name = "Bir Sonraki Doz Tarihi (İsteğe Bağlı)")]
        public DateOnly? SonrakiDozTarihi { get; set; }

        [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
        [Display(Name = "Notlar")]
        public string? Notlar { get; set; }

        public List<SelectListItem> EvcilHayvanlar { get; set; } = new();
        public List<SelectListItem> Veterinerler { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value <= YapildigiTarih)
            {
                yield return new ValidationResult(
                    "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.",
                    new[] { nameof(SonrakiDozTarihi) });
            }
        }
    }
}

