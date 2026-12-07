using Microsoft.EntityFrameworkCore;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;
using VeterinlerKlinikSistemi.Veri;

namespace VeterinlerKlinikSistemi.Servisler.Uygulamalar
{
    public class KlinikServisi : IKlinikServisi
    {
        private readonly UygulamaDbContext _db;

        public KlinikServisi(UygulamaDbContext db)
        {
            _db = db;
        }

        public async Task<List<Klinik>> TumKlinikleriGetirAsync(bool sadeceAktif = false)
        {
            var sorgu = _db.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .AsNoTracking();

            if (sadeceAktif)
            {
                sorgu = sorgu.Where(k => k.AktifMi);
            }

            return await sorgu
                .OrderBy(k => k.Ad)
                .ToListAsync();
        }

        public async Task<Klinik?> KlinikGetirAsync(int id, bool hizmetleriDahilEt = false)
        {
            IQueryable<Klinik> sorgu = _db.Klinikler.AsNoTracking();

            if (hizmetleriDahilEt)
            {
                sorgu = sorgu
                    .Include(k => k.Hizmetler.OrderBy(h => h.Ad))
                    .Include(k => k.Veterinerler.OrderBy(v => v.AdSoyad));
            }

            return await sorgu.FirstOrDefaultAsync(k => k.Id == id);
        }

        public async Task<(bool Basarili, string? HataMesaji, Klinik? Klinik)> KlinikEkleAsync(Klinik klinik)
        {
            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                return (false, "Kapanış saati açılış saatinden sonra olmalıdır.", null);
            }

            klinik.Ad = klinik.Ad.Trim();
            klinik.Adres = klinik.Adres.Trim();
            klinik.Telefon = klinik.Telefon.Trim();
            klinik.Eposta = klinik.Eposta?.Trim();
            klinik.OlusturulmaTarihi = DateTime.UtcNow;

            _db.Klinikler.Add(klinik);
            await _db.SaveChangesAsync();

            return (true, null, klinik);
        }

        public async Task<(bool Basarili, string? HataMesaji)> KlinikGuncelleAsync(Klinik klinik)
        {
            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                return (false, "Kapanış saati açılış saatinden sonra olmalıdır.");
            }

            var mevcut = await _db.Klinikler.FindAsync(klinik.Id);
            if (mevcut is null)
            {
                return (false, "Güncellenecek klinik bulunamadı.");
            }

            mevcut.Ad = klinik.Ad.Trim();
            mevcut.Adres = klinik.Adres.Trim();
            mevcut.Telefon = klinik.Telefon.Trim();
            mevcut.Eposta = klinik.Eposta?.Trim();
            mevcut.AcilisSaati = klinik.AcilisSaati;
            mevcut.KapanisSaati = klinik.KapanisSaati;
            mevcut.AktifMi = klinik.AktifMi;

            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Basarili, string? HataMesaji)> KlinikSilAsync(int id)
        {
            var klinik = await _db.Klinikler
                .Include(k => k.Veterinerler)
                .Include(k => k.Randevular)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik is null)
            {
                return (false, "Silinecek klinik bulunamadı.");
            }

            if (klinik.Randevular.Any())
            {
                return (false, "Bu kliniğe ait randevu kayıtları bulunduğu için silinemez. İsterseniz kliniği pasif duruma alabilirsiniz.");
            }

            if (klinik.Veterinerler.Any())
            {
                return (false, "Bu klinikte görevli veteriner hekimler bulunduğu için silinemez. Önce hekimlerin kliniğini değiştiriniz.");
            }

            _db.Klinikler.Remove(klinik);
            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<List<Hizmet>> HizmetleriGetirAsync(int? klinikId = null, bool sadeceAktif = false)
        {
            var sorgu = _db.Hizmetler
                .Include(h => h.Klinik)
                .AsNoTracking();

            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(h => h.KlinikId == klinikId.Value);
            }

            if (sadeceAktif)
            {
                sorgu = sorgu.Where(h => h.AktifMi && h.Klinik.AktifMi);
            }

            return await sorgu
                .OrderBy(h => h.Klinik.Ad)
                .ThenBy(h => h.Ad)
                .ToListAsync();
        }

        public async Task<Hizmet?> HizmetGetirAsync(int id)
        {
            return await _db.Hizmetler
                .Include(h => h.Klinik)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);
        }

        public async Task<(bool Basarili, string? HataMesaji, Hizmet? Hizmet)> HizmetEkleAsync(Hizmet hizmet)
        {
            var klinikVarMi = await _db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId);
            if (!klinikVarMi)
            {
                return (false, "Seçilen klinik bulunamadı.", null);
            }

            hizmet.Ad = hizmet.Ad.Trim();
            hizmet.Aciklama = hizmet.Aciklama?.Trim();

            _db.Hizmetler.Add(hizmet);
            await _db.SaveChangesAsync();

            return (true, null, hizmet);
        }

        public async Task<(bool Basarili, string? HataMesaji)> HizmetGuncelleAsync(Hizmet hizmet)
        {
            var mevcut = await _db.Hizmetler.FindAsync(hizmet.Id);
            if (mevcut is null)
            {
                return (false, "Güncellenecek hizmet bulunamadı.");
            }

            var klinikVarMi = await _db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId);
            if (!klinikVarMi)
            {
                return (false, "Seçilen klinik bulunamadı.");
            }

            mevcut.KlinikId = hizmet.KlinikId;
            mevcut.Ad = hizmet.Ad.Trim();
            mevcut.Aciklama = hizmet.Aciklama?.Trim();
            mevcut.SureDakika = hizmet.SureDakika;
            mevcut.Ucret = hizmet.Ucret;
            mevcut.AktifMi = hizmet.AktifMi;

            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Basarili, string? HataMesaji)> HizmetSilAsync(int id)
        {
            var hizmet = await _db.Hizmetler
                .Include(h => h.Randevular)
                .Include(h => h.VeterinerHizmetleri)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet is null)
            {
                return (false, "Silinecek hizmet bulunamadı.");
            }

            if (hizmet.Randevular.Any())
            {
                return (false, "Bu hizmete ait randevu kayıtları bulunduğu için silinemez. İsterseniz hizmeti pasif duruma alabilirsiniz.");
            }

            if (hizmet.VeterinerHizmetleri.Any())
            {
                _db.VeterinerHizmetleri.RemoveRange(hizmet.VeterinerHizmetleri);
            }

            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();
            return (true, null);
        }
    }
}

