using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.Mcp
{
    [McpServerToolType]
    public class VeterinerKlinikMcpAraclari
    {
        private static readonly JsonSerializerOptions JsonAyarlari = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly IHttpContextAccessor _httpBaglamErisimcisi;
        private readonly IKlinikServisi _klinikServisi;
        private readonly IRandevuServisi _randevuServisi;
        private readonly IEvcilHayvanServisi _hayvanServisi;
        private readonly IRaporServisi _raporServisi;

        public VeterinerKlinikMcpAraclari(
            IHttpContextAccessor httpBaglamErisimcisi,
            IKlinikServisi klinikServisi,
            IRandevuServisi randevuServisi,
            IEvcilHayvanServisi hayvanServisi,
            IRaporServisi raporServisi)
        {
            _httpBaglamErisimcisi = httpBaglamErisimcisi;
            _klinikServisi = klinikServisi;
            _randevuServisi = randevuServisi;
            _hayvanServisi = hayvanServisi;
            _raporServisi = raporServisi;
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Seçilen klinik hizmeti ve tarih (yyyy-MM-dd) için uygun veteriner hekimleri ve hizmet süresi dahil çakışmasız boş randevu saatlerini listeler.")]
        public async Task<string> UygunSaatlerAsync(
            [Description("Sorgulanacak klinik hizmetinin ID numarası (ör. 1)")] int hizmetId,
            [Description("Randevu tarihi, yyyy-MM-dd formatında (ör. 2026-12-20)")] string tarih)
        {
            var (_, yetkiliMi, hata) = AktifKullaniciBilgisiAl();
            if (!yetkiliMi)
            {
                return JsonCikti(new { basarili = false, mesaj = hata });
            }

            if (hizmetId <= 0)
            {
                return JsonCikti(new { basarili = false, mesaj = "Geçerli bir 'hizmetId' değeri giriniz." });
            }

            if (!DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
            {
                return JsonCikti(new
                {
                    basarili = false,
                    mesaj = "Tarih formatı geçersiz. Lütfen 'yyyy-MM-dd' (ör. 2026-12-20) formatında gönderiniz."
                });
            }

            var hizmet = await _klinikServisi.HizmetGetirAsync(hizmetId);
            if (hizmet is null || !hizmet.AktifMi)
            {
                return JsonCikti(new { basarili = false, mesaj = $"ID={hizmetId} olan aktif bir hizmet bulunamadı." });
            }

            var uygunHekimler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, secilenTarih);

            return JsonCikti(new
            {
                basarili = true,
                hizmet = new
                {
                    id = hizmet.Id,
                    ad = hizmet.Ad,
                    klinikAd = hizmet.Klinik.Ad,
                    sureDakika = hizmet.SureDakika,
                    ucretTL = hizmet.Ucret
                },
                tarih = secilenTarih.ToString("yyyy-MM-dd"),
                gun = GunYardimcisi.TurkceAd(secilenTarih.DayOfWeek),
                uygunHekimler = uygunHekimler.Select(h => new
                {
                    veterinerId = h.VeterinerId,
                    veterinerAdSoyad = h.VeterinerAdSoyad,
                    uzmanlikAlanlari = h.UzmanlikAlanlari,
                    klinikAd = h.KlinikAd,
                    bosSaatler = h.BosSaatler
                })
            });
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Oturum açmış kullanıcının belirtilen isimdeki evcil hayvanının geçmiş aşı kayıtlarını ve yaklaşan bir sonraki doz tarihlerini döner.")]
        public async Task<string> AsiTakvimiAsync(
            [Description("Evcil hayvanın adı (ör. Tarçın, Limon, Badem)")] string hayvanAdi)
        {
            var (kullaniciId, yetkiliMi, hata) = AktifKullaniciBilgisiAl();
            if (!yetkiliMi)
            {
                return JsonCikti(new { basarili = false, mesaj = hata });
            }

            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return JsonCikti(new { basarili = false, mesaj = "Lütfen evcil hayvanın adını belirtiniz." });
            }

            var ozet = await _raporServisi.AdaGoreAsiOzetiGetirAsync(kullaniciId, hayvanAdi);
            if (ozet is null)
            {
                var kullaniciHayvanlari = await _hayvanServisi.EvcilHayvanlariGetirAsync(
                    kullaniciId,
                    tumunuGorebilirMi: false);

                return JsonCikti(new
                {
                    basarili = false,
                    mesaj = $"Hesabınıza kayıtlı '{hayvanAdi.Trim()}' adında bir evcil hayvan bulunamadı.",
                    kayitliEvcilHayvanlariniz = kullaniciHayvanlari.Select(h => new { h.Id, h.Ad, h.Tur, h.Irk })
                });
            }

            return JsonCikti(new
            {
                basarili = true,
                evcilHayvan = new
                {
                    id = ozet.EvcilHayvanId,
                    ad = ozet.Ad,
                    tur = ozet.Tur,
                    irk = ozet.Irk
                },
                yaklasanAsilar = ozet.YaklasanAsilar.Select(a => new
                {
                    asiAdi = a.AsiAdi,
                    sonYapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    sonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                    gecikmisMi = a.GecikmisMi,
                    notlar = a.Notlar
                }),
                gecmisAsilar = ozet.GecmisAsilar.Select(a => new
                {
                    asiAdi = a.AsiAdi,
                    yapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    sonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                    uygulayanHekim = a.UygulayanHekim,
                    notlar = a.Notlar
                })
            });
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Oturum açmış kullanıcının evcil hayvanı için 'Bekliyor' durumunda yeni bir randevu oluşturur. Hizmet süresi dahil müsaitlik ve çakışma kontrolü yapar; çakışma varsa nedenini açıklar.")]
        public async Task<string> RandevuOlusturAsync(
            [Description("Evcil hayvanın ID numarası")] int evcilHayvanId,
            [Description("Alınacak klinik hizmetinin ID numarası")] int hizmetId,
            [Description("Seçilen veteriner hekimin ID numarası")] int veterinerId,
            [Description("Randevu başlangıç tarih ve saati, 'yyyy-MM-dd HH:mm' veya 'yyyy-MM-ddTHH:mm' formatında (ör. 2026-12-20 10:30)")] string tarihSaat)
        {
            var (kullaniciId, yetkiliMi, hata) = AktifKullaniciBilgisiAl();
            if (!yetkiliMi)
            {
                return JsonCikti(new { basarili = false, mesaj = hata });
            }

            var kabulEdilenFormatlar = new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss" };
            if (!DateTime.TryParseExact(
                    tarihSaat.Trim(),
                    kabulEdilenFormatlar,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var baslangicTarihSaat))
            {
                return JsonCikti(new
                {
                    basarili = false,
                    mesaj = "Tarih/saat formatı geçersiz. Lütfen 'yyyy-MM-dd HH:mm' (ör. 2026-12-20 10:30) formatında gönderiniz."
                });
            }

            var kullanici = _httpBaglamErisimcisi.HttpContext?.User;
            var adminMi = kullanici?.IsInRole(Roller.Admin) == true;

            var (basarili, hataMesaji, yetkisizMi, randevu) = await _randevuServisi.RandevuOlusturAsync(
                evcilHayvanId,
                hizmetId,
                veterinerId,
                baslangicTarihSaat,
                kullaniciId,
                adminMi);

            if (yetkisizMi)
            {
                return JsonCikti(new
                {
                    basarili = false,
                    mesaj = "Yetki hatası: Yalnızca kendi hesabınıza kayıtlı evcil hayvanlar için randevu oluşturabilirsiniz."
                });
            }

            if (!basarili || randevu is null)
            {
                return JsonCikti(new
                {
                    basarili = false,
                    mesaj = hataMesaji ?? "Randevu oluşturulamadı."
                });
            }

            return JsonCikti(new
            {
                basarili = true,
                mesaj = "Randevu talebiniz 'Bekliyor' durumunda başarıyla oluşturuldu.",
                randevu = new
                {
                    randevuId = randevu.Id,
                    durum = RandevuDurumYardimcisi.Etiket(randevu.Durum),
                    baslangic = randevu.BaslangicTarihSaat.ToString("yyyy-MM-dd HH:mm"),
                    bitis = randevu.BitisTarihSaat.ToString("yyyy-MM-dd HH:mm"),
                    sureDakika = randevu.SureDakika,
                    ucretTL = randevu.Ucret
                }
            });
        }

        [McpServerTool(Name = "bilgilerim_ve_hizmetler")]
        [Description("Oturum açmış kullanıcının kendi evcil hayvanlarını, mevcut randevularını ve sistemdeki aktif klinik hizmetlerini ID numaralarıyla listeler.")]
        public async Task<string> BilgilerimVeHizmetlerAsync()
        {
            var (kullaniciId, yetkiliMi, hata) = AktifKullaniciBilgisiAl();
            if (!yetkiliMi)
            {
                return JsonCikti(new { basarili = false, mesaj = hata });
            }

            var kullanici = _httpBaglamErisimcisi.HttpContext?.User;
            var adminMi = kullanici?.IsInRole(Roller.Admin) == true;
            var veterinerMi = kullanici?.IsInRole(Roller.Veteriner) == true;

            var hayvanlarim = await _hayvanServisi.EvcilHayvanlariGetirAsync(
                kullaniciId,
                tumunuGorebilirMi: false);

            var randevularim = await _randevuServisi.RandevulariGetirAsync(
                kullaniciId,
                adminMi,
                veterinerMi);

            var hizmetler = await _klinikServisi.HizmetleriGetirAsync(sadeceAktif: true);

            return JsonCikti(new
            {
                basarili = true,
                kullaniciAdSoyad = kullanici?.Identity?.Name,
                evcilHayvanlarim = hayvanlarim.Select(h => new
                {
                    evcilHayvanId = h.Id,
                    ad = h.Ad,
                    tur = h.Tur,
                    irk = h.Irk,
                    kiloKg = h.Kilo
                }),
                sonRandevularim = randevularim.Take(10).Select(r => new
                {
                    randevuId = r.Id,
                    evcilHayvan = r.EvcilHayvan.Ad,
                    klinik = r.Klinik.Ad,
                    hizmet = r.Hizmet.Ad,
                    veteriner = r.Veteriner.AdSoyad,
                    tarihSaat = r.BaslangicTarihSaat.ToString("yyyy-MM-dd HH:mm"),
                    durum = RandevuDurumYardimcisi.Etiket(r.Durum),
                    muayeneNotu = r.MuayeneNotu
                }),
                aktifHizmetler = hizmetler.Select(h => new
                {
                    hizmetId = h.Id,
                    hizmetAd = h.Ad,
                    klinikId = h.KlinikId,
                    klinikAd = h.Klinik.Ad,
                    sureDakika = h.SureDakika,
                    ucretTL = h.Ucret
                })
            });
        }

        private (string KullaniciId, bool YetkiliMi, string? HataMesaji) AktifKullaniciBilgisiAl()
        {
            var kullanici = _httpBaglamErisimcisi.HttpContext?.User;
            if (kullanici?.Identity?.IsAuthenticated != true)
            {
                return (string.Empty, false, "Yetkisiz erişim. Geçerli bir MCP API anahtarı gereklidir.");
            }

            var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(kullaniciId))
            {
                return (string.Empty, false, "Kullanıcı kimliği doğrulanamadı.");
            }

            return (kullaniciId, true, null);
        }

        private static string JsonCikti(object veri) => JsonSerializer.Serialize(veri, JsonAyarlari);
    }
}

