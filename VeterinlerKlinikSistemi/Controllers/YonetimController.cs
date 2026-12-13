using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class YonetimController : Controller
    {
        private readonly IRaporServisi _raporServisi;
        private readonly IKlinikServisi _klinikServisi;

        public YonetimController(
            IRaporServisi raporServisi,
            IKlinikServisi klinikServisi)
        {
            _raporServisi = raporServisi;
            _klinikServisi = klinikServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ozet = await _raporServisi.GenelOzetGetirAsync();
            var klinikler = await _klinikServisi.TumKlinikleriGetirAsync(sadeceAktif: false);

            ViewBag.Klinikler = klinikler;
            return View(ozet);
        }
    }
}

