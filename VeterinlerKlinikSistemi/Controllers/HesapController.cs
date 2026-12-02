using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.Hesap;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Veri;

namespace VeterinlerKlinikSistemi.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;
        private readonly SignInManager<Kullanici> _oturumYoneticisi;

        public HesapController(
            UserManager<Kullanici> kullaniciYoneticisi,
            SignInManager<Kullanici> oturumYoneticisi)
        {
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _oturumYoneticisi = oturumYoneticisi;
        }

        [HttpGet]
        public IActionResult Giris(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new GirisGorunumModeli { DonusUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisGorunumModeli model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta.Trim());
            if (kullanici is null)
            {
                ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
                return View(model);
            }

            var sonuc = await _oturumYoneticisi.PasswordSignInAsync(
                kullanici,
                model.Sifre,
                model.BeniHatirla,
                lockoutOnFailure: false);

            if (sonuc.Succeeded)
            {
                TempData["Basari"] = $"Hoş geldiniz, {kullanici.AdSoyad}.";

                if (!string.IsNullOrWhiteSpace(model.DonusUrl) && Url.IsLocalUrl(model.DonusUrl))
                {
                    return Redirect(model.DonusUrl);
                }

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        [HttpGet]
        public IActionResult Kayit()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new KayitGorunumModeli());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitGorunumModeli model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var eposta = model.Eposta.Trim();
            var yeniKullanici = new Kullanici
            {
                UserName = eposta,
                Email = eposta,
                AdSoyad = model.AdSoyad.Trim(),
                PhoneNumber = model.Telefon?.Trim(),
                McpApiAnahtari = VeriTohumlayici.YeniMcpAnahtariUret()
            };

            var olusturmaSonucu = await _kullaniciYoneticisi.CreateAsync(yeniKullanici, model.Sifre);
            if (olusturmaSonucu.Succeeded)
            {
                await _kullaniciYoneticisi.AddToRoleAsync(yeniKullanici, Roller.Uye);
                await _oturumYoneticisi.SignInAsync(yeniKullanici, isPersistent: false);

                TempData["Basari"] = "Üyeliğiniz başarıyla oluşturuldu. Hoş geldiniz!";
                return RedirectToAction("Index", "Home");
            }

            foreach (var hata in olusturmaSonucu.Errors)
            {
                ModelState.AddModelError(string.Empty, IdentityHatasiTurkcelestir(hata));
            }

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _oturumYoneticisi.SignOutAsync();
            TempData["Basari"] = "Oturumunuz güvenli bir şekilde kapatıldı.";
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profil()
        {
            var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
            if (kullanici is null)
            {
                return RedirectToAction(nameof(Giris));
            }

            // Eski hesapta MCP anahtari yoksa uret
            if (string.IsNullOrWhiteSpace(kullanici.McpApiAnahtari))
            {
                kullanici.McpApiAnahtari = VeriTohumlayici.YeniMcpAnahtariUret();
                await _kullaniciYoneticisi.UpdateAsync(kullanici);
            }

            var roller = await _kullaniciYoneticisi.GetRolesAsync(kullanici);

            var model = new ProfilGorunumModeli
            {
                AdSoyad = kullanici.AdSoyad,
                Eposta = kullanici.Email ?? string.Empty,
                Telefon = kullanici.PhoneNumber,
                McpApiAnahtari = kullanici.McpApiAnahtari,
                KayitTarihi = kullanici.KayitTarihi,
                Roller = roller
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> McpAnahtariYenile()
        {
            var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
            if (kullanici is null)
            {
                return RedirectToAction(nameof(Giris));
            }

            kullanici.McpApiAnahtari = VeriTohumlayici.YeniMcpAnahtariUret();
            await _kullaniciYoneticisi.UpdateAsync(kullanici);

            TempData["Basari"] = "MCP API anahtarınız başarıyla yenilendi.";
            return RedirectToAction(nameof(Profil));
        }

        [HttpGet]
        public IActionResult ErisimEngellendi()
        {
            return View();
        }

        private static string IdentityHatasiTurkcelestir(IdentityError hata)
        {
            return hata.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresi ile kayıtlı bir hesap zaten var.",
                "InvalidEmail" => "Geçerli bir e-posta adresi giriniz.",
                "PasswordTooShort" => "Şifre en az 3 karakter olmalıdır.",
                _ => hata.Description
            };
        }
    }
}

