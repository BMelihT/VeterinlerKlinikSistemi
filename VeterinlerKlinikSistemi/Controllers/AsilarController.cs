using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.Asi;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers
{
    [Authorize]
    public class AsilarController : Controller
    {
        private readonly IAsiServisi _asiServisi;
        private readonly IEvcilHayvanServisi _hayvanServisi;
        private readonly IVeterinerServisi _veterinerServisi;

        public AsilarController(
            IAsiServisi asiServisi,
            IEvcilHayvanServisi hayvanServisi,
            IVeterinerServisi veterinerServisi)
        {
            _asiServisi = asiServisi;
            _hayvanServisi = hayvanServisi;
            _veterinerServisi = veterinerServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? evcilHayvanId)
        {
            var kullaniciId = AktifKullaniciId();
            var tumunuGorebilir = TumKayitlariGorebilirMi();

            var (kayitlar, yetkisizMi) = await _asiServisi.AsiKayitlariniGetirAsync(
                kullaniciId,
                tumunuGorebilir,
                evcilHayvanId);

            if (yetkisizMi)
            {
                return Forbid();
            }

            var hayvanlar = await _hayvanServisi.EvcilHayvanlariGetirAsync(kullaniciId, tumunuGorebilir);
            ViewBag.EvcilHayvanlar = hayvanlar;
            ViewBag.SeciliEvcilHayvanId = evcilHayvanId;

            return View(kayitlar);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var (kayit, yetkisizMi) = await _asiServisi.AsiKaydiGetirAsync(
                id,
                AktifKullaniciId(),
                TumKayitlariGorebilirMi());

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (kayit is null)
            {
                return NotFound();
            }

            return View(kayit);
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        public async Task<IActionResult> Ekle(int? evcilHayvanId)
        {
            int? varsayilanVeterinerId = null;
            if (User.IsInRole(Roller.Veteriner))
            {
                var aktifVet = await _veterinerServisi.KullaniciIdIleVeterinerGetirAsync(AktifKullaniciId());
                varsayilanVeterinerId = aktifVet?.Id;
            }

            var model = new AsiKaydiFormModeli
            {
                EvcilHayvanId = evcilHayvanId ?? 0,
                VeterinerId = varsayilanVeterinerId,
                SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(1))
            };

            await FormSecenekleriniDoldurAsync(model);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(AsiKaydiFormModeli model)
        {
            if (!ModelState.IsValid)
            {
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            var yeniKayit = new AsiKaydi
            {
                EvcilHayvanId = model.EvcilHayvanId,
                VeterinerId = model.VeterinerId,
                AsiAdi = model.AsiAdi,
                YapildigiTarih = model.YapildigiTarih,
                SonrakiDozTarihi = model.SonrakiDozTarihi,
                Notlar = model.Notlar
            };

            var (basarili, hataMesaji, _) = await _asiServisi.AsiKaydiEkleAsync(yeniKayit);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Aşı kaydı eklenemedi.");
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            TempData["Basari"] = $"'{yeniKayit.AsiAdi}' aşı kaydı başarıyla eklendi.";
            return RedirectToAction("Detay", "EvcilHayvanlar", new { id = model.EvcilHayvanId });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        public async Task<IActionResult> Duzenle(int id)
        {
            var (kayit, _) = await _asiServisi.AsiKaydiGetirAsync(id, AktifKullaniciId(), tumunuGorebilirMi: true);
            if (kayit is null)
            {
                return NotFound();
            }

            var model = new AsiKaydiFormModeli
            {
                Id = kayit.Id,
                EvcilHayvanId = kayit.EvcilHayvanId,
                VeterinerId = kayit.VeterinerId,
                AsiAdi = kayit.AsiAdi,
                YapildigiTarih = kayit.YapildigiTarih,
                SonrakiDozTarihi = kayit.SonrakiDozTarihi,
                Notlar = kayit.Notlar
            };

            await FormSecenekleriniDoldurAsync(model);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, AsiKaydiFormModeli model)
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

            var kayit = new AsiKaydi
            {
                Id = model.Id,
                EvcilHayvanId = model.EvcilHayvanId,
                VeterinerId = model.VeterinerId,
                AsiAdi = model.AsiAdi,
                YapildigiTarih = model.YapildigiTarih,
                SonrakiDozTarihi = model.SonrakiDozTarihi,
                Notlar = model.Notlar
            };

            var (basarili, hataMesaji) = await _asiServisi.AsiKaydiGuncelleAsync(kayit);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hataMesaji ?? "Aşı kaydı güncellenemedi.");
                await FormSecenekleriniDoldurAsync(model);
                return View(model);
            }

            TempData["Basari"] = "Aşı kaydı başarıyla güncellendi.";
            return RedirectToAction(nameof(Index), new { evcilHayvanId = model.EvcilHayvanId });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        public async Task<IActionResult> Sil(int id)
        {
            var (kayit, _) = await _asiServisi.AsiKaydiGetirAsync(id, AktifKullaniciId(), tumunuGorebilirMi: true);
            if (kayit is null)
            {
                return NotFound();
            }

            return View(kayit);
        }

        [HttpPost, ActionName("Sil")]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var (basarili, hataMesaji) = await _asiServisi.AsiKaydiSilAsync(id);
            if (!basarili)
            {
                TempData["Hata"] = hataMesaji ?? "Aşı kaydı silinemedi.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Basari"] = "Aşı kaydı başarıyla silindi.";
            return RedirectToAction(nameof(Index));
        }

        private string AktifKullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private bool TumKayitlariGorebilirMi() =>
            User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

        private async Task FormSecenekleriniDoldurAsync(AsiKaydiFormModeli model)
        {
            var hayvanlar = await _hayvanServisi.EvcilHayvanlariGetirAsync(
                AktifKullaniciId(),
                tumunuGorebilirMi: true);

            var veterinerler = await _veterinerServisi.TumVeterinerleriGetirAsync(sadeceAktif: false);

            model.EvcilHayvanlar = hayvanlar.Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = $"{e.Ad} ({e.Tur} - Sahibi: {e.Sahip.AdSoyad})",
                Selected = e.Id == model.EvcilHayvanId
            }).ToList();

            model.Veterinerler = veterinerler.Select(v => new SelectListItem
            {
                Value = v.Id.ToString(),
                Text = $"{v.AdSoyad} ({v.Klinik.Ad})",
                Selected = model.VeterinerId.HasValue && v.Id == model.VeterinerId.Value
            }).ToList();
        }
    }
}

