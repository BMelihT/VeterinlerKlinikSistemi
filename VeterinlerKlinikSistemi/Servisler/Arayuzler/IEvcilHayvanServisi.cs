using VeterinlerKlinikSistemi.Models.Varliklar;

namespace VeterinlerKlinikSistemi.Servisler.Arayuzler
{
    public interface IEvcilHayvanServisi
    {
        Task<List<EvcilHayvan>> EvcilHayvanlariGetirAsync(
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi,
            string? arama = null);

        Task<(EvcilHayvan? Hayvan, bool YetkisizMi)> EvcilHayvanGetirAsync(
            int id,
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi,
            bool detaylariDahilEt = true);

        Task<EvcilHayvan?> AdaGoreKullaniciHayvaniGetirAsync(string sahipId, string hayvanAdi);

        Task<(bool Basarili, string? HataMesaji, EvcilHayvan? Hayvan)> EvcilHayvanEkleAsync(EvcilHayvan hayvan);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> EvcilHayvanGuncelleAsync(
            EvcilHayvan hayvan,
            string istekYapanKullaniciId,
            bool adminMi);

        Task<(bool Basarili, string? HataMesaji, bool YetkisizMi, string? SilinecekFotografYolu)> EvcilHayvanSilAsync(
            int id,
            string istekYapanKullaniciId,
            bool adminMi);

        Task<List<Kullanici>> HayvanSahipleriniGetirAsync();
    }
}

