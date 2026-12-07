using VeterinlerKlinikSistemi.Models.Varliklar;

namespace VeterinlerKlinikSistemi.Servisler.Arayuzler
{
    public interface IKlinikServisi
    {
        // Klinik islemleri
        Task<List<Klinik>> TumKlinikleriGetirAsync(bool sadeceAktif = false);
        Task<Klinik?> KlinikGetirAsync(int id, bool hizmetleriDahilEt = false);
        Task<(bool Basarili, string? HataMesaji, Klinik? Klinik)> KlinikEkleAsync(Klinik klinik);
        Task<(bool Basarili, string? HataMesaji)> KlinikGuncelleAsync(Klinik klinik);
        Task<(bool Basarili, string? HataMesaji)> KlinikSilAsync(int id);

        // Hizmet islemleri
        Task<List<Hizmet>> HizmetleriGetirAsync(int? klinikId = null, bool sadeceAktif = false);
        Task<Hizmet?> HizmetGetirAsync(int id);
        Task<(bool Basarili, string? HataMesaji, Hizmet? Hizmet)> HizmetEkleAsync(Hizmet hizmet);
        Task<(bool Basarili, string? HataMesaji)> HizmetGuncelleAsync(Hizmet hizmet);
        Task<(bool Basarili, string? HataMesaji)> HizmetSilAsync(int id);
    }
}

