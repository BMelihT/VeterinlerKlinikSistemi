using VeterinlerKlinikSistemi.Models.Enumlar;

namespace VeterinlerKlinikSistemi.Models.Sabitler
{
    public static class RandevuDurumYardimcisi
    {
        public static string Etiket(RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "Bekliyor",
            RandevuDurumu.Onaylandi => "Onaylandı",
            RandevuDurumu.Reddedildi => "Reddedildi",
            RandevuDurumu.Tamamlandi => "Tamamlandı",
            RandevuDurumu.IptalEdildi => "İptal Edildi",
            _ => durum.ToString()
        };

        public static string RozetSinifi(RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "bg-warning-subtle text-dark border border-warning-subtle",
            RandevuDurumu.Onaylandi => "bg-info-subtle text-dark border border-info-subtle",
            RandevuDurumu.Tamamlandi => "bg-success-subtle text-success border border-success-subtle",
            RandevuDurumu.Reddedildi => "bg-danger-subtle text-danger border border-danger-subtle",
            RandevuDurumu.IptalEdildi => "bg-secondary-subtle text-secondary border",
            _ => "bg-light text-dark border"
        };
    }
}

