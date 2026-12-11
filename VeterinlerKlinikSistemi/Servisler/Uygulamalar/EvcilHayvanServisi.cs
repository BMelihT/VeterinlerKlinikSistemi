using Microsoft.EntityFrameworkCore;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;
using VeterinlerKlinikSistemi.Veri;

namespace VeterinlerKlinikSistemi.Servisler.Uygulamalar
{
    public class EvcilHayvanServisi : IEvcilHayvanServisi
    {
        private readonly UygulamaDbContext _db;

        public EvcilHayvanServisi(UygulamaDbContext db)
        {
            _db = db;
        }

        public async Task<List<EvcilHayvan>> EvcilHayvanlariGetirAsync(
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi,
            string? arama = null)
        {
            var sorgu = _db.EvcilHayvanlar
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .AsNoTracking();

            if (!tumunuGorebilirMi)
            {
                sorgu = sorgu.Where(e => e.SahipId == istekYapanKullaniciId);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var aranan = arama.Trim();
                sorgu = sorgu.Where(e =>
                    e.Ad.Contains(aranan) ||
                    e.Tur.Contains(aranan) ||
                    e.Irk.Contains(aranan) ||
                    e.Sahip.AdSoyad.Contains(aranan));
            }

            return await sorgu
                .OrderBy(e => e.Ad)
                .ToListAsync();
        }

        public async Task<(EvcilHayvan? Hayvan, bool YetkisizMi)> EvcilHayvanGetirAsync(
            int id,
            string istekYapanKullaniciId,
            bool tumunuGorebilirMi,
            bool detaylariDahilEt = true)
        {
            IQueryable<EvcilHayvan> sorgu = _db.EvcilHayvanlar.AsNoTracking();

            if (detaylariDahilEt)
            {
                sorgu = sorgu
                    .Include(e => e.Sahip)
                    .Include(e => e.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                        .ThenInclude(a => a.Veteriner)
                    .Include(e => e.Randevular.OrderByDescending(r => r.BaslangicTarihSaat))
                        .ThenInclude(r => r.Hizmet);
            }
            else
            {
                sorgu = sorgu.Include(e => e.Sahip);
            }

            var hayvan = await sorgu.FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan is null)
            {
                return (null, false);
            }

            if (!tumunuGorebilirMi && hayvan.SahipId != istekYapanKullaniciId)
            {
                return (null, true);
            }

            return (hayvan, false);
        }

        public async Task<EvcilHayvan?> AdaGoreKullaniciHayvaniGetirAsync(string sahipId, string hayvanAdi)
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return null;
            }

            var aranan = hayvanAdi.Trim();
            return await _db.EvcilHayvanlar
                .Include(e => e.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                    .ThenInclude(a => a.Veteriner)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.SahipId == sahipId && e.Ad == aranan);
        }

        public async Task<(bool Basarili, string? HataMesaji, EvcilHayvan? Hayvan)> EvcilHayvanEkleAsync(EvcilHayvan hayvan)
        {
            if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            {
                return (false, "Doğum tarihi bugünden ileri bir tarih olamaz.", null);
            }

            var sahipVarMi = await _db.Users.AnyAsync(u => u.Id == hayvan.SahipId);
            if (!sahipVarMi)
            {
                return (false, "Geçerli bir hayvan sahibi bulunamadı.", null);
            }

            hayvan.Ad = hayvan.Ad.Trim();
            hayvan.Tur = hayvan.Tur.Trim();
            hayvan.Irk = hayvan.Irk.Trim();
            hayvan.KayitTarihi = DateTime.UtcNow;

            _db.EvcilHayvanlar.Add(hayvan);
            await _db.SaveChangesAsync();

            return (true, null, hayvan);
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> EvcilHayvanGuncelleAsync(
            EvcilHayvan hayvan,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            var mevcut = await _db.EvcilHayvanlar.FindAsync(hayvan.Id);
            if (mevcut is null)
            {
                return (false, "Güncellenecek evcil hayvan bulunamadı.", false);
            }

            if (!adminMi && mevcut.SahipId != istekYapanKullaniciId)
            {
                return (false, "Başka bir üyeye ait evcil hayvan kaydını düzenleyemezsiniz.", true);
            }

            if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            {
                return (false, "Doğum tarihi bugünden ileri bir tarih olamaz.", false);
            }

            if (adminMi && !string.IsNullOrWhiteSpace(hayvan.SahipId))
            {
                var sahipVarMi = await _db.Users.AnyAsync(u => u.Id == hayvan.SahipId);
                if (!sahipVarMi)
                {
                    return (false, "Seçilen hayvan sahibi bulunamadı.", false);
                }
                mevcut.SahipId = hayvan.SahipId;
            }

            mevcut.Ad = hayvan.Ad.Trim();
            mevcut.Tur = hayvan.Tur.Trim();
            mevcut.Irk = hayvan.Irk.Trim();
            mevcut.DogumTarihi = hayvan.DogumTarihi;
            mevcut.Kilo = hayvan.Kilo;
            mevcut.FotografYolu = hayvan.FotografYolu;

            await _db.SaveChangesAsync();
            return (true, null, false);
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi, string? SilinecekFotografYolu)> EvcilHayvanSilAsync(
            int id,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            var hayvan = await _db.EvcilHayvanlar
                .Include(e => e.Randevular)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan is null)
            {
                return (false, "Silinecek evcil hayvan bulunamadı.", false, null);
            }

            if (!adminMi && hayvan.SahipId != istekYapanKullaniciId)
            {
                return (false, "Başka bir üyeye ait evcil hayvan kaydını silemezsiniz.", true, null);
            }

            if (hayvan.Randevular.Any())
            {
                return (false, "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.", false, null);
            }

            var eskiFoto = hayvan.FotografYolu;
            _db.EvcilHayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();

            return (true, null, false, eskiFoto);
        }

        public async Task<List<Kullanici>> HayvanSahipleriniGetirAsync()
        {
            return await _db.Users
                .OrderBy(u => u.AdSoyad)
                .AsNoTracking()
                .ToListAsync();
        }
    }
}

