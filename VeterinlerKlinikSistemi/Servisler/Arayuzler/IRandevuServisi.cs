using VeterinlerKlinikSistemi.Models.Enumlar;
using VeterinlerKlinikSistemi.Models.Varliklar;

namespace VeterinlerKlinikSistemi.Servisler.Arayuzler
{
    public class HekimUygunSaatModeli
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlanlari { get; set; } = string.Empty;
        public int KlinikId { get; set; }
        public string KlinikAd { get; set; } = string.Empty;
        public List<string> BosSaatler { get; set; } = new();
    }

    public interface IRandevuServisi
    {
        Task<List<Randevu>> RandevulariGetirAsync(
            string istekYapanKullaniciId,
            bool adminMi,
            bool veterinerMi,
            RandevuDurumu? durumFiltresi = null);

        Task<(Randevu? Randevu, bool YetkisizMi)> RandevuGetirAsync(
            int id,
            string istekYapanKullaniciId,
            bool adminMi,
            bool veterinerMi);

        Task<List<HekimUygunSaatModeli>> UygunSaatleriGetirAsync(
            int hizmetId,
            DateOnly tarih,
            int? veterinerId = null,
            int? haricRandevuId = null);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi, Randevu? Randevu)> RandevuOlusturAsync(
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime baslangicTarihSaat,
            string istekYapanKullaniciId,
            bool adminMi);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuGuncelleAsync(
            int randevuId,
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime baslangicTarihSaat,
            string istekYapanKullaniciId,
            bool adminMi);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuOnaylaAsync(
            int randevuId,
            string istekYapanKullaniciId,
            bool adminMi);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuReddetAsync(
            int randevuId,
            string? redNedeni,
            string istekYapanKullaniciId,
            bool adminMi);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuIptalEtAsync(
            int randevuId,
            string istekYapanKullaniciId,
            bool adminMi);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> MuayeneNotuKaydetVeTamamlaAsync(
            int randevuId,
            string muayeneNotu,
            string istekYapanKullaniciId,
            bool adminMi);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuSilAsync(
            int randevuId,
            string istekYapanKullaniciId,
            bool adminMi);
    }
}

