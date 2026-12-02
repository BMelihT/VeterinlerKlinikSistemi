namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Hesap
{
    public class ProfilGorunumModeli
    {
        public string AdSoyad { get; set; } = string.Empty;
        public string Eposta { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? McpApiAnahtari { get; set; }
        public DateTime KayitTarihi { get; set; }
        public IList<string> Roller { get; set; } = new List<string>();
    }
}

