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
                    "Vet. Hek. Sinan Karahan",
                    "0532 240 18 90",
                    "sau",
                    Roller.Veteriner);

                // 4) Ornek Uye (Hayvan Sahibi) hesabi
                var uyeKullanici = await KullaniciOlusturVeyaGetirAsync(
                    kullaniciYoneticisi,
                    "uye@vetklinik.com",
                    "Kerem Aksoy",
                    "0535 612 44 80",
                    "sau",
                    Roller.Uye);

                // 5) Ilk kurulum tohumlamasi
                if (!await db.Klinikler.AnyAsync())
                {
                    var klinik1 = new Klinik
                    {
                        Ad = "Yeşil Vadi Hayvan Sağlığı Merkezi",
                        Adres = "Esentepe Mah. Akademi Bulvarı No:26 Serdivan / Sakarya",
                        Telefon = "0264 274 15 15",
                        Eposta = "iletisim@yesilvadivet.com",
                        AcilisSaati = new TimeOnly(8, 30),
                        KapanisSaati = new TimeOnly(19, 30),
                        AktifMi = true
                    };

                    var klinik2 = new Klinik
                    {
                        Ad = "Marmara Kanatlı ve Egzotik Veteriner Polikliniği",
                        Adres = "Cumhuriyet Mah. Çark Cad. No:58 Adapazarı / Sakarya",
                        Telefon = "0264 281 30 30",
                        Eposta = "bilgi@marmaraegzotikvet.com",
                        AcilisSaati = new TimeOnly(9, 0),
                        KapanisSaati = new TimeOnly(18, 30),
                        AktifMi = true
                    };

                    var klinik3 = new Klinik
                    {
                        Ad = "Körfez Doğa Veteriner Kliniği",
                        Adres = "Yahya Kaptan Mah. Akasyalar Cad. No:14 İzmit / Kocaeli",
                        Telefon = "0262 325 48 48",
                        Eposta = "iletisim@korfezdogavet.com",
                        AcilisSaati = new TimeOnly(8, 30),
                        KapanisSaati = new TimeOnly(20, 0),
                        AktifMi = true
                    };

                    db.Klinikler.AddRange(klinik1, klinik2, klinik3);
                    await db.SaveChangesAsync();

                    var hizmetMuayene = new Hizmet
                    {
                        KlinikId = klinik1.Id,
                        Ad = "Kapsamlı Klinik Muayene",
                        Aciklama = "Genel fiziksel kontrol, ateş, kalp-solunum ve beslenme değerlendirmesi.",
                        SureDakika = 30,
                        Ucret = 650m
                    };
                    var hizmetAsi = new Hizmet
                    {
                        KlinikId = klinik1.Id,
                        Ad = "Koruyucu Aşı ve Parazit Uygulaması",
                        Aciklama = "Kedi ve köpekler için karma, kuduz veya iç-dış parazit koruma programı.",
                        SureDakika = 20,
                        Ucret = 850m
                    };
                    var hizmetDis = new Hizmet
                    {
                        KlinikId = klinik1.Id,
                        Ad = "Ultrasonik Ağız ve Diş Bakımı",
                        Aciklama = "Diş taşı temizliği, diş eti kontrolü ve hijyenik ağız bakımı.",
                        SureDakika = 45,
                        Ucret = 1800m
                    };
                    var hizmetKanatli = new Hizmet
                    {
                        KlinikId = klinik2.Id,
                        Ad = "Kanatlı ve Kuş Sağlığı Muayenesi",
                        Aciklama = "Papağan, muhabbet kuşu ve kanaryalar için tüy, gaga, solunum ve sindirim kontrolü.",
                        SureDakika = 30,
                        Ucret = 700m
                    };
                    var hizmetCerrahi = new Hizmet
                    {
                        KlinikId = klinik2.Id,
                        Ad = "Steril Cerrahi ve Kısırlaştırma",
                        Aciklama = "Solunum anestezisi ve hasta monitörizasyonu eşliğinde cerrahi operasyon.",
                        SureDakika = 90,
                        Ucret = 4600m
                    };
                    var hizmetCheckup = new Hizmet
                    {
                        KlinikId = klinik3.Id,
                        Ad = "Biyokimya Paneli ve Check-Up",
                        Aciklama = "Hemogram, organ fonksiyon testleri ve erken tanı taraması.",
                        SureDakika = 45,
                        Ucret = 1650m
                    };
                    var hizmetDerma = new Hizmet
                    {
                        KlinikId = klinik3.Id,
                        Ad = "Dermatoloji ve Tüy Sağlığı Analizi",
                        Aciklama = "Alerji testi, mikroskobik deri incelemesi ve tüy dökülmesi tedavisi.",
                        SureDakika = 35,
                        Ucret = 920m
                    };

                    db.Hizmetler.AddRange(
                        hizmetMuayene, hizmetAsi, hizmetDis,
                        hizmetKanatli, hizmetCerrahi,
                        hizmetCheckup, hizmetDerma);
                    await db.SaveChangesAsync();

                    var vet1 = new Veteriner
                    {
                        KlinikId = klinik1.Id,
                        KullaniciId = veterinerKullanici?.Id,
                        AdSoyad = "Vet. Hek. Sinan Karahan",
                        UzmanlikAlanlari = "Küçük Hayvan, Dahiliye, Koruyucu Hekimlik",
                        Biyografi = "Kedi ve köpek iç hastalıkları ile koruyucu aşı protokollerinde 9 yıllık klinik deneyim."
                    };

                    var vet2 = new Veteriner
                    {
                        KlinikId = klinik2.Id,
                        AdSoyad = "Vet. Hek. Defne Öztürk",
                        UzmanlikAlanlari = "Kanatlı Sağlığı, Egzotik Hayvan, Cerrahi",
                        Biyografi = "Kuş hastalıkları, tavşan/egzotik türler ve yumuşak doku cerrahisi uzmanı."
                    };

                    var vet3 = new Veteriner
                    {
                        KlinikId = klinik3.Id,
                        AdSoyad = "Vet. Hek. Burak Çetin",
                        UzmanlikAlanlari = "Dermatoloji, Check-Up, Laboratuvar",
                        Biyografi = "Deri hastalıkları, alerji yönetimi ve biyokimyasal tanı uygulamaları uzmanı."
                    };

                    db.Veterinerler.AddRange(vet1, vet2, vet3);
                    await db.SaveChangesAsync();

                    db.VeterinerHizmetleri.AddRange(
                        new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetMuayene.Id },
                        new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetAsi.Id },
                        new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetDis.Id },
                        new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = hizmetKanatli.Id },
                        new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = hizmetCerrahi.Id },
                        new VeterinerHizmet { VeterinerId = vet3.Id, HizmetId = hizmetCheckup.Id },
                        new VeterinerHizmet { VeterinerId = vet3.Id, HizmetId = hizmetDerma.Id });

                    foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday })
                    {
                        db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                        {
                            VeterinerId = vet1.Id,
                            Gun = gun,
                            BaslangicSaati = new TimeOnly(9, 0),
                            BitisSaati = new TimeOnly(18, 30)
                        });
                        db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                        {
                            VeterinerId = vet2.Id,
                            Gun = gun,
                            BaslangicSaati = new TimeOnly(9, 30),
                            BitisSaati = new TimeOnly(18, 0)
                        });
                    }

                    foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday })
                    {
                        db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                        {
                            VeterinerId = vet3.Id,
                            Gun = gun,
                            BaslangicSaati = new TimeOnly(9, 30),
                            BitisSaati = new TimeOnly(19, 0)
                        });
                    }

                    if (uyeKullanici is not null)
                    {
                        var tarcin = new EvcilHayvan
                        {
                            SahipId = uyeKullanici.Id,
                            Ad = "Tarçın",
                            Tur = "Kedi",
                            Irk = "Ankara Kedisi",
                            DogumTarihi = new DateOnly(2024, 4, 12),
                            Kilo = 3.70m
                        };
                        var limon = new EvcilHayvan
                        {
                            SahipId = uyeKullanici.Id,
                            Ad = "Limon",
                            Tur = "Kuş",
                            Irk = "Sultan Papağanı",
                            DogumTarihi = new DateOnly(2024, 9, 5),
                            Kilo = 0.11m
                        };
                        var badem = new EvcilHayvan
                        {
                            SahipId = uyeKullanici.Id,
                            Ad = "Badem",
                            Tur = "Köpek",
                            Irk = "Cavalier King Charles",
                            DogumTarihi = new DateOnly(2023, 8, 19),
                            Kilo = 6.40m
                        };

                        db.EvcilHayvanlar.AddRange(tarcin, limon, badem);
                        await db.SaveChangesAsync();

                        db.AsiKayitlari.AddRange(
                            new AsiKaydi
                            {
                                EvcilHayvanId = tarcin.Id,
                                VeterinerId = vet1.Id,
                                AsiAdi = "Karma Aşı (FVRCP)",
                                YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-11)),
                                SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(6)),
                                Notlar = "Yıllık rapel dozu yaklaşıyor."
                            },
                            new AsiKaydi
                            {
                                EvcilHayvanId = limon.Id,
                                VeterinerId = vet2.Id,
                                AsiAdi = "Kanatlı Polyoma & Parazit Koruma",
                                YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-5)),
                                SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(9)),
                                Notlar = "Tüy ve gaga gelişimi sağlıklı."
                            },
                            new AsiKaydi
                            {
                                EvcilHayvanId = badem.Id,
                                VeterinerId = vet1.Id,
                                AsiAdi = "Kuduz ve Bronşin Koruma",
                                YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-9)),
                                SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddMonths(3)),
                                Notlar = "Genel kondisyon çok iyi."
                            });
                    }

                    await db.SaveChangesAsync();
                }

                // 6) Mevcut veritabanindaki eski/benzer isimleri ozgun isimlere otomatik donustur
                await MevcutVerileriOzgunlestirAsync(db, veterinerKullanici, uyeKullanici);
            }
            catch (Exception ex)
            {
                gunlukcu.LogWarning(ex,
                    "Başlangıç verileri yüklenemedi. Önce 'Add-Migration' ve 'Update-Database' komutlarının çalıştırıldığından emin olun.");
            }
        }

        private static async Task MevcutVerileriOzgunlestirAsync(
            UygulamaDbContext db,
            Kullanici? veterinerKullanici,
            Kullanici? uyeKullanici)
        {
            var degisti = false;

            if (veterinerKullanici is not null && veterinerKullanici.AdSoyad == "Vet. Hek. Elif Kaya")
            {
                veterinerKullanici.AdSoyad = "Vet. Hek. Sinan Karahan";
                degisti = true;
            }

            if (uyeKullanici is not null && uyeKullanici.AdSoyad == "Ahmet Yılmaz")
            {
                uyeKullanici.AdSoyad = "Kerem Aksoy";
                degisti = true;
            }

            // Klinik adlarini ozgunlestir
            var klinikler = await db.Klinikler.ToListAsync();
            foreach (var k in klinikler)
            {
                if (k.Ad == "Pati Dostu Veteriner Kliniği")
                {
                    k.Ad = "Yeşil Vadi Hayvan Sağlığı Merkezi";
                    k.Adres = "Esentepe Mah. Akademi Bulvarı No:26 Serdivan / Sakarya";
                    degisti = true;
                }
                else if (k.Ad == "Sakarya Egzotik ve Cerrahi Veteriner Kliniği")
                {
                    k.Ad = "Marmara Kanatlı ve Egzotik Veteriner Polikliniği";
                    k.Adres = "Cumhuriyet Mah. Çark Cad. No:58 Adapazarı / Sakarya";
                    degisti = true;
                }
                else if (k.Ad == "PatiPark Kocaeli Veteriner Kliniği")
                {
                    k.Ad = "Körfez Doğa Veteriner Kliniği";
                    k.Adres = "Yahya Kaptan Mah. Akasyalar Cad. No:14 İzmit / Kocaeli";
                    degisti = true;
                }
            }

            // Hekim adlarini ozgunlestir
            var hekimler = await db.Veterinerler.ToListAsync();
            foreach (var v in hekimler)
            {
                if (v.AdSoyad == "Vet. Hek. Elif Kaya")
                {
                    v.AdSoyad = "Vet. Hek. Sinan Karahan";
                    v.UzmanlikAlanlari = "Küçük Hayvan, Dahiliye, Koruyucu Hekimlik";
                    degisti = true;
                }
                else if (v.AdSoyad == "Vet. Hek. Mehmet Demir")
                {
                    v.AdSoyad = "Vet. Hek. Defne Öztürk";
                    v.UzmanlikAlanlari = "Kanatlı Sağlığı, Egzotik Hayvan, Cerrahi";
                    v.Biyografi = "Kuş hastalıkları, tavşan/egzotik türler ve yumuşak doku cerrahisi uzmanı.";
                    degisti = true;
                }
                else if (v.AdSoyad == "Vet. Hek. Canan Yıldız")
                {
                    v.AdSoyad = "Vet. Hek. Burak Çetin";
                    v.UzmanlikAlanlari = "Dermatoloji, Check-Up, Laboratuvar";
                    degisti = true;
                }
            }

            // Hayvan adlarini ozgunlestir ve Kus (Sultan Papagani) ekle/donustur
            var hayvanlar = await db.EvcilHayvanlar.Include(h => h.AsiKayitlari).ToListAsync();
            foreach (var h in hayvanlar)
            {
                if (h.Ad == "Pamuk")
                {
                    h.Ad = "Tarçın";
                    h.Tur = "Kedi";
                    h.Irk = "Ankara Kedisi";
                    h.Kilo = 3.70m;
                    degisti = true;
                }
                else if (h.Ad == "Duman")
                {
                    h.Ad = "Limon";
                    h.Tur = "Kuş";
                    h.Irk = "Sultan Papağanı";
                    h.Kilo = 0.11m;
                    foreach (var asi in h.AsiKayitlari)
                    {
                        asi.AsiAdi = "Kanatlı Polyoma & Parazit Koruma";
                        asi.Notlar = "Tüy ve gaga kontrolü sağlıklı, koruyucu doz yaklaşıyor.";
                    }
                    degisti = true;
                }
                else if (h.Ad == "Karabaş")
                {
                    h.Ad = "Badem";
                    h.Tur = "Köpek";
                    h.Irk = "Cavalier King Charles";
                    h.Kilo = 6.40m;
                    degisti = true;
                }
            }

            if (degisti)
            {
                await db.SaveChangesAsync();
            }

            // Eger uye hesabinda hic Kus yoksa Limon (Sultan Papagani) ekle
            if (uyeKullanici is not null &&
                !await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uyeKullanici.Id && h.Tur == "Kuş"))
            {
                var egzotikHekim = await db.Veterinerler.FirstOrDefaultAsync();
                var limon = new EvcilHayvan
                {
                    SahipId = uyeKullanici.Id,
                    Ad = "Limon",
                    Tur = "Kuş",
                    Irk = "Sultan Papağanı",
                    DogumTarihi = new DateOnly(2024, 9, 5),
                    Kilo = 0.11m
                };
                db.EvcilHayvanlar.Add(limon);
                await db.SaveChangesAsync();

                db.AsiKayitlari.Add(new AsiKaydi
                {
                    EvcilHayvanId = limon.Id,
                    VeterinerId = egzotikHekim?.Id,
                    AsiAdi = "Kanatlı Polyoma & Parazit Koruma",
                    YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-5)),
                    SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(9)),
                    Notlar = "Tüy ve gaga gelişimi sağlıklı."
                });
                await db.SaveChangesAsync();
            }

            // Ayrica Tavsan (Findik) yoksa onu da ekle ki turler daha zengin gorunsun
            if (uyeKullanici is not null &&
                !await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uyeKullanici.Id && h.Ad == "Fındık"))
            {
                var findik = new EvcilHayvan
                {
                    SahipId = uyeKullanici.Id,
                    Ad = "Fındık",
                    Tur = "Tavşan",
                    Irk = "Hollanda Lop",
                    DogumTarihi = new DateOnly(2025, 2, 10),
                    Kilo = 1.65m
                };
                db.EvcilHayvanlar.Add(findik);
                await db.SaveChangesAsync();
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
