using Microsoft.AspNetCore.Mvc;
using VeterinlerKlinikSistemi.DTOlar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers.Api
{
    [ApiController]
    [Route("api/veterinerler")]
    public class VeterinerlerApiController : ControllerBase
    {
        private readonly IVeterinerServisi _veterinerServisi;
        private readonly IRandevuServisi _randevuServisi;
        private readonly IKlinikServisi _klinikServisi;

        public VeterinerlerApiController(
            IVeterinerServisi veterinerServisi,
            IRandevuServisi randevuServisi,
            IKlinikServisi klinikServisi)
        {
            _veterinerServisi = veterinerServisi;
            _randevuServisi = randevuServisi;
            _klinikServisi = klinikServisi;
        }

        /// <summary>
        /// Aktif veteriner hekimleri opsiyonel şehir, klinik, hizmet, müsait gün ve uzmanlık filtresiyle DTO olarak listeler.
        /// Örnek: GET /api/veterinerler?sehir=Sakarya&amp;klinikId=1&amp;uzmanlik=Cerrahi
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<VeterinerDto>>> TumunuGetir(
            [FromQuery] int? klinikId,
            [FromQuery] string? uzmanlik,
            [FromQuery] string? sehir,
            [FromQuery] int? hizmetId,
            [FromQuery] DayOfWeek? gun)
        {
            var veterinerler = await _veterinerServisi.TumVeterinerleriGetirAsync(
                klinikId,
                uzmanlik,
                sadeceAktif: true,
                sehir: sehir,
                hizmetId: hizmetId,
                musaitGun: gun);

            var sonuc = veterinerler.Select(v => new VeterinerDto
            {
                Id = v.Id,
                KlinikId = v.KlinikId,
                KlinikAd = v.Klinik.Ad,
                AdSoyad = v.AdSoyad,
                UzmanlikAlanlari = v.UzmanlikAlanlari,
                VerebildigiHizmetler = v.VeterinerHizmetleri
                    .Select(vh => vh.Hizmet.Ad)
                    .OrderBy(ad => ad)
                    .ToList()
            }).ToList();

            return Ok(sonuc);
        }

        /// <summary>
        /// Belirli bir veteriner hekimin detay DTO bilgisini döner.
        /// Örnek: GET /api/veterinerler/1
        /// </summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(VeterinerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<VeterinerDto>> DetayGetir(int id)
        {
            var v = await _veterinerServisi.VeterinerGetirAsync(id, detaylariDahilEt: true);
            if (v is null || !v.AktifMi)
            {
                return NotFound(new { mesaj = "Veteriner hekim bulunamadı." });
            }

            var dto = new VeterinerDto
            {
                Id = v.Id,
                KlinikId = v.KlinikId,
                KlinikAd = v.Klinik.Ad,
                AdSoyad = v.AdSoyad,
                UzmanlikAlanlari = v.UzmanlikAlanlari,
                VerebildigiHizmetler = v.VeterinerHizmetleri
                    .Select(vh => vh.Hizmet.Ad)
                    .OrderBy(ad => ad)
                    .ToList()
            };

            return Ok(dto);
        }

        /// <summary>
        /// Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saat aralıklarını döner.
        /// Örnek: GET /api/veterinerler/uygun?hizmetId=1&amp;tarih=2026-12-20
        /// </summary>
        [HttpGet("uygun")]
        [ProducesResponseType(typeof(List<UygunSaatDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<UygunSaatDto>>> UygunHekimleriGetir(
            [FromQuery] int hizmetId,
            [FromQuery] DateOnly? tarih,
            [FromQuery] int? veterinerId)
        {
            if (hizmetId <= 0)
            {
                return BadRequest(new { mesaj = "Geçerli bir 'hizmetId' parametresi gereklidir." });
            }

            if (!tarih.HasValue)
            {
                return BadRequest(new { mesaj = "Geçerli bir 'tarih' (yyyy-AA-gg) parametresi gereklidir." });
            }

            if (tarih.Value < DateOnly.FromDateTime(DateTime.Today))
            {
                return BadRequest(new { mesaj = "Geçmiş bir tarih için uygun saat sorgulanamaz." });
            }

            var hizmet = await _klinikServisi.HizmetGetirAsync(hizmetId);
            if (hizmet is null || !hizmet.AktifMi)
            {
                return NotFound(new { mesaj = "Seçilen hizmet bulunamadı veya aktif değil." });
            }

            var uygunluklar = await _randevuServisi.UygunSaatleriGetirAsync(
                hizmetId,
                tarih.Value,
                veterinerId);

            var dtoListe = uygunluklar.Select(u => new UygunSaatDto
            {
                VeterinerId = u.VeterinerId,
                VeterinerAdSoyad = u.VeterinerAdSoyad,
                UzmanlikAlanlari = u.UzmanlikAlanlari,
                KlinikId = u.KlinikId,
                KlinikAd = u.KlinikAd,
                BosSaatler = u.BosSaatler
            }).ToList();

            return Ok(dtoListe);
        }
    }
}

