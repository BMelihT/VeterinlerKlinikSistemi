using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.EvcilHayvan;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers
{
    [Authorize]
    public class EvcilHayvanlarController : Controller
    {
        private readonly IEvcilHayvanServisi _hayvanServisi;
        private readonly IWebHostEnvironment _ortam;

        public EvcilHayvanlarController(
            IEvcilHayvanServisi hayvanServisi,
            IWebHostEnvironment ortam)
        {
            _hayvanServisi = hayvanServisi;
            _ortam = ortam;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? arama)
        {
            var kullaniciId = AktifKullaniciId();
            var tumunuGorebilir = TumHayvanlariGorebilirMi();

            var hayvanlar = await _hayvanServisi.EvcilHayvanlariGetirAsync(
                kullaniciId,
                tumunuGorebilir,
                arama);

            ViewBag.Arama = arama;
            return View(hayvanlar);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var (hayvan, yetkisizMi) = await _hayvanServisi.EvcilHayvanGetirAsync(
                id,
                AktifKullaniciId(),
                TumHayvanlariGorebilirMi(),
                detaylariDahilEt: true);

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (hayvan is null)
            {
                return NotFound();
            }

            return View(hayvan);
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        public async Task<IActionResult> Ekle()
        {
            var model = new EvcilHayvanFormModeli
            {
                SahipId = AktifKullaniciId()
            };

            if (User.IsInRole(Roller.Admin))
            {
                model.Sahipler = await SahipSecimListesiGetirAsync(model.SahipId);
            }

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvanFormModeli model)
        {
            var adminMi = User.IsInRole(Roller.Admin);
            var hedefSahipId = adminMi && !string.IsNullOrWhiteSpace(model.SahipId)
                ? model.SahipId
                : AktifKullaniciId();

            if (!ModelState.IsValid)
            {
                if (adminMi)
                {
                    model.Sahipler = await SahipSecimListesiGetirAsync(hedefSahipId);
                }
                return View(model);
            }

            string? fotografYolu = null;
            if (model.FotografDosyasi is not null && model.FotografDosyasi.Length > 0)
            {
                fotografYolu = await FotografKaydetAsync(model.FotografDosyasi);
            }

            var yeniHayvan = new EvcilHayvan
            {
                SahipId = hedefSahipId,
                Ad = model.Ad,
                Tur = model.Tur,
                Irk = model.Irk,
                DogumTarihi = model.DogumTarihi,
                Kilo = model.Kilo,
                FotografYolu = fotografYolu
            };

            var (basarili, hataMesaji, eklenen) = await _hayvanServisi.EvcilHayvanEkleAsync(yeniHayvan);
            if (!basarili)
            {
                if (fotografYolu is not null)
                {
                    EskiFotografiSil(fotografYolu);
                }

                ModelState.AddModelError(string.Empty, hataMesaji ?? "Evcil hayvan kaydedilemedi.");
                if (adminMi)
                {
                    model.Sahipler = await SahipSecimListesiGetirAsync(hedefSahipId);
                }
                return View(model);
            }

            TempData["Basari"] = $"'{eklenen!.Ad}' başarıyla kaydedildi.";
            return RedirectToAction(nameof(Detay), new { id = eklenen.Id });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        public async Task<IActionResult> Duzenle(int id)
        {
            var adminMi = User.IsInRole(Roller.Admin);
            var (hayvan, yetkisizMi) = await _hayvanServisi.EvcilHayvanGetirAsync(
                id,
                AktifKullaniciId(),
                tumunuGorebilirMi: adminMi,
                detaylariDahilEt: false);

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (hayvan is null)
            {
                return NotFound();
            }

            var model = new EvcilHayvanFormModeli
            {
                Id = hayvan.Id,
                SahipId = hayvan.SahipId,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                MevcutFotografYolu = hayvan.FotografYolu
            };

            if (adminMi)
            {
                model.Sahipler = await SahipSecimListesiGetirAsync(model.SahipId);
            }

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormModeli model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var adminMi = User.IsInRole(Roller.Admin);
            var kullaniciId = AktifKullaniciId();

            var (mevcut, yetkisizKontrol) = await _hayvanServisi.EvcilHayvanGetirAsync(
                id,
                kullaniciId,
                tumunuGorebilirMi: adminMi,
                detaylariDahilEt: false);

            if (yetkisizKontrol)
            {
                return Forbid();
            }

            if (mevcut is null)
            {
                return NotFound();
            }

            model.MevcutFotografYolu = mevcut.FotografYolu;

            if (!ModelState.IsValid)
            {
                if (adminMi)
                {
                    model.Sahipler = await SahipSecimListesiGetirAsync(model.SahipId);
                }
                return View(model);
            }

            string? yeniFotografYolu = mevcut.FotografYolu;
            string? silinecekEskiFoto = null;

            if (model.FotografDosyasi is not null && model.FotografDosyasi.Length > 0)
            {
                yeniFotografYolu = await FotografKaydetAsync(model.FotografDosyasi);
                silinecekEskiFoto = mevcut.FotografYolu;
            }
            else if (model.FotografiKaldir && !string.IsNullOrWhiteSpace(mevcut.FotografYolu))
            {
                yeniFotografYolu = null;
                silinecekEskiFoto = mevcut.FotografYolu;
            }

            var guncellenecek = new EvcilHayvan
            {
                Id = model.Id,
                SahipId = adminMi && !string.IsNullOrWhiteSpace(model.SahipId) ? model.SahipId : mevcut.SahipId,
                Ad = model.Ad,
                Tur = model.Tur,
                Irk = model.Irk,
                DogumTarihi = model.DogumTarihi,
                Kilo = model.Kilo,
                FotografYolu = yeniFotografYolu
            };

            var (basarili, hataMesaji, yetkisizMi) = await _hayvanServisi.EvcilHayvanGuncelleAsync(
                guncellenecek,
                kullaniciId,
                adminMi);

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (!basarili)
            {
                if (yeniFotografYolu != mevcut.FotografYolu && yeniFotografYolu is not null)
                {
                    EskiFotografiSil(yeniFotografYolu);
                }

                ModelState.AddModelError(string.Empty, hataMesaji ?? "Evcil hayvan güncellenemedi.");
                if (adminMi)
                {
                    model.Sahipler = await SahipSecimListesiGetirAsync(model.SahipId);
                }
                return View(model);
            }

            if (silinecekEskiFoto is not null)
            {
                EskiFotografiSil(silinecekEskiFoto);
            }

            TempData["Basari"] = "Evcil hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = model.Id });
        }

        [HttpGet]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        public async Task<IActionResult> Sil(int id)
        {
            var adminMi = User.IsInRole(Roller.Admin);
            var (hayvan, yetkisizMi) = await _hayvanServisi.EvcilHayvanGetirAsync(
                id,
                AktifKullaniciId(),
                tumunuGorebilirMi: adminMi,
                detaylariDahilEt: true);

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (hayvan is null)
            {
                return NotFound();
            }

            return View(hayvan);
        }

        [HttpPost, ActionName("Sil")]
        [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var adminMi = User.IsInRole(Roller.Admin);
            var (basarili, hataMesaji, yetkisizMi, silinecekFoto) = await _hayvanServisi.EvcilHayvanSilAsync(
                id,
                AktifKullaniciId(),
                adminMi);

            if (yetkisizMi)
            {
                return Forbid();
            }

            if (!basarili)
            {
                TempData["Hata"] = hataMesaji ?? "Evcil hayvan silinemedi.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(silinecekFoto))
            {
                EskiFotografiSil(silinecekFoto);
            }

            TempData["Basari"] = "Evcil hayvan kaydı başarıyla silindi.";
            return RedirectToAction(nameof(Index));
        }

        private string AktifKullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private bool TumHayvanlariGorebilirMi() =>
            User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

        private async Task<List<SelectListItem>> SahipSecimListesiGetirAsync(string? seciliId)
        {
            var sahipler = await _hayvanServisi.HayvanSahipleriniGetirAsync();
            return sahipler.Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.AdSoyad} ({u.Email})",
                Selected = u.Id == seciliId
            }).ToList();
        }

        private async Task<string> FotografKaydetAsync(IFormFile dosya)
        {
            var klasorYolu = Path.Combine(_ortam.WebRootPath, "yuklemeler", "hayvanlar");
            Directory.CreateDirectory(klasorYolu);

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            var guvenliDosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
            var tamYol = Path.Combine(klasorYolu, guvenliDosyaAdi);

            await using var akis = new FileStream(tamYol, FileMode.Create);
            await dosya.CopyToAsync(akis);

            return $"/yuklemeler/hayvanlar/{guvenliDosyaAdi}";
        }

        private void EskiFotografiSil(string sanalYol)
        {
            if (!sanalYol.StartsWith("/yuklemeler/hayvanlar/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var dosyaAdi = Path.GetFileName(sanalYol);
            var tamYol = Path.Combine(_ortam.WebRootPath, "yuklemeler", "hayvanlar", dosyaAdi);
            if (System.IO.File.Exists(tamYol))
            {
                System.IO.File.Delete(tamYol);
            }
        }
    }
}

