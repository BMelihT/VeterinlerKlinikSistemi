using System.ComponentModel.DataAnnotations;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Randevu
{
    public class MuayeneNotuFormModeli
    {
        [Required]
        public int RandevuId { get; set; }

        [Required(ErrorMessage = "Muayene notu zorunludur.")]
        [StringLength(2000, MinimumLength = 3, ErrorMessage = "Muayene notu 3 ile 2000 karakter arasında olmalıdır.")]
        [Display(Name = "Hekim Muayene Notu")]
        public string MuayeneNotu { get; set; } = string.Empty;
    }

    public class RandevuRedFormModeli
    {
        [Required]
        public int RandevuId { get; set; }

        [StringLength(500, ErrorMessage = "Red nedeni en fazla 500 karakter olabilir.")]
        [Display(Name = "Red Nedeni (İsteğe Bağlı)")]
        public string? RedNedeni { get; set; }
    }
}

