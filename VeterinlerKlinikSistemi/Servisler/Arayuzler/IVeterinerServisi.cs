using VeterinlerKlinikSistemi.Models.Varliklar;

namespace VeterinlerKlinikSistemi.Servisler.Arayuzler
{
    public interface IVeterinerServisi
    {
        Task<List<Veteriner>> TumVeterinerleriGetirAsync(
            int? klinikId = null,
            string? uzmanlik = null,
            bool sadeceAktif = false,
            string? sehir = null,
            int? hizmetId = null,
            DayOfWeek? musaitGun = null);

        Task<Veteriner?> VeterinerGetirAsync(int id, bool detaylariDahilEt = true);
        Task<Veteriner?> KullaniciIdIleVeterinerGetirAsync(string kullaniciId);

        Task<(bool Basarili, string? HataMesaji, Veteriner? Veteriner)> VeterinerEkleAsync(
            Veteriner veteriner,
            List<int> seciliHizmetIdleri);

        Task<(bool Basarili, string? HataMesaji)> VeterinerGuncelleAsync(
            Veteriner veteriner,
            List<int> seciliHizmetIdleri);

        Task<(bool Basarili, string? HataMesaji)> VeterinerSilAsync(int id);

        // Musaitlik saatleri
        Task<List<VeterinerMusaitlik>> MusaitlikleriGetirAsync(int veterinerId);
        Task<(bool Basarili, string? HataMesaji)> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik);
        Task<(bool Basarili, string? HataMesaji)> MusaitlikSilAsync(int musaitlikId, int veterinerId);

        // Kullanici eslestirme yardimcisi
        Task<List<Kullanici>> EslestirilebilirKullanicilariGetirAsync(int? haricVeterinerId = null);
    }
}

