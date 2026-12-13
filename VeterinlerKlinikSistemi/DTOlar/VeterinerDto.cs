namespace VeterinlerKlinikSistemi.DTOlar
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAd { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlanlari { get; set; } = string.Empty;
        public List<string> VerebildigiHizmetler { get; set; } = new();
    }

    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlanlari { get; set; } = string.Empty;
        public int KlinikId { get; set; }
        public string KlinikAd { get; set; } = string.Empty;
        public List<string> BosSaatler { get; set; } = new();
    }
}

