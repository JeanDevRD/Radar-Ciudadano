using System.Net;
using System.Text.RegularExpressions;

namespace RadarCiudadano.Infrastructure.Shared.Services.Ingestion
{
    internal static class HtmlText
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);   // evita ReDoS con HTML hostil

        // HTML -> texto plano. No es un sanitizador: el resultado se muestra siempre codificado.
        public static string ToPlain(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }

            var text = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", " ",
                RegexOptions.IgnoreCase | RegexOptions.Singleline, Timeout);
            text = Regex.Replace(text, @"<\s*br\s*/?>|</\s*(p|div|li|tr|h[1-6])\s*>", "\n",
                RegexOptions.IgnoreCase, Timeout);
            text = Regex.Replace(text, "<[^>]+>", " ", RegexOptions.None, Timeout);
            text = WebUtility.HtmlDecode(text);
            text = Regex.Replace(text, @"[ \t\u00A0]+", " ", RegexOptions.None, Timeout);
            text = Regex.Replace(text, @"\s*\n\s*", "\n", RegexOptions.None, Timeout);

            return text.Trim();
        }
    }
}
