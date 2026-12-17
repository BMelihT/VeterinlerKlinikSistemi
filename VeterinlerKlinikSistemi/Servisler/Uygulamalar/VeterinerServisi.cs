using Microsoft.EntityFrameworkCore;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;
using VeterinlerKlinikSistemi.Veri;

namespace VeterinlerKlinikSistemi.Servisler.Uygulamalar
{
    public class VeterinerServisi : IVeterinerServisi
    {
        private readonly UygulamaDbContext _db;

        public VeterinerServisi(UygulamaDbContext db)
        {
            _db = db;
        }

        public async Task<List<Veteriner>> TumVeterinerleriGetirAsync(
            int? klinikId = null,
            string? uzmanlik = null,
            bool sadeceAktif = false,
            string? sehir = null,
            int? hizmetId = null,
            DayOfWeek? musaitGun = null)
        {
            var sorgu = _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Kullanici)
                .Include(v => v.VeterinerHizmetleri)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .AsNoTracking();

            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);
            }

            if (!string.IsNullOrWhiteSpace(sehir))
            {
                var arananSehir = sehir.Trim();
                sorgu = sorgu.Where(v => v.Klinik.Adres.Contains(arananSehir));
            }

            if (hizmetId.HasValue)
            {
                sorgu = sorgu.Where(v => v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId.Value));
            }

            if (musaitGun.HasValue)
            {
                sorgu = sorgu.Where(v => v.Musaitlikler.Any(m => m.Gun == musaitGun.Value));
            }

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                var aranan = uzmanlik.Trim();
                sorgu = sorgu.Where(v =>
                    v.UzmanlikAlanlari.Contains(aranan) ||
                    v.AdSoyad.Contains(aranan));
            }

            if (sadeceAktif)
            {
                sorgu = sorgu.Where(v => v.AktifMi && v.Klinik.AktifMi);
            }

            return await sorgu
                .OrderBy(v => v.Klinik.Ad)
                .ThenBy(v => v.AdSoyad)
                .ToListAsync();
        }

        public async Task<Veteriner?> VeterinerGetirAsync(int id, bool detaylariDahilEt = true)
        {
            IQueryable<Veteriner> sorgu = _db.Veterinerler.AsNoTracking();

            if (detaylariDahilEt)
            {
                sorgu = sorgu
                    .Include(v => v.Klinik)
                    .Include(v => v.Kullanici)
                    .Include(v => v.VeterinerHizmetleri)
                        .ThenInclude(vh => vh.Hizmet)
                    .Include(v => v.Musaitlikler);
            }

            return await sorgu.FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<Veteriner?> KullaniciIdIleVeterinerGetirAsync(string kullaniciId)
        {
            return await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
        }

        public async Task<(bool Basarili, string? HataMesaji, Veteriner? Veteriner)> VeterinerEkleAsync(
            Veteriner veteriner,
            List<int> seciliHizmetIdleri)
        {
            var klinik = await _db.Klinikler.FindAsync(veteriner.KlinikId);
            if (klinik is null)
            {
                return (false, "Seçilen klinik bulunamadı.", null);
            }

            if (!string.IsNullOrWhiteSpace(veteriner.KullaniciId))
            {
                var baskaHekimeBagliMi = await _db.Veterinerler
                    .AnyAsync(v => v.KullaniciId == veteriner.KullaniciId);
                if (baskaHekimeBagliMi)
                {
                    return (false, "Seçilen kullanıcı hesabı zaten başka bir veteriner hekime bağlı.", null);
                }
            }
            else
            {
                veteriner.KullaniciId = null;
            }

            // Sadece secilen klinige ait gecerli hizmetleri al
            var gecerliHizmetIdleri = await _db.Hizmetler
                .Where(h => h.KlinikId == veteriner.KlinikId && seciliHizmetIdleri.Contains(h.Id))
                .Select(h => h.Id)
                .ToListAsync();

            veteriner.AdSoyad = veteriner.AdSoyad.Trim();
            veteriner.UzmanlikAlanlari = veteriner.UzmanlikAlanlari.Trim();
            veteriner.Biyografi = veteriner.Biyografi?.Trim();

            foreach (var hizmetId in gecerliHizmetIdleri.Distinct())
            {
                veteriner.VeterinerHizmetleri.Add(new VeterinerHizmet
                {
                    HizmetId = hizmetId
                });
            }

            _db.Veterinerler.Add(veteriner);
            await _db.SaveChangesAsync();

            return (true, null, veteriner);
        }

        public async Task<(bool Basarili, string? HataMesaji)> VeterinerGuncelleAsync(
            Veteriner veteriner,
            List<int> seciliHizmetIdleri)
        {
            var mevcut = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetleri)
                .FirstOrDefaultAsync(v => v.Id == veteriner.Id);

            if (mevcut is null)
            {
                return (false, "Güncellenecek veteriner hekim bulunamadı.");
            }

            var klinikVarMi = await _db.Klinikler.AnyAsync(k => k.Id == veteriner.KlinikId);
            if (!klinikVarMi)
            {
                return (false, "Seçilen klinik bulunamadı.");
            }

            var yeniKullaniciId = string.IsNullOrWhiteSpace(veteriner.KullaniciId) ? null : veteriner.KullaniciId;
            if (yeniKullaniciId is not null)
            {
                var baskaHekimeBagliMi = await _db.Veterinerler
                    .AnyAsync(v => v.KullaniciId == yeniKullaniciId && v.Id != veteriner.Id);
                if (baskaHekimeBagliMi)
                {
                    return (false, "Seçilen kullanıcı hesabı zaten başka bir veteriner hekime bağlı.");
                }
            }

            mevcut.KlinikId = veteriner.KlinikId;
            mevcut.KullaniciId = yeniKullaniciId;
            mevcut.AdSoyad = veteriner.AdSoyad.Trim();
            mevcut.UzmanlikAlanlari = veteriner.UzmanlikAlanlari.Trim();
            mevcut.Biyografi = veteriner.Biyografi?.Trim();
            mevcut.AktifMi = veteriner.AktifMi;

            // Hizmet eslestirmelerini guncelle
            var gecerliHizmetIdleri = await _db.Hizmetler
                .Where(h => h.KlinikId == veteriner.KlinikId && seciliHizmetIdleri.Contains(h.Id))
                .Select(h => h.Id)
                .ToListAsync();

            _db.VeterinerHizmetleri.RemoveRange(mevcut.VeterinerHizmetleri);
            foreach (var hizmetId in gecerliHizmetIdleri.Distinct())
            {
                mevcut.VeterinerHizmetleri.Add(new VeterinerHizmet
                {
                    VeterinerId = mevcut.Id,
                    HizmetId = hizmetId
                });
            }

            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Basarili, string? HataMesaji)> VeterinerSilAsync(int id)
        {
            var veteriner = await _db.Veterinerler
                .Include(v => v.Randevular)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner is null)
            {
                return (false, "Silinecek veteriner hekim bulunamadı.");
            }

            if (veteriner.Randevular.Any())
            {
                return (false, "Bu hekime ait randevu kayıtları bulunduğu için silinemez. İsterseniz hekimi pasif duruma alabilirsiniz.");
            }

            _db.Veterinerler.Remove(veteriner);
            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<List<VeterinerMusaitlik>> MusaitlikleriGetirAsync(int veterinerId)
        {
            var liste = await _db.VeterinerMusaitlikleri
                .Where(m => m.VeterinerId == veterinerId)
                .AsNoTracking()
                .ToListAsync();

            return liste
                .OrderBy(m => GunYardimcisi.SiraNo(m.Gun))
                .ThenBy(m => m.BaslangicSaati)
                .ToList();
        }

        public async Task<(bool Basarili, string? HataMesaji)> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik)
        {
            if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
            {
                return (false, "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            var veteriner = await _db.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == musaitlik.VeterinerId);

            if (veteriner is null)
            {
                return (false, "Veteriner hekim bulunamadı.");
            }

            if (musaitlik.BaslangicSaati < veteriner.Klinik.AcilisSaati ||
                musaitlik.BitisSaati > veteriner.Klinik.KapanisSaati)
            {
                return (false,
                    $"Müsaitlik saatleri kliniğin çalışma saatleri ({veteriner.Klinik.AcilisSaati:HH:mm} - {veteriner.Klinik.KapanisSaati:HH:mm}) içinde olmalıdır.");
            }

            var cakismaVarMi = await _db.VeterinerMusaitlikleri.AnyAsync(m =>
                m.VeterinerId == musaitlik.VeterinerId &&
                m.Gun == musaitlik.Gun &&
                m.BaslangicSaati < musaitlik.BitisSaati &&
                musaitlik.BaslangicSaati < m.BitisSaati);

            if (cakismaVarMi)
            {
                return (false, $"{GunYardimcisi.TurkceAd(musaitlik.Gun)} günü için seçilen saat aralığı mevcut bir müsaitlik kaydıyla çakışıyor.");
            }

            _db.VeterinerMusaitlikleri.Add(musaitlik);
            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Basarili, string? HataMesaji)> MusaitlikSilAsync(int musaitlikId, int veterinerId)
        {
            var kayit = await _db.VeterinerMusaitlikleri
                .FirstOrDefaultAsync(m => m.Id == musaitlikId && m.VeterinerId == veterinerId);

            if (kayit is null)
            {
                return (false, "Silinecek müsaitlik kaydı bulunamadı.");
            }

            _db.VeterinerMusaitlikleri.Remove(kayit);
            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<List<Kullanici>> EslestirilebilirKullanicilariGetirAsync(int? haricVeterinerId = null)
        {
            var bagliKullaniciIdleri = await _db.Veterinerler
                .Where(v => v.KullaniciId != null && (!haricVeterinerId.HasValue || v.Id != haricVeterinerId.Value))
                .Select(v => v.KullaniciId!)
                .ToListAsync();

            return await _db.Users
                .Where(u => !bagliKullaniciIdleri.Contains(u.Id))
                .OrderBy(u => u.AdSoyad)
                .AsNoTracking()
                .ToListAsync();
        }
    }
}

