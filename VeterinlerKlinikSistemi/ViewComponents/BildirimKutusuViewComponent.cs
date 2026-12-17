using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VeterinlerKlinikSistemi.Models.Enumlar;
using VeterinlerKlinikSistemi.Models.GorunumModelleri.Bildirim;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Servisler.Arayuzler;

namespace VeterinlerKlinikSistemi.ViewComponents
{
    public class BildirimKutusuViewComponent : ViewComponent
    {
        private readonly IAsiServisi _asiServisi;
        private readonly IRandevuServisi _randevuServisi;

        public BildirimKutusuViewComponent(
            IAsiServisi asiServisi,
            IRandevuServisi randevuServisi)
        {
            _asiServisi = asiServisi;
            _randevuServisi = randevuServisi;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new BildirimKutusuModeli();
            var kullanici = HttpContext.User;

            if (kullanici?.Identity?.IsAuthenticated != true)
            {
                return View(model);
            }

            var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(kullaniciId))
            {
                return View(model);
            }

            var adminMi = kullanici.IsInRole(Roller.Admin);
            var veterinerMi = kullanici.IsInRole(Roller.Veteriner);
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var simdi = DateTime.Now;

            if (adminMi || veterinerMi)
            {
                // Admin ve Veteriner icin yalnizca randevu onay ve muayene akisi bildirimleri
                model.AltBaslik = adminMi
                    ? "Randevu onay talepleri ve klinik takvimi"
                    : "Size atanan randevu onay ve muayene takvimi";
                model.BosDurumMesaji = "Onay bekleyen randevu talebi bulunmuyor";

                var randevular = await _randevuServisi.RandevulariGetirAsync(kullaniciId, adminMi, veterinerMi);

                var bekleyenler = randevular
                    .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                    .OrderBy(r => r.BaslangicTarihSaat)
                    .Take(6)
                    .ToList();

                foreach (var r in bekleyenler)
                {
                    model.AcilUyariVarMi = true;
                    model.Bildirimler.Add(new BildirimOgesiModeli
                    {
                        Baslik = $"Onay Bekliyor: {r.EvcilHayvan.Ad}",
                        Aciklama = $"{r.Hizmet.Ad} • {r.BaslangicTarihSaat:dd.MM.yyyy HH:mm} ({r.Veteriner.AdSoyad})",
                        Etiket = "Onay Bekliyor",
                        Seviye = "uyari",
                        Kontrolcu = "Randevular",
                        Aksiyon = "Detay",
                        KayitId = r.Id
                    });
                }

                var yaklasanOnaylilar = randevular
                    .Where(r => r.Durum == RandevuDurumu.Onaylandi &&
                                DateOnly.FromDateTime(r.BaslangicTarihSaat) >= bugun &&
                                DateOnly.FromDateTime(r.BaslangicTarihSaat) <= bugun.AddDays(3))
                    .OrderBy(r => r.BaslangicTarihSaat)
                    .Take(3)
                    .ToList();

                foreach (var r in yaklasanOnaylilar)
                {
                    model.Bildirimler.Add(new BildirimOgesiModeli
                    {
                        Baslik = $"Planlı Randevu: {r.EvcilHayvan.Ad}",
                        Aciklama = $"{r.Hizmet.Ad} • {r.BaslangicTarihSaat:dd.MM HH:mm}",
                        Etiket = "Onaylı",
                        Seviye = "basari",
                        Kontrolcu = "Randevular",
                        Aksiyon = "Detay",
                        KayitId = r.Id
                    });
                }
            }
            else
            {
                // Üye (Hayvan Sahibi) bildirimleri: Geciken ve yaklaşan aşılar + randevu durumları
                model.AltBaslik = "Aşı hatırlatmaları ve randevu durumu";
                model.BosDurumMesaji = "Yaklaşan aşı veya bekleyen bildirim yok";

                var (asilar, _) = await _asiServisi.AsiKayitlariniGetirAsync(kullaniciId, tumunuGorebilirMi: false);

                var yaklasanVeGecikenAsilar = asilar
                    .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value <= bugun.AddDays(30))
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Take(5)
                    .ToList();

                foreach (var a in yaklasanVeGecikenAsilar)
                {
                    var gunFarki = a.SonrakiDozTarihi!.Value.DayNumber - bugun.DayNumber;
                    var gecikti = gunFarki < 0;
                    if (gecikti || gunFarki <= 7)
                    {
                        model.AcilUyariVarMi = true;
                    }

                    string durumMetni = gecikti
                        ? $"Aşı tarihi {Math.Abs(gunFarki)} gün gecikti! ({a.SonrakiDozTarihi.Value:dd.MM.yyyy})"
                        : gunFarki == 0
                            ? "Bugün aşı tekrar günü!"
                            : $"Sonraki doza {gunFarki} gün kaldı ({a.SonrakiDozTarihi.Value:dd.MM.yyyy})";

                    model.Bildirimler.Add(new BildirimOgesiModeli
                    {
                        Baslik = $"{a.EvcilHayvan.Ad} — {a.AsiAdi}",
                        Aciklama = durumMetni,
                        Etiket = gecikti ? "Gecikti" : $"{gunFarki} gün",
                        Seviye = gecikti ? "tehlike" : "uyari",
                        Kontrolcu = "Asilar",
                        Aksiyon = "Detay",
                        KayitId = a.Id
                    });
                }

                var randevular = await _randevuServisi.RandevulariGetirAsync(kullaniciId, adminMi: false, veterinerMi: false);

                var aktifRandevular = randevular
                    .Where(r => r.BaslangicTarihSaat >= simdi &&
                                (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Bekliyor))
                    .OrderBy(r => r.BaslangicTarihSaat)
                    .Take(3)
                    .ToList();

                foreach (var r in aktifRandevular)
                {
                    var onayli = r.Durum == RandevuDurumu.Onaylandi;
                    model.Bildirimler.Add(new BildirimOgesiModeli
                    {
                        Baslik = $"Randevu: {r.EvcilHayvan.Ad} ({r.Hizmet.Ad})",
                        Aciklama = $"{r.BaslangicTarihSaat:dd.MM.yyyy HH:mm} • {r.Veteriner.AdSoyad}",
                        Etiket = onayli ? "Onaylandı" : "Bekliyor",
                        Seviye = onayli ? "basari" : "bilgi",
                        Kontrolcu = "Randevular",
                        Aksiyon = "Detay",
                        KayitId = r.Id
                    });
                }
            }

            return View(model);
        }
    }
}
