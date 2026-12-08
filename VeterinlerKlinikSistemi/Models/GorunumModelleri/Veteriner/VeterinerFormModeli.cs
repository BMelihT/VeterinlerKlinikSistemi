using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Veteriner
{
    public class HizmetSecenekModeli
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class VeterinerFormModeli
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }

        [Display(Name = "Bağlı Kullanıcı Hesabı (İsteğe Bağlı)")]
        public string? KullaniciId { get; set; }

        [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
        [StringLength(120, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 120 karakter arasında olmalıdır.")]
        [Display(Name = "Hekim Adı Soyadı")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(250, MinimumLength = 2, ErrorMessage = "Uzmanlık alanları en az 2, en fazla 250 karakter olmalıdır.")]
        [Display(Name = "Uzmanlık Alanları")]
        public string UzmanlikAlanlari { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
        [Display(Name = "Biyografi")]
        public string? Biyografi { get; set; }

        [Display(Name = "Aktif mi?")]
        public bool AktifMi { get; set; } = true;

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SeciliHizmetIdleri { get; set; } = new();

        public List<SelectListItem> Klinikler { get; set; } = new();
        public List<SelectListItem> Kullanicilar { get; set; } = new();
        public List<HizmetSecenekModeli> TumHizmetler { get; set; } = new();
    }
}

