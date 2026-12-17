using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.Veteriner;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers
{
    public class VeterinerlerController : Controller
    {
        private readonly IVeterinerServisi _veterinerServisi;
        private readonly IKlinikServisi _klinikServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public VeterinerlerController(
            IVeterinerServisi veterinerServisi,
            IKlinikServisi klinikServisi,
            UserManager<Kullanici> kullaniciYoneticisi)
        {
            _veterinerServisi = veterinerServisi;
            _klinikServisi = klinikServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            int? klinikId,
            string? uzmanlik,
            string? sehir,
            int? hizmetId,
            DayOfWeek? gun)
        {
            var adminMi = User.IsInRole(Roller.Admin);
            var veterinerler = await _veterinerServisi.TumVeterinerleriGetirAsync(
                klinikId,
                uzmanlik,
                sadeceAktif: !adminMi,
                sehir: sehir,
                hizmetId: hizmetId,
                musaitGun: gun);

            var klinikler = await _klinikServisi.TumKlinikleriGetirAsync(sadeceAktif: !adminMi);
            var hizmetler = await _klinikServisi.HizmetleriGetirAsync(klinikId, sadeceAktif: !adminMi);
            var sehirler = klinikler
                .Select(k => KonumYardimcisi.SehirCikar(k.Adres))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s)
                .ToList();

            ViewBag.SeciliKlinikId = klinikId;
            ViewBag.ArananUzmanlik = uzmanlik;
            ViewBag.SeciliSehir = sehir;
            ViewBag.SeciliHizmetId = hizmetId;
            ViewBag.SeciliGun = gun;
            ViewBag.Klinikler = klinikler;
            ViewBag.Hizmetler = hizmetler;
            ViewBag.Sehirler = sehirler;

            return View(veterinerler);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var veteriner = await _veterinerServisi.VeterinerGetirAsync(id, detaylariDahilEt: true);
            if (veteriner is null || (!veteriner.AktifMi && !User.IsInRole(Roller.Admin)))
            {
                return NotFound();
            }

            ViewBag.Musaitlikler = await _veterinerServisi.MusaitlikleriGetirAsync(id);
            return View(veteriner);
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Ekle(int? klinikId)
        {
            var model = new VeterinerFormModeli
            {
                KlinikId = klinikId ?? 0
            };

            await FormSecenekleriniDoldurAsync(model);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(VeterinerFormModeli model)
        {
            if (!ModelState.IsValid)
            {
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            var yeniVeteriner = new Veteriner
            {
                KlinikId = model.KlinikId,
                KullaniciId = model.KullaniciId,
                AdSoyad = model.AdSoyad,
                UzmanlikAlanlari = model.UzmanlikAlanlari,
                Biyografi = model.Biyografi,
                AktifMi = model.AktifMi
            };

            var (basarili, hataMesaji, eklenen) = await _veterinerServisi.VeterinerEkleAsync(
                yeniVeteriner,
                model.SeciliHizmetIdleri);

            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Veteriner hekim eklenemedi.");
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(eklenen?.KullaniciId))
            {
                await VeterinerRolunuGarantileAsync(eklenen.KullaniciId);
            }

            TempData["Basari"] = $"'{yeniVeteriner.AdSoyad}' başarıyla eklendi. Şimdi haftalık müsaitlik saatlerini tanımlayabilirsiniz.";
            return RedirectToAction(nameof(Musaitlikler), new { id = eklenen!.Id });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Duzenle(int id)
        {
            var veteriner = await _veterinerServisi.VeterinerGetirAsync(id, detaylariDahilEt: true);
            if (veteriner is null)
            {
                return NotFound();
            }

            var model = new VeterinerFormModeli
            {
                Id = veteriner.Id,
                KlinikId = veteriner.KlinikId,
                KullaniciId = veteriner.KullaniciId,
                AdSoyad = veteriner.AdSoyad,
                UzmanlikAlanlari = veteriner.UzmanlikAlanlari,
                Biyografi = veteriner.Biyografi,
                AktifMi = veteriner.AktifMi,
                SeciliHizmetIdleri = veteriner.VeterinerHizmetleri.Select(vh => vh.HizmetId).ToList()
            };

            await FormSecenekleriniDoldurAsync(model, haricVeterinerId: id);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, VeterinerFormModeli model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                await FormSecenekleriniDoldurAsync(model, haricVeterinerId: id);
                return View(model);
            }

            var veteriner = new Veteriner
            {
                Id = model.Id,
                KlinikId = model.KlinikId,
                KullaniciId = model.KullaniciId,
                AdSoyad = model.AdSoyad,
                UzmanlikAlanlari = model.UzmanlikAlanlari,
                Biyografi = model.Biyografi,
                AktifMi = model.AktifMi
            };

            var (basarili, hataMesaji) = await _veterinerServisi.VeterinerGuncelleAsync(
                veteriner,
                model.SeciliHizmetIdleri);

            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Veteriner hekim güncellenemedi.");
                await FormSecenekleriniDoldurAsync(model, haricVeterinerId: id);
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(model.KullaniciId))
            {
                await VeterinerRolunuGarantileAsync(model.KullaniciId);
            }

            TempData["Basari"] = "Veteriner hekim bilgileri ve hizmet eşleştirmeleri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Sil(int id)
        {
            var veteriner = await _veterinerServisi.VeterinerGetirAsync(id, detaylariDahilEt: true);
            if (veteriner is null)
            {
                return NotFound();
            }

            return View(veteriner);
        }

        [HttpPost, ActionName("Sil")]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var (basarili, hataMesaji) = await _veterinerServisi.VeterinerSilAsync(id);
            if (!basarili)
            {
                TempData["Hata"] = hataMesaji ?? "Veteriner hekim silinemedi.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Basari"] = "Veteriner hekim başarıyla silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = Roller.Veteriner)]
        public async Task<IActionResult> BenimMusaitliklerim()
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(kullaniciId))
            {
                return Forbid();
            }

            var veteriner = await _veterinerServisi.KullaniciIdIleVeterinerGetirAsync(kullaniciId);
            if (veteriner is null)
            {
                TempData["Hata"] = "Hesabınıza bağlı bir veteriner hekim profili bulunamadı. Lütfen yönetici ile iletişime geçiniz.";
                return RedirectToAction("Index", "Home");
            }

            return RedirectToAction(nameof(Musaitlikler), new { id = veteriner.Id });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        public async Task<IActionResult> Musaitlikler(int id)
        {
            var veteriner = await _veterinerServisi.VeterinerGetirAsync(id, detaylariDahilEt: true);
            if (veteriner is null)
            {
                return NotFound();
            }

            if (!MusaitlikYetkisiVarMi(veteriner))
            {
                return Forbid();
            }

            var model = await MusaitlikModeliHazirlaAsync(veteriner);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(MusaitlikYonetimModeli model)
        {
            var veteriner = await _veterinerServisi.VeterinerGetirAsync(model.VeterinerId, detaylariDahilEt: true);
            if (veteriner is null)
            {
                return NotFound();
            }

            if (!MusaitlikYetkisiVarMi(veteriner))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                var doluModel = await MusaitlikModeliHazirlaAsync(veteriner, model);
                return View("Musaitlikler", doluModel);
            }

            var yeniKayit = new VeterinerMusaitlik
            {
                VeterinerId = model.VeterinerId,
                Gun = model.Gun,
                BaslangicSaati = model.BaslangicSaati,
                BitisSaati = model.BitisSaati
            };

            var (basarili, hataMesaji) = await _veterinerServisi.MusaitlikEkleAsync(yeniKayit);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Müsaitlik kaydı eklenemedi.");
                var doluModel = await MusaitlikModeliHazirlaAsync(veteriner, model);
                return View("Musaitlikler", doluModel);
            }

            TempData["Basari"] = $"{GunYardimcisi.TurkceAd(model.Gun)} ({model.BaslangicSaati:HH:mm} - {model.BitisSaati:HH:mm}) müsaitliği eklendi.";
            return RedirectToAction(nameof(Musaitlikler), new { id = model.VeterinerId });
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int musaitlikId, int veterinerId)
        {
            var veteriner = await _veterinerServisi.VeterinerGetirAsync(veterinerId, detaylariDahilEt: false);
            if (veteriner is null)
            {
                return NotFound();
            }

            if (!MusaitlikYetkisiVarMi(veteriner))
            {
                return Forbid();
            }

            var (basarili, hataMesaji) = await _veterinerServisi.MusaitlikSilAsync(musaitlikId, veterinerId);
            if (!basarili)
            {
                TempData["Hata"] = hataMesaji ?? "Müsaitlik kaydı silinemedi.";
            }
            else
            {
                TempData["Basari"] = "Müsaitlik kaydı silindi.";
            }

            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }

        private bool MusaitlikYetkisiVarMi(Veteriner veteriner)
        {
            if (User.IsInRole(Roller.Admin))
            {
                return true;
            }

            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return !string.IsNullOrWhiteSpace(kullaniciId) && veteriner.KullaniciId == kullaniciId;
        }

        private async Task<MusaitlikYonetimModeli> MusaitlikModeliHazirlaAsync(
            Veteriner veteriner,
            MusaitlikYonetimModeli? mevcutForm = null)
        {
            var musaitlikler = await _veterinerServisi.MusaitlikleriGetirAsync(veteriner.Id);

            return new MusaitlikYonetimModeli
            {
                VeterinerId = veteriner.Id,
                VeterinerAdSoyad = veteriner.AdSoyad,
                KlinikAd = veteriner.Klinik.Ad,
                KlinikAcilisSaati = veteriner.Klinik.AcilisSaati,
                KlinikKapanisSaati = veteriner.Klinik.KapanisSaati,
                MevcutMusaitlikler = musaitlikler,
                Gun = mevcutForm?.Gun ?? DayOfWeek.Monday,
                BaslangicSaati = mevcutForm?.BaslangicSaati ?? veteriner.Klinik.AcilisSaati,
                BitisSaati = mevcutForm?.BitisSaati ?? veteriner.Klinik.KapanisSaati
            };
        }

        private async Task FormSecenekleriniDoldurAsync(VeterinerFormModeli model, int? haricVeterinerId = null)
        {
            var klinikler = await _klinikServisi.TumKlinikleriGetirAsync(sadeceAktif: false);
            var hizmetler = await _klinikServisi.HizmetleriGetirAsync(klinikId: null, sadeceAktif: false);
            var kullanicilar = await _veterinerServisi.EslestirilebilirKullanicilariGetirAsync(haricVeterinerId);

            model.Klinikler = klinikler.Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = k.AktifMi ? k.Ad : $"{k.Ad} (Pasif)",
                Selected = k.Id == model.KlinikId
            }).ToList();

            model.Kullanicilar = kullanicilar.Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.AdSoyad} ({u.Email})",
                Selected = u.Id == model.KullaniciId
            }).ToList();

            model.TumHizmetler = hizmetler.Select(h => new HizmetSecenekModeli
            {
                Id = h.Id,
                KlinikId = h.KlinikId,
                Ad = h.Ad,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            }).ToList();
        }

        private async Task VeterinerRolunuGarantileAsync(string kullaniciId)
        {
            var kullanici = await _kullaniciYoneticisi.FindByIdAsync(kullaniciId);
            if (kullanici is not null && !await _kullaniciYoneticisi.IsInRoleAsync(kullanici, Roller.Veteriner))
            {
                await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Veteriner);
            }
        }
    }
}

