using Microsoft.AspNetCore.Html;

namespace VeterinlerKlinikSistemi.Models.Sabitler
{
    public static class HayvanIkonYardimcisi
    {
        public static readonly string[] StandartTurler =
        {
            "Kedi",
            "Köpek",
            "Kuş",
            "Tavşan",
            "Hamster",
            "Kaplumbağa"
        };

        /// <summary>
        /// Hayvan türüne göre tek renk (currentColor), sade vektörel kafa silüeti döndürür.
        /// </summary>
        public static IHtmlContent BasIkonu(string? tur, int boyut = 18, string ekSinif = "")
        {
            var t = (tur ?? string.Empty).Trim().ToLowerInvariant();
            var sinif = string.IsNullOrWhiteSpace(ekSinif) ? "hayvan-kafa-ikonu" : $"hayvan-kafa-ikonu {ekSinif}";

            string icerik;

            if (t.Contains("kedi") || t.Contains("cat"))
            {
                // Sade vektorel kedi kafasi: sivri kulaklar, yuvarlak yuz, minik burun ve biyik cizgileri
                icerik =
                    "<path d=\"M4.5 10.5L5.2 3.8L9.6 7.3C10.4 7.1 11.2 7 12 7C12.8 7 13.6 7.1 14.4 7.3L18.8 3.8L19.5 10.5C20.1 11.6 20.4 12.8 20.4 14.1C20.4 18.2 16.7 21 12 21C7.3 21 3.6 18.2 3.6 14.1C3.6 12.8 3.9 11.6 4.5 10.5Z\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linejoin=\"round\"/>" +
                    "<circle cx=\"9.2\" cy=\"13.2\" r=\"1.1\" fill=\"currentColor\"/>" +
                    "<circle cx=\"14.8\" cy=\"13.2\" r=\"1.1\" fill=\"currentColor\"/>" +
                    "<polygon points=\"12,15.8 10.9,14.6 13.1,14.6\" fill=\"currentColor\"/>" +
                    "<path d=\"M6.2 15.2H2.5M6.4 16.8H3M17.8 15.2H21.5M17.6 16.8H21\" stroke=\"currentColor\" stroke-width=\"1.4\" stroke-linecap=\"round\"/>";
            }
            else if (t.Contains("köpek") || t.Contains("kopek") || t.Contains("dog"))
            {
                // Sade vektorel kopek kafasi: dusuk kulaklar, yuvarlak kafa ve burun
                icerik =
                    "<path d=\"M7 8.2C4.6 8.2 3 10.3 3 13.4C3 15.5 4.1 17 5.6 16.6L6.6 12.5\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
                    "<path d=\"M17 8.2C19.4 8.2 21 10.3 21 13.4C21 15.5 19.9 17 18.4 16.6L17.4 12.5\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
                    "<path d=\"M6.4 11.5C6.4 7.9 8.8 5.5 12 5.5C15.2 5.5 17.6 7.9 17.6 11.5V14.2C17.6 17.8 15.2 20.2 12 20.2C8.8 20.2 6.4 17.8 6.4 14.2V11.5Z\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\"/>" +
                    "<circle cx=\"9.6\" cy=\"11.8\" r=\"1.1\" fill=\"currentColor\"/>" +
                    "<circle cx=\"14.4\" cy=\"11.8\" r=\"1.1\" fill=\"currentColor\"/>" +
                    "<ellipse cx=\"12\" cy=\"15\" rx=\"1.8\" ry=\"1.3\" fill=\"currentColor\"/>" +
                    "<path d=\"M12 16.3V17.7M10.5 17.8C11 18.3 13 18.3 13.5 17.8\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\"/>";
            }
            else if (t.Contains("kuş") || t.Contains("kus") || t.Contains("papağan") || t.Contains("papagan") || t.Contains("muhabbet"))
            {
                // Sade vektorel kus kafasi ve gagasi
                icerik =
                    "<path d=\"M11.5 5.2C7.4 5.2 4.5 8.3 4.5 12.6V19.2H15.2C17.2 19.2 18.4 17.7 18.4 15.5V12.8C18.4 8.4 15.5 5.2 11.5 5.2Z\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linejoin=\"round\"/>" +
                    "<path d=\"M18.3 11.2L22 12.8L18.3 14.6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linejoin=\"round\"/>" +
                    "<circle cx=\"13.2\" cy=\"10.8\" r=\"1.2\" fill=\"currentColor\"/>" +
                    "<path d=\"M9.2 5.4L7.6 3.2M11.5 5.2L10.8 2.8\" stroke=\"currentColor\" stroke-width=\"1.6\" stroke-linecap=\"round\"/>";
            }
            else if (t.Contains("tavşan") || t.Contains("tavsan"))
            {
                // Sade vektorel tavsan kafasi: uzun dik kulaklar
                icerik =
                    "<path d=\"M9.2 10.6L7.6 4.4C7.3 3.1 8.8 2.2 9.8 3.2L11.4 9.8\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
                    "<path d=\"M14.8 10.6L16.4 4.4C16.7 3.1 15.2 2.2 14.2 3.2L12.6 9.8\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
                    "<ellipse cx=\"12\" cy=\"15.2\" rx=\"5.8\" ry=\"5\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\"/>" +
                    "<circle cx=\"9.8\" cy=\"14.4\" r=\"1\" fill=\"currentColor\"/>" +
                    "<circle cx=\"14.2\" cy=\"14.4\" r=\"1\" fill=\"currentColor\"/>" +
                    "<circle cx=\"12\" cy=\"16.6\" r=\"0.9\" fill=\"currentColor\"/>";
            }
            else if (t.Contains("hamster") || t.Contains("fare") || t.Contains("ginepig"))
            {
                // Sade vektorel kemirgen kafasi: yuvarlak kulaklar
                icerik =
                    "<circle cx=\"6.2\" cy=\"7.4\" r=\"2.6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\"/>" +
                    "<circle cx=\"17.8\" cy=\"7.4\" r=\"2.6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\"/>" +
                    "<ellipse cx=\"12\" cy=\"14.2\" rx=\"6.5\" ry=\"5.6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\"/>" +
                    "<circle cx=\"9.6\" cy=\"13.2\" r=\"1.05\" fill=\"currentColor\"/>" +
                    "<circle cx=\"14.4\" cy=\"13.2\" r=\"1.05\" fill=\"currentColor\"/>" +
                    "<circle cx=\"12\" cy=\"15.6\" r=\"1\" fill=\"currentColor\"/>";
            }
            else if (t.Contains("kaplumbağa") || t.Contains("kaplumbaga") || t.Contains("sürüngen") || t.Contains("iguana"))
            {
                // Sade vektorel kaplumbaga / egzotik silueti
                icerik =
                    "<path d=\"M4 15.5C4 10.8 7.4 7.5 12 7.5C16.6 7.5 20 10.8 20 15.5H4Z\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linejoin=\"round\"/>" +
                    "<circle cx=\"20.2\" cy=\"13.6\" r=\"1.9\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.7\"/>" +
                    "<path d=\"M6.8 15.5V18.2M16.8 15.5V18.2\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linecap=\"round\"/>";
            }
            else
            {
                // Genel sade pati ikonu
                icerik =
                    "<circle cx=\"7.5\" cy=\"8.2\" r=\"1.9\" fill=\"currentColor\"/>" +
                    "<circle cx=\"12\" cy=\"6.2\" r=\"2\" fill=\"currentColor\"/>" +
                    "<circle cx=\"16.5\" cy=\"8.2\" r=\"1.9\" fill=\"currentColor\"/>" +
                    "<path d=\"M12 11.2c-2.8 0-5 2.1-5 4.6 0 1.7 1.3 3 3 3 .9 0 1.4-.3 2-.3s1.1.3 2 .3c1.7 0 3-1.3 3-3 0-2.5-2.2-4.6-5-4.6z\" fill=\"currentColor\"/>";
            }

            return new HtmlString(
                $"<svg class=\"{sinif}\" width=\"{boyut}\" height=\"{boyut}\" viewBox=\"0 0 24 24\" aria-hidden=\"true\">{icerik}</svg>");
        }
    }
}

