using Microsoft.EntityFrameworkCore;
using VeterinlerKlinikSistemi.Models.Enumlar;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;
using VeterinlerKlinikSistemi.Veri;

namespace VeterinlerKlinikSistemi.Servisler.Uygulamalar
{
    public class RandevuServisi : IRandevuServisi
    {
        private readonly UygulamaDbContext _db;

        public RandevuServisi(UygulamaDbContext db)
        {
            _db = db;
        }

        public async Task<List<Randevu>> RandevulariGetirAsync(
            string istekYapanKullaniciId,
            bool adminMi,
            bool veterinerMi,
            RandevuDurumu? durumFiltresi = null)
        {
            var sorgu = _db.Randevular
                .Include(r => r.Klinik)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsNoTracking();

            if (!adminMi)
            {
                if (veterinerMi)
                {
                    sorgu = sorgu.Where(r => r.Veteriner.KullaniciId == istekYapanKullaniciId);
                }
                else
                {
                    sorgu = sorgu.Where(r => r.EvcilHayvan.SahipId == istekYapanKullaniciId);
                }
            }

            if (durumFiltresi.HasValue)
            {
                sorgu = sorgu.Where(r => r.Durum == durumFiltresi.Value);
            }

            return await sorgu
                .OrderByDescending(r => r.BaslangicTarihSaat)
                .ToListAsync();
        }

        public async Task<(Randevu? Randevu, bool YetkisizMi)> RandevuGetirAsync(
            int id,
            string istekYapanKullaniciId,
            bool adminMi,
            bool veterinerMi)
        {
            var randevu = await _db.Randevular
                .Include(r => r.Klinik)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu is null)
            {
                return (null, false);
            }

            if (!ErisebilirMi(randevu, istekYapanKullaniciId, adminMi, veterinerMi))
            {
                return (null, true);
            }

            return (randevu, false);
        }

        public async Task<List<HekimUygunSaatModeli>> UygunSaatleriGetirAsync(
            int hizmetId,
            DateOnly tarih,
            int? veterinerId = null,
            int? haricRandevuId = null)
        {
            var sonuc = new List<HekimUygunSaatModeli>();

            var hizmet = await _db.Hizmetler
                .Include(h => h.Klinik)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == hizmetId && h.AktifMi && h.Klinik.AktifMi);

            if (hizmet is null)
            {
                return sonuc;
            }

            var bugun = DateOnly.FromDateTime(DateTime.Now);
            if (tarih < bugun)
            {
                return sonuc;
            }

