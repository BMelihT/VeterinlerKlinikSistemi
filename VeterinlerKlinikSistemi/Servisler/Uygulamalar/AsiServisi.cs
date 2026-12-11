using Microsoft.EntityFrameworkCore;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;
using VeterinlerKlinikSistemi.Veri;

namespace VeterinlerKlinikSistemi.Servisler.Uygulamalar
{
    public class AsiServisi : IAsiServisi
    {
        private readonly UygulamaDbContext _db;

        public AsiServisi(UygulamaDbContext db)
        {
            _db = db;
        }

        public async Task<(List<AsiKaydi> Kayitlar, bool YetkisizMi)> AsiKayitlariniGetirAsync(
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi,
            int? evcilHayvanId = null)
        {
            if (evcilHayvanId.HasValue && !tumunuGorebilirMi)
            {
                var hayvan = await _db.EvcilHayvanlar
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == evcilHayvanId.Value);

                if (hayvan is not null && hayvan.SahipId != istekYapanKullaniciId)
                {
                    return (new List<AsiKaydi>(), true);
                }
            }

            var sorgu = _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                    .ThenInclude(e => e.Sahip)
                .Include(a => a.Veteriner)
                .AsNoTracking();

            if (!tumunuGorebilirMi)
            {
                sorgu = sorgu.Where(a => a.EvcilHayvan.SahipId == istekYapanKullaniciId);
            }

            if (evcilHayvanId.HasValue)
            {
                sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
            }

            var liste = await sorgu
                .OrderByDescending(a => a.YapildigiTarih)
                .ThenBy(a => a.AsiAdi)
                .ToListAsync();

            return (liste, false);
        }

        public async Task<(AsiKaydi? Kayit, bool YetkisizMi)> AsiKaydiGetirAsync(
            int id,
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi)
        {
            var kayit = await _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                    .ThenInclude(e => e.Sahip)
                .Include(a => a.Veteriner)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit is null)
            {
                return (null, false);
            }

            if (!tumunuGorebilirMi && kayit.EvcilHayvan.SahipId != istekYapanKullaniciId)
            {
                return (null, true);
            }

            return (kayit, false);
        }

        public async Task<(bool Basarili, string? HataMesaji, AsiKaydi? Kayit)> AsiKaydiEkleAsync(AsiKaydi kayit)
        {
            if (kayit.SonrakiDozTarihi.HasValue && kayit.SonrakiDozTarihi.Value <= kayit.YapildigiTarih)
            {
                return (false, "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", null);
            }

            var hayvanVarMi = await _db.EvcilHayvanlar.AnyAsync(e => e.Id == kayit.EvcilHayvanId);
            if (!hayvanVarMi)
            {
                return (false, "Seçilen evcil hayvan bulunamadı.", null);
            }

            if (kayit.VeterinerId.HasValue)
            {
                var vetVarMi = await _db.Veterinerler.AnyAsync(v => v.Id == kayit.VeterinerId.Value);
                if (!vetVarMi)
                {
                    return (false, "Seçilen veteriner hekim bulunamadı.", null);
                }
            }

            kayit.AsiAdi = kayit.AsiAdi.Trim();
            kayit.Notlar = kayit.Notlar?.Trim();

            _db.AsiKayitlari.Add(kayit);
            await _db.SaveChangesAsync();

            return (true, null, kayit);
        }

        public async Task<(bool Basarili, string? HataMesaji)> AsiKaydiGuncelleAsync(AsiKaydi kayit)
        {
            if (kayit.SonrakiDozTarihi.HasValue && kayit.SonrakiDozTarihi.Value <= kayit.YapildigiTarih)
            {
                return (false, "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
            }

            var mevcut = await _db.AsiKayitlari.FindAsync(kayit.Id);
            if (mevcut is null)
            {
                return (false, "Güncellenecek aşı kaydı bulunamadı.");
            }

            var hayvanVarMi = await _db.EvcilHayvanlar.AnyAsync(e => e.Id == kayit.EvcilHayvanId);
            if (!hayvanVarMi)
            {
                return (false, "Seçilen evcil hayvan bulunamadı.");
            }

            mevcut.EvcilHayvanId = kayit.EvcilHayvanId;
            mevcut.VeterinerId = kayit.VeterinerId;
            mevcut.AsiAdi = kayit.AsiAdi.Trim();
            mevcut.YapildigiTarih = kayit.YapildigiTarih;
            mevcut.SonrakiDozTarihi = kayit.SonrakiDozTarihi;
            mevcut.Notlar = kayit.Notlar?.Trim();

            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Basarili, string? HataMesaji)> AsiKaydiSilAsync(int id)
        {
            var mevcut = await _db.AsiKayitlari.FindAsync(id);
            if (mevcut is null)
            {
                return (false, "Silinecek aşı kaydı bulunamadı.");
            }

            _db.AsiKayitlari.Remove(mevcut);
            await _db.SaveChangesAsync();
            return (true, null);
        }
    }
}

