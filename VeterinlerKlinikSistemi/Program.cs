using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinlerKlinikSistemi.Mcp;
using VeterinlerKlinikSistemi.Models.Varliklar;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;
using VeterinlerKlinikSistemi.Servisler.Uygulamalar;
using VeterinlerKlinikSistemi.Veri;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı (SQL Server LocalDB)
var baglantiCumlesi = builder.Configuration.GetConnectionString("VarsayilanBaglanti")
    ?? throw new InvalidOperationException("'VarsayilanBaglanti' bağlantı dizesi bulunamadı.");

builder.Services.AddDbContext<UygulamaDbContext>(options =>
    options.UseSqlServer(baglantiCumlesi));

// ASP.NET Core Identity ve Rol Bazlı Yetkilendirme
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    // Ödev şartı gereği varsayılan Admin şifresi "sau" desteklenir
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<UygulamaDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(12);

    // REST API isteklerinde 302 yönlendirme yerine standart 401/403 durum kodları döndür
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// MCP ucu için kişisel API anahtarı (Bearer / X-Mcp-Api-Key) kimlik doğrulaması
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarKimlikDogrulamaHandler>(
        McpAnahtarKimlikDogrulamaHandler.SemaAdi,
        _ => { });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(McpAnahtarKimlikDogrulamaHandler.PolitikaAdi, policy =>
    {
        policy.AddAuthenticationSchemes(McpAnahtarKimlikDogrulamaHandler.SemaAdi);
        policy.RequireAuthenticatedUser();
    });

// MCP Inspector ve harici istemciler için CORS politikası
builder.Services.AddCors(options =>
{
    options.AddPolicy("McpCorsPolitikasi", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("Mcp-Session-Id");
    });
});

builder.Services.AddHttpContextAccessor();

// Ortak iş mantığı servis katmanı (MVC + REST API + MCP ortak kullanır)
builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();
builder.Services.AddScoped<IVeterinerServisi, VeterinerServisi>();
builder.Services.AddScoped<IEvcilHayvanServisi, EvcilHayvanServisi>();
builder.Services.AddScoped<IAsiServisi, AsiServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IRaporServisi, RaporServisi>();

// MCP (Model Context Protocol) Sunucusu
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.Stateless = true;
    })
    .WithToolsFromAssembly();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Varsayılan roller ve başlangıç verileri
await VeriTohumlayici.YukleAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Geliştirme ortamında yerel MCP istemcilerinin (MCP Inspector) sertifika ve yönlendirme hatası yaşamaması için /mcp yolunda HTTPS yönlendirmesi atlanır
app.UseWhen(
    context => !app.Environment.IsDevelopment() || !context.Request.Path.StartsWithSegments("/mcp"),
    branch => branch.UseHttpsRedirection());
app.UseRouting();
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Yetkilendirme ile korunan MCP ucu (/mcp)
app.MapMcp("/mcp")
    .RequireCors("McpCorsPolitikasi")
    .RequireAuthorization(McpAnahtarKimlikDogrulamaHandler.PolitikaAdi);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
