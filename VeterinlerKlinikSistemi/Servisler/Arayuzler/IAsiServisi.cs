using VeterinlerKlinikSistemi.Models.Varliklar;

namespace VeterinlerKlinikSistemi.Servisler.Arayuzler
{
    public interface IAsiServisi
    {
        Task<(List<AsiKaydi> Kayitlar, bool YetkisizMi)> AsiKayitlariniGetirAsync(
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi,
            int? evcilHayvanId = null);

        Task<(AsiKaydi? Kayit, bool YetkisizMi)> AsiKaydiGetirAsync(
            int id,
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi);

        Task<(bool Basarili, string? HataMesaji, AsiKaydi? Kayit)> AsiKaydiEkleAsync(AsiKaydi kayit);
        Task<(bool Basarili, string? HataMesaji)> AsiKaydiGuncelleAsync(AsiKaydi kayit);
        Task<(bool Basarili, string? HataMesaji)> AsiKaydiSilAsync(int id);
    }
}

