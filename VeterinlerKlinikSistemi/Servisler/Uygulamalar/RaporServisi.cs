using Microsoft.EntityFrameworkCore;
using VeterinlerKlinikSistemi.DTOlar;
using VeterinlerKlinikSistemi.Models.Enumlar;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;
using VeterinlerKlinikSistemi.Veri;

namespace VeterinlerKlinikSistemi.Servisler.Uygulamalar
{
    public class RaporServisi : IRaporServisi
    {
        private readonly UygulamaDbContext _db;

        public RaporServisi(UygulamaDbContext db)
        {
            _db = db;
        }

        public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync(
            DateOnly? baslangic = null,
            DateOnly? bitis = null,
            int? klinikId = null)
        {
            var sorgu = _db.Randevular
                .Include(r => r.Hizmet)
                .Include(r => r.Klinik)
                .AsNoTracking();

            if (baslangic.HasValue)
            {
                var baslangicDt = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicTarihSaat >= baslangicDt);
            }

            if (bitis.HasValue)
            {
                var bitisDt = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicTarihSaat < bitisDt);
            }

            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(r => r.KlinikId == klinikId.Value);
            }

            var rapor = await sorgu
                .GroupBy(r => new
                {
                    r.HizmetId,
                    HizmetAd = r.Hizmet.Ad,
                    KlinikAd = r.Klinik.Ad
                })
                .Select(g => new HizmetCiroRaporDto
                {
                    HizmetId = g.Key.HizmetId,
                    HizmetAd = g.Key.HizmetAd,
                    KlinikAd = g.Key.KlinikAd,
                    ToplamRandevuSayisi = g.Count(),
                    TamamlananSayisi = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                    OnayliSayisi = g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                    BekleyenSayisi = g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                    ToplamCiro = g
                        .Where(r => r.Durum == RandevuDurumu.Tamamlandi || r.Durum == RandevuDurumu.Onaylandi)
                        .Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.ToplamCiro)
                .ThenByDescending(x => x.ToplamRandevuSayisi)
                .ToListAsync();

            return rapor;
        }

        public async Task<YonetimOzetDto> GenelOzetGetirAsync()
        {
            var klinikSayisi = await _db.Klinikler.CountAsync(k => k.AktifMi);
            var veterinerSayisi = await _db.Veterinerler.CountAsync(v => v.AktifMi);
            var evcilHayvanSayisi = await _db.EvcilHayvanlar.CountAsync();
            var toplamRandevu = await _db.Randevular.CountAsync();
            var bekleyenRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
            var toplamCiro = await _db.Randevular
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi || r.Durum == RandevuDurumu.Onaylandi)
                .SumAsync(r => (decimal?)r.Ucret) ?? 0m;

            return new YonetimOzetDto
            {
                KlinikSayisi = klinikSayisi,
                VeterinerSayisi = veterinerSayisi,
                EvcilHayvanSayisi = evcilHayvanSayisi,
                ToplamRandevuSayisi = toplamRandevu,
                BekleyenRandevuSayisi = bekleyenRandevu,
                ToplamCiro = toplamCiro
            };
        }

        public async Task<(EvcilHayvanAsiOzetDto? Ozet, bool YetkisizMi)> EvcilHayvanAsiOzetiGetirAsync(
            int evcilHayvanId,
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi)
        {
            var hayvan = await _db.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                    .ThenInclude(a => a.Veteriner)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

            if (hayvan is null)
            {
                return (null, false);
            }

            if (!tumunuGorebilirMi && hayvan.SahipId != istekYapanKullaniciId)
            {
                return (null, true);
            }

            return (AsiOzetineDonustur(hayvan), false);
        }

        public async Task<EvcilHayvanAsiOzetDto?> AdaGoreAsiOzetiGetirAsync(
            string sahipId,
            string hayvanAdi)
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return null;
            }

            var aranan = hayvanAdi.Trim();
            var hayvan = await _db.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                    .ThenInclude(a => a.Veteriner)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.SahipId == sahipId && e.Ad == aranan);

            return hayvan is null ? null : AsiOzetineDonustur(hayvan);
        }

        private static EvcilHayvanAsiOzetDto AsiOzetineDonustur(EvcilHayvan hayvan)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            var gecmisAsilar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    UygulayanHekim = a.Veteriner?.AdSoyad,
                    Notlar = a.Notlar,
                    GecikmisMi = a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value < bugun
                })
                .ToList();

            var yaklasanAsilar = hayvan.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi.HasValue)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    UygulayanHekim = a.Veteriner?.AdSoyad,
                    Notlar = a.Notlar,
                    GecikmisMi = a.SonrakiDozTarihi!.Value < bugun
                })
                .ToList();

            return new EvcilHayvanAsiOzetDto
            {
                EvcilHayvanId = hayvan.Id,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                GecmisAsilar = gecmisAsilar,
                YaklasanAsilar = yaklasanAsilar
            };
        }
    }
}

