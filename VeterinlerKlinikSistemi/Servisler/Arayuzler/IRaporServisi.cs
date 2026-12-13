using VeterinlerKlinikSistemi.DTOlar;

namespace VeterinlerKlinikSistemi.Servisler.Arayuzler
{
    public interface IRaporServisi
    {
        Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync(
            DateOnly? baslangic = null,
            DateOnly? bitis = null,
            int? klinikId = null);

        Task<YonetimOzetDto> GenelOzetGetirAsync();

        Task<(EvcilHayvanAsiOzetDto? Ozet, bool YetkisizMi)> EvcilHayvanAsiOzetiGetirAsync(
            int evcilHayvanId,
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi);

        Task<EvcilHayvanAsiOzetDto?> AdaGoreAsiOzetiGetirAsync(
            string sahipId,
            string hayvanAdi);
    }
}

