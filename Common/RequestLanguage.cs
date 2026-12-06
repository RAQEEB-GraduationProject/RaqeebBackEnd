namespace RAQEEB.Common
{
    // "ar" or "en". Order: ?lang= query, then the Accept-Language header, then "en".
    public static class RequestLanguage
    {
        public static string Resolve(HttpContext? context)
        {
            if (context == null)
            {
                return "en";
            }

            var query = context.Request.Query["lang"].ToString();

            if (!string.IsNullOrWhiteSpace(query))
            {
                return IsArabic(query) ? "ar" : "en";
            }

            var header = context.Request.Headers.AcceptLanguage.ToString();

            return IsArabic(header) ? "ar" : "en";
        }

        private static bool IsArabic(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   value.TrimStart().StartsWith("ar", StringComparison.OrdinalIgnoreCase);
        }
    }
}
