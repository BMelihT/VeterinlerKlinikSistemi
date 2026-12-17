namespace VeterinlerKlinikSistemi.Models.Sabitler
{
    public static class KonumYardimcisi
    {
        /// <summary>
        /// Klinik adresinden şehir adını çıkarır (ör. "... Serdivan / Sakarya" -> "Sakarya").
        /// </summary>
        public static string SehirCikar(string? adres)
        {
            if (string.IsNullOrWhiteSpace(adres))
            {
                return "Diğer";
            }

            // "İlçe / Şehir" formatı varsa '/' sonrasını al
            var bolumler = adres.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (bolumler.Length >= 2)
            {
                var aday = bolumler[^1].Trim(' ', '.', ',', '-');
                var kelimeler = aday.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (kelimeler.Length > 0)
                {
                    return BasHarfBuyut(kelimeler[0]);
                }
            }

            // Bilinen şehir adlarını adreste ara
            string[] bilinenSehirler =
            {
                "Sakarya", "Kocaeli", "İstanbul", "Istanbul", "Ankara",
                "İzmir", "Izmir", "Bursa", "Eskişehir", "Antalya", "Düzce", "Bolu"
            };

            foreach (var sehir in bilinenSehirler)
            {
                if (adres.Contains(sehir, StringComparison.OrdinalIgnoreCase))
                {
                    return sehir switch
                    {
                        "Istanbul" => "İstanbul",
                        "Izmir" => "İzmir",
                        _ => sehir
                    };
                }
            }

            return "Sakarya";
        }

        public static bool SehirEslesiyorMu(string? adres, string? seciliSehir)
        {
            if (string.IsNullOrWhiteSpace(seciliSehir))
            {
                return true;
            }

            var aranan = seciliSehir.Trim();
            var cikarilan = SehirCikar(adres);

            return string.Equals(cikarilan, aranan, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(adres) && adres.Contains(aranan, StringComparison.OrdinalIgnoreCase));
        }

        private static string BasHarfBuyut(string metin)
        {
            if (string.IsNullOrWhiteSpace(metin))
            {
                return metin;
            }

            var tr = new System.Globalization.CultureInfo("tr-TR");
            var kucuk = metin.ToLower(tr);
            return char.ToUpper(kucuk[0], tr) + kucuk[1..];
        }
    }
}

