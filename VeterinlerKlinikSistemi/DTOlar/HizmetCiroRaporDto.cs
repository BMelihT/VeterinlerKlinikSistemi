namespace VeterinlerKlinikSistemi.DTOlar
{
    public class HizmetCiroRaporDto
    {
        public int HizmetId { get; set; }
        public string HizmetAd { get; set; } = string.Empty;
        public string KlinikAd { get; set; } = string.Empty;
        public int ToplamRandevuSayisi { get; set; }
        public int TamamlananSayisi { get; set; }
        public int OnayliSayisi { get; set; }
        public int BekleyenSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }

    public class YonetimOzetDto
    {
        public int KlinikSayisi { get; set; }
        public int VeterinerSayisi { get; set; }
        public int EvcilHayvanSayisi { get; set; }
        public int ToplamRandevuSayisi { get; set; }
        public int BekleyenRandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}