            var hekimSorgu = _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetleri)
                .Where(v => v.AktifMi &&
                            v.KlinikId == hizmet.KlinikId &&
                            v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId))
                .AsNoTracking();

            if (veterinerId.HasValue)
            {
                hekimSorgu = hekimSorgu.Where(v => v.Id == veterinerId.Value);
            }

            var hekimler = await hekimSorgu.OrderBy(v => v.AdSoyad).ToListAsync();
            if (!hekimler.Any())
            {
                return sonuc;
            }

            var gunBaslangici = tarih.ToDateTime(TimeOnly.MinValue);
            var gunBitisi = tarih.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var hekimIdleri = hekimler.Select(v => v.Id).ToList();

            var mevcutRandevular = await _db.Randevular
                .Where(r => hekimIdleri.Contains(r.VeterinerId) &&
                            (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value) &&
                            r.Durum != RandevuDurumu.Reddedildi &&
                            r.Durum != RandevuDurumu.IptalEdildi &&
                            r.BaslangicTarihSaat < gunBitisi &&
                            gunBaslangici < r.BitisTarihSaat)
                .AsNoTracking()
                .ToListAsync();

            var simdi = DateTime.Now;
            const int adimDakika = 30;

            foreach (var hekim in hekimler)
            {
                var oGunMusaitlikleri = hekim.Musaitlikler
                    .Where(m => m.Gun == tarih.DayOfWeek)
                    .OrderBy(m => m.BaslangicSaati)
                    .ToList();

                var hekimRandevulari = mevcutRandevular
                    .Where(r => r.VeterinerId == hekim.Id)
                    .ToList();

                var bosSaatler = new List<string>();

                foreach (var aralik in oGunMusaitlikleri)
                {
                    var altSinir = aralik.BaslangicSaati > hizmet.Klinik.AcilisSaati
                        ? aralik.BaslangicSaati
                        : hizmet.Klinik.AcilisSaati;

                    var ustSinir = aralik.BitisSaati < hizmet.Klinik.KapanisSaati
                        ? aralik.BitisSaati
                        : hizmet.Klinik.KapanisSaati;

                    var adayBaslangic = tarih.ToDateTime(altSinir);
                    var aralikSonu = tarih.ToDateTime(ustSinir);

                    while (adayBaslangic.AddMinutes(hizmet.SureDakika) <= aralikSonu)
                    {
                        var adayBitis = adayBaslangic.AddMinutes(hizmet.SureDakika);

                        if (adayBaslangic > simdi)
                        {
                            var cakismaVar = hekimRandevulari.Any(r =>
                                r.BaslangicTarihSaat < adayBitis &&
                                adayBaslangic < r.BitisTarihSaat);

                            if (!cakismaVar)
                            {
                                var saatMetni = adayBaslangic.ToString("HH:mm");
                                if (!bosSaatler.Contains(saatMetni))
                                {
                                    bosSaatler.Add(saatMetni);
                                }
                            }
                        }

                        adayBaslangic = adayBaslangic.AddMinutes(adimDakika);
                    }
                }

                sonuc.Add(new HekimUygunSaatModeli
                {
                    VeterinerId = hekim.Id,
                    VeterinerAdSoyad = hekim.AdSoyad,
                    UzmanlikAlanlari = hekim.UzmanlikAlanlari,
                    KlinikId = hekim.KlinikId,
                    KlinikAd = hekim.Klinik.Ad,
                    BosSaatler = bosSaatler
                });
            }

            return sonuc;
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi, Randevu? Randevu)> RandevuOlusturAsync(
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime baslangicTarihSaat,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            var dogrulama = await RandevuKurallariniDogrulaAsync(
                evcilHayvanId,
                hizmetId,
                veterinerId,
                baslangicTarihSaat,
                istekYapanKullaniciId,
                adminMi,
                haricRandevuId: null);

            if (!dogrulama.Basarili)
            {
                return (false, dogrulama.HataMesaji, dogrulama.YetkisizMi, null);
            }

            var hizmet = dogrulama.Hizmet!;
            var bitisTarihSaat = baslangicTarihSaat.AddMinutes(hizmet.SureDakika);

            var yeniRandevu = new Randevu
            {
                KlinikId = hizmet.KlinikId,
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                BaslangicTarihSaat = baslangicTarihSaat,
                BitisTarihSaat = bitisTarihSaat,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturulmaTarihi = DateTime.UtcNow
            };

            _db.Randevular.Add(yeniRandevu);
            await _db.SaveChangesAsync();

            return (true, null, false, yeniRandevu);
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuGuncelleAsync(
            int randevuId,
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime baslangicTarihSaat,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            var mevcut = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (mevcut is null)
            {
                return (false, "Güncellenecek randevu bulunamadı.", false);
            }

            if (!adminMi && mevcut.EvcilHayvan.SahipId != istekYapanKullaniciId)
            {
                return (false, "Başka bir üyeye ait randevuyu düzenleyemezsiniz.", true);
            }

            if (!adminMi && mevcut.Durum != RandevuDurumu.Bekliyor)
            {
                return (false, "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.", false);
            }

            var dogrulama = await RandevuKurallariniDogrulaAsync(
                evcilHayvanId,
                hizmetId,
                veterinerId,
                baslangicTarihSaat,
                istekYapanKullaniciId,
                adminMi,
                haricRandevuId: randevuId);

            if (!dogrulama.Basarili)
            {
                return (false, dogrulama.HataMesaji, dogrulama.YetkisizMi);
            }

            var hizmet = dogrulama.Hizmet!;
            mevcut.KlinikId = hizmet.KlinikId;
            mevcut.EvcilHayvanId = evcilHayvanId;
            mevcut.VeterinerId = veterinerId;
            mevcut.HizmetId = hizmetId;
            mevcut.BaslangicTarihSaat = baslangicTarihSaat;
            mevcut.BitisTarihSaat = baslangicTarihSaat.AddMinutes(hizmet.SureDakika);
            mevcut.SureDakika = hizmet.SureDakika;
            mevcut.Ucret = hizmet.Ucret;

            await _db.SaveChangesAsync();
            return (true, null, false);
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuOnaylaAsync(
            int randevuId,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            var randevu = await _db.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu is null)
            {
                return (false, "Randevu bulunamadı.", false);
            }

            if (!adminMi && randevu.Veteriner.KullaniciId != istekYapanKullaniciId)
            {
                return (false, "Yalnızca kendi randevularınızı onaylayabilirsiniz.", true);
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return (false, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.", false);
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            randevu.RedNedeni = null;
            await _db.SaveChangesAsync();

            return (true, null, false);
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuReddetAsync(
            int randevuId,
            string? redNedeni,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            var randevu = await _db.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu is null)
            {
                return (false, "Randevu bulunamadı.", false);
            }

            if (!adminMi && randevu.Veteriner.KullaniciId != istekYapanKullaniciId)
            {
                return (false, "Yalnızca kendi randevularınızı reddedebilirsiniz.", true);
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            {
                return (false, "Bu durumdaki randevu reddedilemez.", false);
            }

            randevu.Durum = RandevuDurumu.Reddedildi;
            randevu.RedNedeni = string.IsNullOrWhiteSpace(redNedeni) ? null : redNedeni.Trim();
            await _db.SaveChangesAsync();

            return (true, null, false);
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuIptalEtAsync(
            int randevuId,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu is null)
            {
                return (false, "Randevu bulunamadı.", false);
            }

            if (!adminMi && randevu.EvcilHayvan.SahipId != istekYapanKullaniciId)
            {
                return (false, "Başka bir üyeye ait randevuyu iptal edemezsiniz.", true);
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            {
                return (false, "Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.", false);
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _db.SaveChangesAsync();

            return (true, null, false);
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> MuayeneNotuKaydetVeTamamlaAsync(
            int randevuId,
            string muayeneNotu,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            if (string.IsNullOrWhiteSpace(muayeneNotu))
            {
                return (false, "Muayene notu boş bırakılamaz.", false);
            }

            var randevu = await _db.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu is null)
            {
                return (false, "Randevu bulunamadı.", false);
            }

            if (!adminMi && randevu.Veteriner.KullaniciId != istekYapanKullaniciId)
            {
                return (false, "Yalnızca kendi randevularınıza muayene notu girebilirsiniz.", true);
            }

            if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                return (false, "Muayene notu girebilmek için randevunun 'Onaylandı' veya 'Tamamlandı' durumunda olması gerekir.", false);
            }

            randevu.Durum = RandevuDurumu.Tamamlandi;
            randevu.MuayeneNotu = muayeneNotu.Trim();
            await _db.SaveChangesAsync();

            return (true, null, false);
        }

        public async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi)> RandevuSilAsync(
            int randevuId,
            string istekYapanKullaniciId,
            bool adminMi)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu is null)
            {
                return (false, "Silinecek randevu bulunamadı.", false);
            }

            if (!adminMi && randevu.EvcilHayvan.SahipId != istekYapanKullaniciId)
            {
                return (false, "Başka bir üyeye ait randevuyu silemezsiniz.", true);
            }

            if (!adminMi && randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return (false, "Yalnızca 'Bekliyor' durumundaki randevular silinebilir; onaylı randevuları iptal edebilirsiniz.", false);
            }

            _db.Randevular.Remove(randevu);
            await _db.SaveChangesAsync();

            return (true, null, false);
        }

        private static bool ErisebilirMi(
            Randevu randevu,
            string istekYapanKullaniciId,
            bool adminMi,
            bool veterinerMi)
        {
            if (adminMi)
            {
                return true;
            }

            if (veterinerMi && randevu.Veteriner.KullaniciId == istekYapanKullaniciId)
            {
                return true;
            }

            return randevu.EvcilHayvan.SahipId == istekYapanKullaniciId;
        }

        private async Task<(bool Basarili, string? HataMesaji, bool YetkisizMi, Hizmet? Hizmet)> RandevuKurallariniDogrulaAsync(
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime baslangicTarihSaat,
            string istekYapanKullaniciId,
            bool adminMi,
            int? haricRandevuId)
        {
            // Saniye ve milisaniyeyi sifirla
            baslangicTarihSaat = new DateTime(
                baslangicTarihSaat.Year,
                baslangicTarihSaat.Month,
                baslangicTarihSaat.Day,
                baslangicTarihSaat.Hour,
                baslangicTarihSaat.Minute,
                0);

            if (baslangicTarihSaat <= DateTime.Now)
            {
                return (false, "Geçmiş bir tarih veya saat için randevu oluşturulamaz.", false, null);
            }

            var hayvan = await _db.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

            if (hayvan is null)
            {
                return (false, "Seçilen evcil hayvan bulunamadı.", false, null);
            }

            if (!adminMi && hayvan.SahipId != istekYapanKullaniciId)
            {
                return (false, "Yalnızca kendi evcil hayvanınız için randevu alabilirsiniz.", true, null);
            }

            var hizmet = await _db.Hizmetler
                .Include(h => h.Klinik)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet is null || !hizmet.AktifMi || !hizmet.Klinik.AktifMi)
            {
                return (false, "Seçilen hizmet veya bağlı olduğu klinik aktif değil.", false, null);
            }

            var bitisTarihSaat = baslangicTarihSaat.AddMinutes(hizmet.SureDakika);
            if (baslangicTarihSaat.Date != bitisTarihSaat.Date)
            {
                return (false, "Randevu süresi gün sonunu aşamaz.", false, null);
            }

            var baslangicSaati = TimeOnly.FromDateTime(baslangicTarihSaat);
            var bitisSaati = TimeOnly.FromDateTime(bitisTarihSaat);

            if (baslangicSaati < hizmet.Klinik.AcilisSaati || bitisSaati > hizmet.Klinik.KapanisSaati)
            {
                return (false,
                    $"Randevu saati ({baslangicSaati:HH:mm} - {bitisSaati:HH:mm}), kliniğin çalışma saatleri ({hizmet.Klinik.AcilisSaati:HH:mm} - {hizmet.Klinik.KapanisSaati:HH:mm}) dışında kalıyor.",
                    false,
                    null);
            }

            var veteriner = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetleri)
                .Include(v => v.Musaitlikler)
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner is null || !veteriner.AktifMi)
            {
                return (false, "Seçilen veteriner hekim bulunamadı veya aktif değil.", false, null);
            }

            if (veteriner.KlinikId != hizmet.KlinikId)
            {
                return (false, "Seçilen veteriner hekim ile hizmet aynı kliniğe ait olmalıdır.", false, null);
            }

            var hizmetiVerebiliyorMu = veteriner.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId);
            if (!hizmetiVerebiliyorMu)
            {
                return (false, $"'{veteriner.AdSoyad}' seçilen '{hizmet.Ad}' hizmetini vermemektedir.", false, null);
            }

            var gun = baslangicTarihSaat.DayOfWeek;
            var hekimMusaitMi = veteriner.Musaitlikler.Any(m =>
                m.Gun == gun &&
                m.BaslangicSaati <= baslangicSaati &&
                bitisSaati <= m.BitisSaati);

            if (!hekimMusaitMi)
            {
                return (false,
                    $"'{veteriner.AdSoyad}', {GunYardimcisi.TurkceAd(gun)} günü {baslangicSaati:HH:mm} - {bitisSaati:HH:mm} aralığında müsait değildir.",
                    false,
                    null);
            }

            // Hizmet suresi dahil hekim randevu cakisma kontrolu
            var cakisanRandevu = await _db.Randevular
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.VeterinerId == veterinerId &&
                    (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value) &&
                    r.Durum != RandevuDurumu.Reddedildi &&
                    r.Durum != RandevuDurumu.IptalEdildi &&
                    r.BaslangicTarihSaat < bitisTarihSaat &&
                    baslangicTarihSaat < r.BitisTarihSaat);

            if (cakisanRandevu is not null)
            {
                return (false,
                    $"Seçilen saat aralığı ({baslangicSaati:HH:mm} - {bitisSaati:HH:mm}, {hizmet.SureDakika} dk), hekimin {cakisanRandevu.BaslangicTarihSaat:HH:mm} - {cakisanRandevu.BitisTarihSaat:HH:mm} arasındaki mevcut randevusuyla çakışıyor.",
                    false,
                    null);
            }

            // Ayni evcil hayvanin ayni saatte baska randevusu var mi kontrolu
            var hayvanCakismasi = await _db.Randevular
                .AsNoTracking()
                .AnyAsync(r =>
                    r.EvcilHayvanId == evcilHayvanId &&
                    (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value) &&
                    r.Durum != RandevuDurumu.Reddedildi &&
                    r.Durum != RandevuDurumu.IptalEdildi &&
                    r.BaslangicTarihSaat < bitisTarihSaat &&
                    baslangicTarihSaat < r.BitisTarihSaat);

            if (hayvanCakismasi)
            {
                return (false,
                    $"'{hayvan.Ad}' için seçilen tarih ve saat aralığında zaten başka bir aktif randevu bulunuyor.",
                    false,
                    null);
            }

            return (true, null, false, hizmet);
        }
    }
}

