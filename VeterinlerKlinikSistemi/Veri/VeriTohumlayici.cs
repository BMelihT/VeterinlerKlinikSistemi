using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinlerKlinikSistemi.Models.Sabitler;
using VeterinlerKlinikSistemi.Models.Varliklar;

namespace VeterinlerKlinikSistemi.Veri
{
    public static class VeriTohumlayici
    {
        public static async Task YukleAsync(IServiceProvider hizmetSaglayici)
        {
            using var kapsam = hizmetSaglayici.CreateScope();
            var saglayici = kapsam.ServiceProvider;

            var db = saglayici.GetRequiredService<UygulamaDbContext>();
            var rolYoneticisi = saglayici.GetRequiredService<RoleManager<IdentityRole>>();
            var kullaniciYoneticisi = saglayici.GetRequiredService<UserManager<Kullanici>>();
            var yapilandirma = saglayici.GetRequiredService<IConfiguration>();
            var gunlukcu = saglayici.GetRequiredService<ILoggerFactory>().CreateLogger("VeriTohumlayici");

            try
            {
                // Bekleyen migration varsa uygula
                if ((await db.Database.GetPendingMigrationsAsync()).Any())
                {
                    await db.Database.MigrateAsync();
                }

                // 1) Rolleri olustur
                foreach (var rolAdi in Roller.TumRoller)
                {
                    if (!await rolYoneticisi.RoleExistsAsync(rolAdi))
                    {
                        await rolYoneticisi.CreateAsync(new IdentityRole(rolAdi));
                    }
                }

                // 2) Varsayilan Admin hesabi
                var adminEposta = yapilandirma["VarsayilanAdmin:Eposta"] ?? "b241200066@sakarya.edu.tr";
                await KullaniciOlusturVeyaGetirAsync(
                    kullaniciYoneticisi,
                    adminEposta,
                    "Sistem Yöneticisi",
                    "0500 000 00 00",
                    "sau",
                    Roller.Admin);

                // 3) Ornek Veteriner hesabi
                var veterinerKullanici = await KullaniciOlusturVeyaGetirAsync(
                    kullaniciYoneticisi,
                    "veteriner@vetklinik.com",
                    "Vet. Hek. Elif Kaya",
                    "0532 111 22 33",
                    "sau",
                    Roller.Veteriner);

                // 4) Ornek Uye (Hayvan Sahibi) hesabi
                var uyeKullanici = await KullaniciOlusturVeyaGetirAsync(
                    kullaniciYoneticisi,
                    "uye@vetklinik.com",
                    "Ahmet Yılmaz",
                    "0533 444 55 66",
                    "sau",
                    Roller.Uye);

                // 5) Ornek klinikler, hizmetler, veterinerler ve evcil hayvan (sadece tablo bossa)
                if (!await db.Klinikler.AnyAsync())
                {
                    var klinik1 = new Klinik
                    {
                        Ad = "Pati Dostu Veteriner Kliniği",
                        Adres = "Kemalpaşa Mah. Üniversite Cad. No:18 Serdivan / Sakarya",
                        Telefon = "0264 211 10 10",
                        Eposta = "iletisim@patidostu.com",
                        AcilisSaati = new TimeOnly(9, 0),
                        KapanisSaati = new TimeOnly(19, 0),
                        AktifMi = true
                    };

                    var klinik2 = new Klinik
                    {
                        Ad = "Sakarya Egzotik ve Cerrahi Veteriner Kliniği",
                        Adres = "Semerciler Mah. Atatürk Bulvarı No:42 Adapazarı / Sakarya",
                        Telefon = "0264 222 20 20",
                        Eposta = "bilgi@sakaryaegzotik.com",
                        AcilisSaati = new TimeOnly(8, 30),
                        KapanisSaati = new TimeOnly(18, 30),
                        AktifMi = true
                    };

                    db.Klinikler.AddRange(klinik1, klinik2);
                    await db.SaveChangesAsync();

                    var hizmetMuayene = new Hizmet
                    {
                        KlinikId = klinik1.Id,
                        Ad = "Genel Muayene",
                        Aciklama = "Kapsamlı fiziksel muayene ve sağlık değerlendirmesi.",
                        SureDakika = 30,
                        Ucret = 600m
                    };
                    var hizmetAsi = new Hizmet
                    {
                        KlinikId = klinik1.Id,
                        Ad = "Aşı Uygulaması",
                        Aciklama = "Karma, kuduz veya iç-dış parazit aşı uygulaması.",
                        SureDakika = 20,
                        Ucret = 850m
                    };
                    var hizmetDis = new Hizmet
                    {
                        KlinikId = klinik1.Id,
                        Ad = "Diş Temizliği",
                        Aciklama = "Ultrasonik diş taşı temizliği ve ağız bakımı.",
                        SureDakika = 45,
                        Ucret = 1750m
                    };
                    var hizmetBakim = new Hizmet
                    {
                        KlinikId = klinik1.Id,
                        Ad = "Tıraş ve Bakım",
                        Aciklama = "Hijyenik tüy kesimi, tırnak ve kulak bakımı.",
                        SureDakika = 60,
                        Ucret = 950m
                    };
                    var hizmetKisirlastirma = new Hizmet
                    {
                        KlinikId = klinik2.Id,
                        Ad = "Kısırlaştırma Operasyonu",
                        Aciklama = "Genel anestezi altında steril cerrahi kısırlaştırma.",
                        SureDakika = 90,
                        Ucret = 4500m
                    };
                    var hizmetEgzotikMuayene = new Hizmet
                    {
                        KlinikId = klinik2.Id,
                        Ad = "Egzotik Hayvan Muayenesi",
                        Aciklama = "Kuş, tavşan ve sürüngenler için uzman muayenesi.",
                        SureDakika = 30,
                        Ucret = 750m
                    };

                    db.Hizmetler.AddRange(
                        hizmetMuayene, hizmetAsi, hizmetDis, hizmetBakim,
                        hizmetKisirlastirma, hizmetEgzotikMuayene);
                    await db.SaveChangesAsync();

                    var vet1 = new Veteriner
                    {
                        KlinikId = klinik1.Id,
                        KullaniciId = veterinerKullanici?.Id,
                        AdSoyad = "Vet. Hek. Elif Kaya",
                        UzmanlikAlanlari = "Küçük Hayvan, Dahiliye, Dermatoloji",
                        Biyografi = "Kedi ve köpek iç hastalıkları ile koruyucu hekimlik alanında 8 yıl deneyim."
                    };

                    var vet2 = new Veteriner
                    {
                        KlinikId = klinik2.Id,
                        AdSoyad = "Vet. Hek. Mehmet Demir",
                        UzmanlikAlanlari = "Cerrahi, Egzotik Hayvan",
                        Biyografi = "Yumuşak doku cerrahisi ve egzotik hayvan sağlığı uzmanı."
                    };

                    db.Veterinerler.AddRange(vet1, vet2);
                    await db.SaveChangesAsync();

                    // Hekim - Hizmet eslestirmeleri
                    db.VeterinerHizmetleri.AddRange(
                        new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetMuayene.Id },
                        new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetAsi.Id },
                        new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetDis.Id },
                        new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetBakim.Id },
                        new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = hizmetKisirlastirma.Id },
                        new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = hizmetEgzotikMuayene.Id });

                    // Haftalik musaitlik saatleri (Pazartesi - Cumartesi)
                    var calismaGunleri = new[]
                    {
                        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                        DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
                    };

                    foreach (var gun in calismaGunleri)
                    {
                        db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                        {
                            VeterinerId = vet1.Id,
                            Gun = gun,
                            BaslangicSaati = new TimeOnly(9, 0),
                            BitisSaati = new TimeOnly(18, 0)
                        });

                        db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                        {
                            VeterinerId = vet2.Id,
                            Gun = gun,
                            BaslangicSaati = new TimeOnly(9, 0),
                            BitisSaati = new TimeOnly(17, 30)
                        });
                    }

                    // Ornek evcil hayvan (Pamuk - Van Kedisi) ve asi gecmisi
                    if (uyeKullanici is not null)
                    {
                        var pamuk = new EvcilHayvan
                        {
                            SahipId = uyeKullanici.Id,
                            Ad = "Pamuk",
                            Tur = "Kedi",
                            Irk = "Van Kedisi",
                            DogumTarihi = new DateOnly(2024, 5, 14),
                            Kilo = 3.90m
                        };

                        db.EvcilHayvanlar.Add(pamuk);
                        await db.SaveChangesAsync();

                        db.AsiKayitlari.AddRange(
                            new AsiKaydi
                            {
                                EvcilHayvanId = pamuk.Id,
                                VeterinerId = vet1.Id,
                                AsiAdi = "Kuduz Aşısı",
                                YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-10)),
                                SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddMonths(2)),
                                Notlar = "Yıllık tekrar dozu planlandı."
                            },
                            new AsiKaydi
                            {
                                EvcilHayvanId = pamuk.Id,
                                VeterinerId = vet1.Id,
                                AsiAdi = "Karma Aşı (FVRCP)",
                                YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-11)),
                                SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(14)),
                                Notlar = "Yan etki gözlenmedi."
                            });
                    }

                    await db.SaveChangesAsync();
                }

                // 6) Mevcut ve yeni kurulumlar icin veri zenginlestirme (Pamuk irk duzeltmesi, Duman British ve Kocaeli klinigi)
                var eskiPamuk = await db.EvcilHayvanlar
                    .FirstOrDefaultAsync(h => h.Ad == "Pamuk" && h.Irk == "British Shorthair");
                if (eskiPamuk is not null)
                {
                    eskiPamuk.Irk = "Van Kedisi";
                    await db.SaveChangesAsync();
                }

                if (uyeKullanici is not null &&
                    !await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uyeKullanici.Id && h.Ad == "Duman"))
                {
                    var duman = new EvcilHayvan
                    {
                        SahipId = uyeKullanici.Id,
                        Ad = "Duman",
                        Tur = "Kedi",
                        Irk = "British Shorthair",
                        DogumTarihi = new DateOnly(2023, 11, 20),
                        Kilo = 4.80m
                    };

                    db.EvcilHayvanlar.Add(duman);
                    await db.SaveChangesAsync();

                    var varsayilanHekim = await db.Veterinerler.FirstOrDefaultAsync();
                    db.AsiKayitlari.Add(new AsiKaydi
                    {
                        EvcilHayvanId = duman.Id,
                        VeterinerId = varsayilanHekim?.Id,
                        AsiAdi = "İç-Dış Parazit Uygulaması",
                        YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-2)),
                        SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(5)),
                        Notlar = "3 aylık koruyucu parazit tekrar dozu yaklaşıyor."
                    });
                    await db.SaveChangesAsync();
                }

                if (!await db.Klinikler.AnyAsync(k => k.Ad == "PatiPark Kocaeli Veteriner Kliniği"))
                {
                    var klinikKocaeli = new Klinik
                    {
                        Ad = "PatiPark Kocaeli Veteriner Kliniği",
                        Adres = "Yenişehir Mah. Demokrasi Bulvarı No:24 İzmit / Kocaeli",
                        Telefon = "0262 311 40 40",
                        Eposta = "iletisim@patiparkkocaeli.com",
                        AcilisSaati = new TimeOnly(8, 30),
                        KapanisSaati = new TimeOnly(20, 0),
                        AktifMi = true
                    };
                    db.Klinikler.Add(klinikKocaeli);
                    await db.SaveChangesAsync();

                    var hizmetCheckup = new Hizmet
                    {
                        KlinikId = klinikKocaeli.Id,
                        Ad = "Kapsamlı Check-Up ve Kan Tahlili",
                        Aciklama = "Hemogram, biyokimya paneli ve detaylı iç hastalıkları kontrolü.",
                        SureDakika = 45,
                        Ucret = 1650m
                    };
                    var hizmetDerma = new Hizmet
                    {
                        KlinikId = klinikKocaeli.Id,
                        Ad = "Dermatoloji ve Alerji Muayenesi",
                        Aciklama = "Deri kazıntısı, mantar testi ve tüy sağlığı değerlendirmesi.",
                        SureDakika = 35,
                        Ucret = 900m
                    };
                    db.Hizmetler.AddRange(hizmetCheckup, hizmetDerma);
                    await db.SaveChangesAsync();

                    var vetKocaeli = new Veteriner
                    {
                        KlinikId = klinikKocaeli.Id,
                        AdSoyad = "Vet. Hek. Canan Yıldız",
                        UzmanlikAlanlari = "Küçük Hayvan, Dermatoloji, Check-Up",
                        Biyografi = "Kedi ve köpek dermatolojisi ile erken tanı laboratuvar uygulamaları uzmanı."
                    };
                    db.Veterinerler.Add(vetKocaeli);
                    await db.SaveChangesAsync();

                    db.VeterinerHizmetleri.AddRange(
                        new VeterinerHizmet { VeterinerId = vetKocaeli.Id, HizmetId = hizmetCheckup.Id },
                        new VeterinerHizmet { VeterinerId = vetKocaeli.Id, HizmetId = hizmetDerma.Id });

                    foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday })
                    {
                        db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                        {
                            VeterinerId = vetKocaeli.Id,
                            Gun = gun,
                            BaslangicSaati = new TimeOnly(9, 30),
                            BitisSaati = new TimeOnly(19, 0)
                        });
                    }

                    await db.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                gunlukcu.LogWarning(ex,
                    "Başlangıç verileri yüklenemedi. Önce 'Add-Migration' ve 'Update-Database' komutlarının çalıştırıldığından emin olun.");
            }
        }

        private static async Task<Kullanici?> KullaniciOlusturVeyaGetirAsync(
            UserManager<Kullanici> kullaniciYoneticisi,
            string eposta,
            string adSoyad,
            string telefon,
            string sifre,
            string rol)
        {
            var mevcut = await kullaniciYoneticisi.FindByEmailAsync(eposta);
            if (mevcut is not null)
            {
                if (!await kullaniciYoneticisi.IsInRoleAsync(mevcut, rol))
                {
                    await kullaniciYoneticisi.AddToRoleAsync(mevcut, rol);
                }
                return mevcut;
            }

            var yeniKullanici = new Kullanici
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true,
                AdSoyad = adSoyad,
                PhoneNumber = telefon,
                McpApiAnahtari = YeniMcpAnahtariUret()
            };

            var sonuc = await kullaniciYoneticisi.CreateAsync(yeniKullanici, sifre);
            if (!sonuc.Succeeded)
            {
                return null;
            }

            await kullaniciYoneticisi.AddToRoleAsync(yeniKullanici, rol);
            return yeniKullanici;
        }

        public static string YeniMcpAnahtariUret()
        {
            return "vet_" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        }
    }
}
