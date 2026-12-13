using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinlerKlinikSistemi.DTOlar;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Controllers.Api
{
    [ApiController]
    [Authorize]
    [Route("api/evcil-hayvanlar")]
    public class EvcilHayvanlarApiController : ControllerBase
    {
        private readonly IRaporServisi _raporServisi;

        public EvcilHayvanlarApiController(IRaporServisi raporServisi)
        {
            _raporServisi = raporServisi;
        }

        /// <summary>
        /// Belirli bir evcil hayvanın geçmiş ve yaklaşan aşılarını DTO olarak döner (IDOR korumalı).
        /// Örnek: GET /api/evcil-hayvanlar/1/asilar
        /// </summary>
        [HttpGet("{id:int}/asilar")]
        [ProducesResponseType(typeof(EvcilHayvanAsiOzetDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EvcilHayvanAsiOzetDto>> AsiGecmisiniGetir(int id)
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var tumunuGorebilir = User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

            var (ozet, yetkisizMi) = await _raporServisi.EvcilHayvanAsiOzetiGetirAsync(
                id,
                kullaniciId,
                tumunuGorebilir);

            if (yetkisizMi)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    mesaj = "Bu evcil hayvanın aşı kayıtlarına erişim yetkiniz bulunmamaktadır."
                });
            }

            if (ozet is null)
            {
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });
            }

            return Ok(ozet);
        }
    }
}

