using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Veri;

namespace VeterinlerKlinikSistemi.Mcp
{
    public class McpAnahtarKimlikDogrulamaHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SemaAdi = "McpApiAnahtari";
        public const string PolitikaAdi = "McpYetkiliPolitika";

        private readonly UygulamaDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public McpAnahtarKimlikDogrulamaHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            UygulamaDbContext db,
            UserManager<Kullanici> kullaniciYoneticisi)
            : base(options, logger, encoder)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var anahtar = AnahtariAyikla();
            if (string.IsNullOrWhiteSpace(anahtar))
            {
                return AuthenticateResult.NoResult();
            }

            if (!anahtar.StartsWith("vet_", StringComparison.Ordinal) || anahtar.Length < 16)
            {
                return AuthenticateResult.Fail("Geçersiz MCP API anahtarı formatı.");
            }

            var kullanici = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.McpApiAnahtari == anahtar);

            if (kullanici is null)
            {
                return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş MCP API anahtarı.");
            }

            var roller = await _kullaniciYoneticisi.GetRolesAsync(kullanici);

            var haklar = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, kullanici.Id),
                new(ClaimTypes.Name, kullanici.AdSoyad),
                new(ClaimTypes.Email, kullanici.Email ?? string.Empty)
            };

            foreach (var rol in roller)
            {
                haklar.Add(new Claim(ClaimTypes.Role, rol));
            }

            var kimlik = new ClaimsIdentity(haklar, SemaAdi);
            var ilke = new ClaimsPrincipal(kimlik);
            var bilet = new AuthenticationTicket(ilke, SemaAdi);

            return AuthenticateResult.Success(bilet);
        }

        protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Bearer realm=\"VeterinerKlinikMcp\"";
            Response.ContentType = "application/json; charset=utf-8";

            var hataGovdesi = JsonSerializer.Serialize(new
            {
                hata = "Yetkisiz MCP erişimi.",
                aciklama = "Profil sayfanızdaki MCP API anahtarını 'Authorization: Bearer <anahtar>' veya 'X-Mcp-Api-Key: <anahtar>' başlığı ile gönderiniz."
            });

            await Response.WriteAsync(hataGovdesi);
        }

        private string? AnahtariAyikla()
        {
            var authBaslik = Request.Headers.Authorization.ToString();
            if (!string.IsNullOrWhiteSpace(authBaslik) &&
                authBaslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return authBaslik["Bearer ".Length..].Trim();
            }

            if (Request.Headers.TryGetValue("X-Mcp-Api-Key", out var ozelBaslik) &&
                !string.IsNullOrWhiteSpace(ozelBaslik))
            {
                return ozelBaslik.ToString().Trim();
            }

            return null;
        }
    }
}

