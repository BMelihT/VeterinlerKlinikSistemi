using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinlerKlinikSistemi.Models.Enumlar;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.Randevu;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers
{
    [Authorize]
    public class RandevularController : Controller
    {
        private readonly IRandevuServisi _randevuServisi;
        private readonly IKlinikServisi _klinikServisi;
        private readonly IVeterinerServisi _veterinerServisi;
        private readonly IEvcilHayvanServisi _hayvanServisi;

        public RandevularController(
            IRandevuServisi randevuServisi,
            IKlinikServisi klinikServisi,
            IVeterinerServisi veterinerServisi,
            IEvcilHayvanServisi hayvanServisi)
        {
            _randevuServisi = randevuServisi;
            _klinikServisi = klinikServisi;
            _veterinerServisi = veterinerServisi;
            _hayvanServisi = hayvanServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(RandevuDurumu? durum)
        {
            var randevular = await _randevuServisi.RandevulariGetirAsync(
                AktifKullaniciId(),
                AdminMi(),
                VeterinerMi(),
                durum);

            ViewBag.SeciliDurum = durum;
            return View(randevular);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var (randevu, yetkisizMi) = await _randevuServisi.RandevuGetirAsync(
                id,
                AktifKullaniciId(),
                AdminMi(),
                VeterinerMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (randevu is null)
            {
                return NotFound();
            }

            return View(randevu);
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        public async Task<IActionResult> Olustur(
            int? evcilHayvanId,
            int? klinikId,
            int? hizmetId,
            int? veterinerId)
        {
            var hayvanlar = await _hayvanServisi.EvcilHayvanlariGetirAsync(
                AktifKullaniciId(),
                tumunuGorebilirMi: AdminMi());

            if (!hayvanlar.Any())
            {
                TempData["Hata"] = "Randevu alabilmek için önce en az bir evcil hayvan kaydetmelisiniz.";
                return RedirectToAction("Ekle", "EvcilHayvanlar");
            }

            var model = new RandevuFormModeli
            {
                KlinikId = klinikId,
                EvcilHayvanId = evcilHayvanId ?? hayvanlar.First().Id,
                HizmetId = hizmetId ?? 0,
                VeterinerId = veterinerId ?? 0,
                Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
                Saat = new TimeOnly(10, 0)
            };

            await FormSecenekleriniDoldurAsync(model);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(RandevuFormModeli model)
        {
            if (!ModelState.IsValid)
            {
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            var (basarili, hataMesaji, yetkisizMi, olusan) = await _randevuServisi.RandevuOlusturAsync(
                model.EvcilHayvanId,
                model.HizmetId,
                model.VeterinerId,
                model.BirlesikTarihSaat,
                AktifKullaniciId(),
                AdminMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Randevu oluşturulamadı.");
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            TempData["Basari"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu. Veteriner hekim veya yönetici onayından sonra kesinleşecektir.";
            return RedirectToAction(nameof(Detay), new { id = olusan!.Id });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        public async Task<IActionResult> Duzenle(int id)
        {
            var (randevu, yetkisizMi) = await _randevuServisi.RandevuGetirAsync(
                id,
                AktifKullaniciId(),
                AdminMi(),
                veterinerMi: false);

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (randevu is null)
            {
                return NotFound();
            }

            if (!AdminMi() && randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.";
                return RedirectToAction(nameof(Detay), new { id });
            }

            var model = new RandevuFormModeli
            {
                Id = randevu.Id,
                KlinikId = randevu.KlinikId,
                EvcilHayvanId = randevu.EvcilHayvanId,
                HizmetId = randevu.HizmetId,
                VeterinerId = randevu.VeterinerId,
                Tarih = DateOnly.FromDateTime(randevu.BaslangicTarihSaat),
                Saat = TimeOnly.FromDateTime(randevu.BaslangicTarihSaat)
            };

            await FormSecenekleriniDoldurAsync(model);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, RandevuFormModeli model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            var (basarili, hataMesaji, yetkisizMi) = await _randevuServisi.RandevuGuncelleAsync(
                model.Id,
                model.EvcilHayvanId,
                model.HizmetId,
                model.VeterinerId,
                model.BirlesikTarihSaat,
                AktifKullaniciId(),
                AdminMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Randevu güncellenemedi.");
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            TempData["Basari"] = "Randevu bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = model.Id });
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var (basarili, hataMesaji, yetkisizMi) = await _randevuServisi.RandevuOnaylaAsync(
                id,
                AktifKullaniciId(),
                AdminMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            TempData[basarili ? "Basari" : "Hata"] = basarili
                ? "Randevu onaylandı."
                : (hataMesaji ?? "Randevu onaylanamadı.");

            return RedirectToAction(nameof(Detay), new { id });
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(RandevuRedFormModeli model)
        {
            var (basarili, hataMesaji, yetkisizMi) = await _randevuServisi.RandevuReddetAsync(
                model.RandevuId,
                model.RedNedeni,
                AktifKullaniciId(),
                AdminMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            TempData[basarili ? "Basari" : "Hata"] = basarili
                ? "Randevu reddedildi."
                : (hataMesaji ?? "Randevu reddedilemedi.");

            return RedirectToAction(nameof(Detay), new { id = model.RandevuId });
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var (basarili, hataMesaji, yetkisizMi) = await _randevuServisi.RandevuIptalEtAsync(
                id,
                AktifKullaniciId(),
                AdminMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            TempData[basarili ? "Basari" : "Hata"] = basarili
                ? "Randevu iptal edildi."
                : (hataMesaji ?? "Randevu iptal edilemedi.");

            return RedirectToAction(nameof(Detay), new { id });
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneNotuKaydet(MuayeneNotuFormModeli model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Hata"] = "Muayene notu en az 3, en fazla 2000 karakter olmalıdır.";
                return RedirectToAction(nameof(Detay), new { id = model.RandevuId });
            }

            var (basarili, hataMesaji, yetkisizMi) = await _randevuServisi.MuayeneNotuKaydetVeTamamlaAsync(
                model.RandevuId,
                model.MuayeneNotu,
                AktifKullaniciId(),
                AdminMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            TempData[basarili ? "Basari" : "Hata"] = basarili
                ? "Muayene notu kaydedildi ve randevu 'Tamamlandı' olarak işaretlendi."
                : (hataMesaji ?? "Muayene notu kaydedilemedi.");

            return RedirectToAction(nameof(Detay), new { id = model.RandevuId });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        public async Task<IActionResult> Sil(int id)
        {
            var (randevu, yetkisizMi) = await _randevuServisi.RandevuGetirAsync(
                id,
                AktifKullaniciId(),
                AdminMi(),
                veterinerMi: false);

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (randevu is null)
            {
                return NotFound();
            }

            return View(randevu);
        }

        [HttpPost, ActionName("Sil")]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var (basarili, hataMesaji, yetkisizMi) = await _randevuServisi.RandevuSilAsync(
                id,
                AktifKullaniciId(),
                AdminMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (!basarili)
            {
                TempData["Hata"] = hataMesaji ?? "Randevu silinemedi.";
                return RedirectToAction(nameof(Detay), new { id });
            }

            TempData["Basari"] = "Randevu kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> UygunSaatler(
            int hizmetId,
            DateOnly tarih,
            int? veterinerId,
            int? haricRandevuId)
        {
            if (hizmetId <= 0)
            {
                return Json(Array.Empty<object>());
            }

            var uygunluklar = await _randevuServisi.UygunSaatleriGetirAsync(
                hizmetId,
                tarih,
                veterinerId,
                haricRandevuId);

            return Json(uygunluklar);
        }

        private string AktifKullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool AdminMi() => User.IsInRole(Roller.Admin);
        private bool VeterinerMi() => User.IsInRole(Roller.Veteriner);

        private async Task FormSecenekleriniDoldurAsync(RandevuFormModeli model)
        {
            var adminMi = AdminMi();
            var hayvanlar = await _hayvanServisi.EvcilHayvanlariGetirAsync(
                AktifKullaniciId(),
                tumunuGorebilirMi: adminMi);

            var klinikler = await _klinikServisi.TumKlinikleriGetirAsync(sadeceAktif: true);
            var hizmetler = await _klinikServisi.HizmetleriGetirAsync(klinikId: null, sadeceAktif: true);
            var veterinerler = await _veterinerServisi.TumVeterinerleriGetirAsync(sadeceAktif: true);

            model.EvcilHayvanlar = hayvanlar.Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = adminMi ? $"{e.Ad} ({e.Tur} - Sahibi: {e.Sahip.AdSoyad})" : $"{e.Ad} ({e.Tur} / {e.Irk})",
                Selected = e.Id == model.EvcilHayvanId
            }).ToList();

            model.Klinikler = klinikler.Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = $"{k.Ad} ({k.AcilisSaati:HH:mm} - {k.KapanisSaati:HH:mm})",
                Selected = model.KlinikId.HasValue && k.Id == model.KlinikId.Value
            }).ToList();

            model.Hizmetler = hizmetler.Select(h => new RandevuHizmetSecenegi
            {
                Id = h.Id,
                KlinikId = h.KlinikId,
                KlinikAd = h.Klinik.Ad,
                Ad = h.Ad,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            }).ToList();

            model.Veterinerler = veterinerler.Select(v => new RandevuHekimSecenegi
            {
                Id = v.Id,
                KlinikId = v.KlinikId,
                AdSoyad = v.AdSoyad,
                UzmanlikAlanlari = v.UzmanlikAlanlari,
                HizmetIdleri = v.VeterinerHizmetleri.Select(vh => vh.HizmetId).ToList()
            }).ToList();
        }
    }
}

