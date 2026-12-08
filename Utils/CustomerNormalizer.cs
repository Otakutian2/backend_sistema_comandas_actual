using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace proyecto_backend.Utils
{
    // Normalización de datos de cliente para guardar y para comparar coincidencias.
    // Comparación: sin distinguir mayúsculas/minúsculas, espacios de más ni tildes.
    public static class CustomerNormalizer
    {
        private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

        // Texto para guardar: sin espacios al inicio/fin y sin espacios internos repetidos. Vacío => null.
        public static string? Clean(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Spaces.Replace(value.Trim(), " ");
        }

        // Clave de comparación de nombres: "  José   PÉREZ " => "jose perez".
        public static string NameKey(string? value)
        {
            var cleaned = Clean(value);
            if (cleaned == null) return string.Empty;
            var decomposed = cleaned.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }

        // Nombres parecidos (sobre claves de NameKey): todas las palabras del nombre más corto
        // aparecen en el otro, iguales, como prefijo (>= 3 letras) o con un error de tipeo
        // (palabras de >= 4 letras que empiezan igual). Ej.: "gary" ~ "gary morales", "gary mora" ~ "gary morales",
        // "garry" ~ "gary".
        public static bool IsSimilarName(string keyA, string keyB)
        {
            if (keyA.Length == 0 || keyB.Length == 0) return false;
            if (keyA == keyB) return true;

            var a = keyA.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var b = keyB.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var (shorter, longer) = a.Length <= b.Length ? (a, b) : (b, a);

            var used = new bool[longer.Length];
            foreach (var word in shorter)
            {
                int idx = -1;
                for (int i = 0; i < longer.Length && idx < 0; i++)
                    if (!used[i] && WordsMatch(word, longer[i])) idx = i;
                if (idx < 0) return false;
                used[idx] = true;
            }
            return true;
        }

        private static bool WordsMatch(string x, string y)
        {
            if (x == y) return true;
            var (s, l) = x.Length <= y.Length ? (x, y) : (y, x);
            if (s.Length >= 3 && l.StartsWith(s, StringComparison.Ordinal)) return true;
            // Error de tipeo: misma primera letra (evita "gary" ~ "mary") y una sola diferencia.
            return s.Length >= 4 && x[0] == y[0] && Math.Abs(x.Length - y.Length) <= 1 && EditDistanceAtMostOne(x, y);
        }

        private static bool EditDistanceAtMostOne(string x, string y)
        {
            if (x.Length > y.Length) (x, y) = (y, x);
            int i = 0, j = 0, edits = 0;
            while (i < x.Length && j < y.Length)
            {
                if (x[i] == y[j]) { i++; j++; continue; }
                if (++edits > 1) return false;
                if (x.Length == y.Length) i++;   // sustitución
                j++;                              // inserción en y
            }
            return edits + (y.Length - j) + (x.Length - i) <= 1;
        }

        // Documento: sin espacios, en mayúsculas.
        public static string DocumentKey(string? value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : Spaces.Replace(value, "").ToUpperInvariant();

        // Teléfono: solo dígitos ("987 654-321" => "987654321").
        public static string PhoneKey(string? value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : new string(value.Where(char.IsDigit).ToArray());

        // Email: sin espacios, en minúsculas.
        public static string EmailKey(string? value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();
    }
}
