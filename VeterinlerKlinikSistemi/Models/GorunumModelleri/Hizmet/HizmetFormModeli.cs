using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Hizmet
{
    public class HizmetFormModeli
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 120 karakter arasında olmalıdır.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
        [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (Dakika)")]
        public int SureDakika { get; set; } = 30;

        [Required(ErrorMessage = "Ücret zorunludur.")]
        [Range(0, 1000000, ErrorMessage = "Ücret 0 veya daha büyük olmalıdır.")]
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        [Display(Name = "Aktif mi?")]
        public bool AktifMi { get; set; } = true;

        public List<SelectListItem> Klinikler { get; set; } = new();
    }
}

