namespace VeterinlerKlinikSistemi.Models.GorunumModelleri.Bildirim
{
    public class BildirimOgesiModeli
    {
        public string Baslik { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public string Etiket { get; set; } = string.Empty;
        /// <summary>
        /// "tehlike" | "uyari" | "basari" | "bilgi"
        /// </summary>
        public string Seviye { get; set; } = "bilgi";
        public string Kontrolcu { get; set; } = "Home";
        public string Aksiyon { get; set; } = "Index";
        public int? KayitId { get; set; }
    }

    public class BildirimKutusuModeli
    {
        public int ToplamSayi => Bildirimler.Count;
        public bool AcilUyariVarMi { get; set; }
        public string AltBaslik { get; set; } = string.Empty;
        public string BosDurumMesaji { get; set; } = "Yaklaşan aşı veya bekleyen bildirim yok";
        public List<BildirimOgesiModeli> Bildirimler { get; set; } = new();
    }
}
