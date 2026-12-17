using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.Klinik;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers
{
    public class KliniklerController : Controller
    {
        private readonly IKlinikServisi _klinikServisi;

        public KliniklerController(IKlinikServisi klinikServisi)
        {
            _klinikServisi = klinikServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? sehir,
            string? arama,
            bool sadeceAcik = false,
            string? siralama = null)
        {
            var adminMi = User.IsInRole(Roller.Admin);
            var tumKlinikler = await _klinikServisi.TumKlinikleriGetirAsync(sadeceAktif: !adminMi);

            var sehirler = tumKlinikler
                .Select(k => KonumYardimcisi.SehirCikar(k.Adres))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s)
                .ToList();

            IEnumerable<Klinik> sorgu = tumKlinikler;

            if (!string.IsNullOrWhiteSpace(sehir))
            {
                sorgu = sorgu.Where(k => KonumYardimcisi.SehirEslesiyorMu(k.Adres, sehir));
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var terim = arama.Trim();
                sorgu = sorgu.Where(k =>
                    k.Ad.Contains(terim, StringComparison.OrdinalIgnoreCase) ||
                    k.Adres.Contains(terim, StringComparison.OrdinalIgnoreCase) ||
                    k.Hizmetler.Any(h => h.Ad.Contains(terim, StringComparison.OrdinalIgnoreCase)));
            }

            if (sadeceAcik)
            {
                var simdi = TimeOnly.FromDateTime(DateTime.Now);
                sorgu = sorgu.Where(k => k.AktifMi && simdi >= k.AcilisSaati && simdi <= k.KapanisSaati);
            }

            sorgu = siralama switch
            {
                "hizmet" => sorgu.OrderByDescending(k => k.Hizmetler.Count).ThenBy(k => k.Ad),
                "hekim" => sorgu.OrderByDescending(k => k.Veterinerler.Count).ThenBy(k => k.Ad),
                "erken" => sorgu.OrderBy(k => k.AcilisSaati).ThenBy(k => k.Ad),
                _ => sorgu.OrderBy(k => k.Ad)
            };

            ViewBag.Sehirler = sehirler;
            ViewBag.SeciliSehir = sehir;
            ViewBag.Arama = arama;
            ViewBag.SadeceAcik = sadeceAcik;
            ViewBag.Siralama = siralama;
            ViewBag.ToplamKlinikSayisi = tumKlinikler.Count;

            return View(sorgu.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var klinik = await _klinikServisi.KlinikGetirAsync(id, hizmetleriDahilEt: true);
            if (klinik is null || (!klinik.AktifMi && !User.IsInRole(Roller.Admin)))
            {
                return NotFound();
            }

            return View(klinik);
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public IActionResult Ekle()
        {
            return View(new KlinikFormModeli());
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(KlinikFormModeli model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var yeniKlinik = new Klinik
            {
                Ad = model.Ad,
                Adres = model.Adres,
                Telefon = model.Telefon,
                Eposta = model.Eposta,
                AcilisSaati = model.AcilisSaati,
                KapanisSaati = model.KapanisSaati,
                AktifMi = model.AktifMi
            };

            var (basarili, hataMesaji, _) = await _klinikServisi.KlinikEkleAsync(yeniKlinik);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Klinik eklenemedi.");
                return View(model);
            }

            TempData["Basari"] = $"'{yeniKlinik.Ad}' kliniği başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Duzenle(int id)
        {
            var klinik = await _klinikServisi.KlinikGetirAsync(id);
            if (klinik is null)
            {
                return NotFound();
            }

            var model = new KlinikFormModeli
            {
                Id = klinik.Id,
                Ad = klinik.Ad,
                Adres = klinik.Adres,
                Telefon = klinik.Telefon,
                Eposta = klinik.Eposta,
                AcilisSaati = klinik.AcilisSaati,
                KapanisSaati = klinik.KapanisSaati,
                AktifMi = klinik.AktifMi
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, KlinikFormModeli model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var klinik = new Klinik
            {
                Id = model.Id,
                Ad = model.Ad,
                Adres = model.Adres,
                Telefon = model.Telefon,
                Eposta = model.Eposta,
                AcilisSaati = model.AcilisSaati,
                KapanisSaati = model.KapanisSaati,
                AktifMi = model.AktifMi
            };

            var (basarili, hataMesaji) = await _klinikServisi.KlinikGuncelleAsync(klinik);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Klinik güncellenemedi.");
                return View(model);
            }

            TempData["Basari"] = "Klinik bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Sil(int id)
        {
            var klinik = await _klinikServisi.KlinikGetirAsync(id, hizmetleriDahilEt: true);
            if (klinik is null)
            {
                return NotFound();
            }

            return View(klinik);
        }

        [HttpPost, ActionName("Sil")]
        [Authorize(Roles = Roller.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var (basarili, hataMesaji) = await _klinikServisi.KlinikSilAsync(id);
            if (!basarili)
            {
                TempData["Hata"] = hataMesaji ?? "Klinik silinemedi.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Basari"] = "Klinik başarıyla silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}

