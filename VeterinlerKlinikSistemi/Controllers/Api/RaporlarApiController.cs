using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinlerKlinikSistemi.DTOlar;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers.Api
{
    [ApiController]
    [Authorize(Roles = Roller.Admin)]
    [Route("api/raporlar")]
    public class RaporlarApiController : ControllerBase
    {
        private readonly IRaporServisi _raporServisi;

        public RaporlarApiController(IRaporServisi raporServisi)
        {
            _raporServisi = raporServisi;
        }

        /// <summary>
        /// Hizmet türüne göre randevu sayısı ve ciro raporunu LINQ gruplamasıyla döner.
        /// Örnek: GET /api/raporlar/hizmet-ciro?baslangic=2026-11-01&amp;bitis=2026-12-31&amp;klinikId=1
        /// </summary>
        [HttpGet("hizmet-ciro")]
        [ProducesResponseType(typeof(List<HizmetCiroRaporDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<HizmetCiroRaporDto>>> HizmetCiroRaporuGetir(
            [FromQuery] DateOnly? baslangic,
            [FromQuery] DateOnly? bitis,
            [FromQuery] int? klinikId)
        {
            if (baslangic.HasValue && bitis.HasValue && bitis.Value < baslangic.Value)
            {
                return BadRequest(new { mesaj = "Bitiş tarihi başlangıç tarihinden önce olamaz." });
            }

            var rapor = await _raporServisi.HizmetCiroRaporuGetirAsync(baslangic, bitis, klinikId);
            return Ok(rapor);
        }

        /// <summary>
        /// Admin paneli için genel sistem istatistik özetini döner.
        /// Örnek: GET /api/raporlar/ozet
        /// </summary>
        [HttpGet("ozet")]
        [ProducesResponseType(typeof(YonetimOzetDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<YonetimOzetDto>> GenelOzetGetir()
        {
            var ozet = await _raporServisi.GenelOzetGetirAsync();
            return Ok(ozet);
        }
    }
}

