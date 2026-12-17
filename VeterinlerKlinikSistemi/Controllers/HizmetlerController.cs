using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.Hizmet;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers
{
    public class HizmetlerController : Controller
    {
        private readonly IKlinikServisi _klinikServisi;

        public HizmetlerController(IKlinikServisi klinikServisi)
        {
            _klinikServisi = klinikServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            int? klinikId,
            string? sehir,
            string? arama,
            string? siralama)
        {
            var adminMi = User.IsInRole(Roller.Admin);
            var hizmetler = await _klinikServisi.HizmetleriGetirAsync(klinikId, sadeceAktif: !adminMi);
            var klinikler = await _klinikServisi.TumKlinikleriGetirAsync(sadeceAktif: !adminMi);

            var sehirler = klinikler
                .Select(k => KonumYardimcisi.SehirCikar(k.Adres))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s)
                .ToList();

            IEnumerable<Hizmet> sorgu = hizmetler;

            if (!string.IsNullOrWhiteSpace(sehir))
            {
                sorgu = sorgu.Where(h => KonumYardimcisi.SehirEslesiyorMu(h.Klinik.Adres, sehir));
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var terim = arama.Trim();
                sorgu = sorgu.Where(h =>
                    h.Ad.Contains(terim, StringComparison.OrdinalIgnoreCase) ||
                    (h.Aciklama != null && h.Aciklama.Contains(terim, StringComparison.OrdinalIgnoreCase)) ||
                    h.Klinik.Ad.Contains(terim, StringComparison.OrdinalIgnoreCase));
            }

            sorgu = siralama switch
            {
                "ucret_artan" => sorgu.OrderBy(h => h.Ucret).ThenBy(h => h.Ad),
                "ucret_azalan" => sorgu.OrderByDescending(h => h.Ucret).ThenBy(h => h.Ad),
                "sure_kisa" => sorgu.OrderBy(h => h.SureDakika).ThenBy(h => h.Ad),
                _ => sorgu.OrderBy(h => h.Klinik.Ad).ThenBy(h => h.Ad)
            };

            ViewBag.SeciliKlinikId = klinikId;
            ViewBag.SeciliSehir = sehir;
            ViewBag.Arama = arama;
            ViewBag.Siralama = siralama;
            ViewBag.Klinikler = klinikler;
            ViewBag.Sehirler = sehirler;

            return View(sorgu.ToList());
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Ekle(int? klinikId)
        {
            var model = new HizmetFormModeli
            {
                KlinikId = klinikId ?? 0,
                Klinikler = await KlinikSecimListesiGetirAsync(klinikId)
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(HizmetFormModeli model)
        {
            if (!ModelState.IsValid)
            {
                model.Klinikler = await KlinikSecimListesiGetirAsync(model.KlinikId);
                return View(model);
            }

            var yeniHizmet = new Hizmet
            {
                KlinikId = model.KlinikId,
                Ad = model.Ad,
                Aciklama = model.Aciklama,
                SureDakika = model.SureDakika,
                Ucret = model.Ucret,
                AktifMi = model.AktifMi
            };

            var (basarili, hataMesaji, _) = await _klinikServisi.HizmetEkleAsync(yeniHizmet);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Hizmet eklenemedi.");
                model.Klinikler = await KlinikSecimListesiGetirAsync(model.KlinikId);
                return View(model);
            }

            TempData["Basari"] = $"'{yeniHizmet.Ad}' hizmeti başarıyla eklendi.";
            return RedirectToAction(nameof(Index), new { klinikId = model.KlinikId });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hizmet = await _klinikServisi.HizmetGetirAsync(id);
            if (hizmet is null)
            {
                return NotFound();
            }

            var model = new HizmetFormModeli
            {
                Id = hizmet.Id,
                KlinikId = hizmet.KlinikId,
                Ad = hizmet.Ad,
                Aciklama = hizmet.Aciklama,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                AktifMi = hizmet.AktifMi,
                Klinikler = await KlinikSecimListesiGetirAsync(hizmet.KlinikId)
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, HizmetFormModeli model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                model.Klinikler = await KlinikSecimListesiGetirAsync(model.KlinikId);
                return View(model);
            }

            var hizmet = new Hizmet
            {
                Id = model.Id,
                KlinikId = model.KlinikId,
                Ad = model.Ad,
                Aciklama = model.Aciklama,
                SureDakika = model.SureDakika,
                Ucret = model.Ucret,
                AktifMi = model.AktifMi
            };

            var (basarili, hataMesaji) = await _klinikServisi.HizmetGuncelleAsync(hizmet);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Hizmet güncellenemedi.");
                model.Klinikler = await KlinikSecimListesiGetirAsync(model.KlinikId);
                return View(model);
            }

            TempData["Basari"] = "Hizmet bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Index), new { klinikId = model.KlinikId });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Sil(int id)
        {
            var hizmet = await _klinikServisi.HizmetGetirAsync(id);
            if (hizmet is null)
            {
                return NotFound();
            }

            return View(hizmet);
        }

        [HttpPost, ActionName("Sil")]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var (basarili, hataMesaji) = await _klinikServisi.HizmetSilAsync(id);
            if (!basarili)
            {
                TempData["Hata"] = hataMesaji ?? "Hizmet silinemedi.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Basari"] = "Hizmet başarıyla silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<List<SelectListItem>> KlinikSecimListesiGetirAsync(int? seciliId = null)
        {
            var klinikler = await _klinikServisi.TumKlinikleriGetirAsync(sadeceAktif: false);
            return klinikler.Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = k.AktifMi ? k.Ad : $"{k.Ad} (Pasif)",
                Selected = seciliId.HasValue && k.Id == seciliId.Value
            }).ToList();
        }
    }
}

