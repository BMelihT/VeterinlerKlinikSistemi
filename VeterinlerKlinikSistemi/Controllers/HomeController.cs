using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinlerKlinikSistemi.Models;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.AnaSayfa;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly IVeterinerServisi _veterinerServisi;

        public HomeController(
            IKlinikServisi klinikServisi,
            IVeterinerServisi veterinerServisi)
        {
            _klinikServisi = klinikServisi;
            _veterinerServisi = veterinerServisi;
        }

        public async Task<IActionResult> Index()
        {
            var aktifKlinikler = await _klinikServisi.TumKlinikleriGetirAsync(sadeceAktif: true);
            var aktifHizmetler = await _klinikServisi.HizmetleriGetirAsync(sadeceAktif: true);
            var aktifVeterinerler = await _veterinerServisi.TumVeterinerleriGetirAsync(sadeceAktif: true);

            var model = new AnaSayfaGorunumModeli
            {
                AktifKlinikSayisi = aktifKlinikler.Count,
                AktifHizmetSayisi = aktifHizmetler.Count,
                AktifVeterinerSayisi = aktifVeterinerler.Count,
                OneCikanKlinikler = aktifKlinikler.Take(3).ToList(),
                OneCikanHizmetler = aktifHizmetler.Take(6).ToList(),
                OneCikanVeterinerler = aktifVeterinerler.Take(3).ToList()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
