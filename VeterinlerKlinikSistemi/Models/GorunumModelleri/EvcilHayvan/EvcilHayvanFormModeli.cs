using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.EvcilHayvan
{
    public class EvcilHayvanFormModeli : IValidatableObject
    {
        public int Id { get; set; }

        [Display(Name = "Hayvan Sahibi")]
        public string? SahipId { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad 2 ile 100 karakter arasında olmalıdır.")]
        [Display(Name = "Evcil Hayvan Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(60, MinimumLength = 2, ErrorMessage = "Tür 2 ile 60 karakter arasında olmalıdır.")]
        [Display(Name = "Türü")]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk zorunludur.")]
        [StringLength(80, MinimumLength = 2, ErrorMessage = "Irk 2 ile 80 karakter arasında olmalıdır.")]
        [Display(Name = "Irkı")]
        public string Irk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

        [Required(ErrorMessage = "Kilo zorunludur.")]
        [Range(0.05, 500, ErrorMessage = "Kilo 0.05 ile 500 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public decimal Kilo { get; set; } = 3.50m;

        [Display(Name = "Fotoğraf Yükle (İsteğe Bağlı)")]
        public IFormFile? FotografDosyasi { get; set; }

        public string? MevcutFotografYolu { get; set; }

        [Display(Name = "Mevcut fotoğrafı kaldır")]
        public bool FotografiKaldir { get; set; }

        public List<SelectListItem> Sahipler { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            {
                yield return new ValidationResult(
                    "Doğum tarihi bugünden ileri bir tarih olamaz.",
                    new[] { nameof(DogumTarihi) });
            }

            if (FotografDosyasi is not null && FotografDosyasi.Length > 0)
            {
                var izinliUzantilar = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var uzanti = Path.GetExtension(FotografDosyasi.FileName).ToLowerInvariant();

                if (!izinliUzantilar.Contains(uzanti))
                {
                    yield return new ValidationResult(
                        "Yalnızca .jpg, .jpeg, .png veya .webp formatında fotoğraf yüklenebilir.",
                        new[] { nameof(FotografDosyasi) });
                }

                if (FotografDosyasi.Length > 2 * 1024 * 1024)
                {
                    yield return new ValidationResult(
                        "Fotoğraf boyutu en fazla 2 MB olabilir.",
                        new[] { nameof(FotografDosyasi) });
                }
            }
        }
    }
}

