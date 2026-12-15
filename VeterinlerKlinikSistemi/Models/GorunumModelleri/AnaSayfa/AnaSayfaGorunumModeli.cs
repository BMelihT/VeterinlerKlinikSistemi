using VeterinlerKlinikSistemi.Models.Varliklar;

namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.AnaSayfa
{
    public class AnaSayfaGorunumModeli
    {
        public int AktifKlinikSayisi { get; set; }
        public int AktifHizmetSayisi { get; set; }
        public int AktifVeterinerSayisi { get; set; }

        public List<Models.Varliklar.Klinik> OneCikanKlinikler { get; set; } = new();
        public List<Models.Varliklar.Hizmet> OneCikanHizmetler { get; set; } = new();
        public List<Models.Varliklar.Veteriner> OneCikanVeterinerler { get; set; } = new();
    }
}

