using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Randevu
{
    public class RandevuHizmetSecenegi
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAd { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class RandevuHekimSecenegi
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlanlari { get; set; } = string.Empty;
        public List<int> HizmetIdleri { get; set; } = new();
    }

    public class RandevuFormModeli : IValidatableObject
    {
        public int Id { get; set; }

        [Display(Name = "Klinik Filtresi")]
        public int? KlinikId { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen uygun bir veteriner hekim seçiniz.")]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
        [Display(Name = "Randevu Tarihi")]
        public DateOnly Tarih { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        [Required(ErrorMessage = "Randevu saati zorunludur.")]
        [Display(Name = "Başlangıç Saati")]
        public TimeOnly Saat { get; set; } = new TimeOnly(10, 0);

        public List<SelectListItem> Klinikler { get; set; } = new();
        public List<SelectListItem> EvcilHayvanlar { get; set; } = new();
        public List<RandevuHizmetSecenegi> Hizmetler { get; set; } = new();
        public List<RandevuHekimSecenegi> Veterinerler { get; set; } = new();

        public DateTime BirlesikTarihSaat => Tarih.ToDateTime(Saat);

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BirlesikTarihSaat <= DateTime.Now)
            {
                yield return new ValidationResult(
                    "Randevu tarih ve saati şu andan ileri bir zaman olmalıdır.",
                    new[] { nameof(Tarih), nameof(Saat) });
            }
        }
    }
}

