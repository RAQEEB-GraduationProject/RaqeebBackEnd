namespace RAQEEB.Common
{
    // "Khalid Al-Mansoor" (Doctor)  -> "Dr. Khalid A."  /  "د. Khalid A."
    // "Sarah Nabil"      (Nurse)    -> "Sarah N."
    public static class NameFormatter
    {
        private static readonly string[] TitlePrefixes =
        {
            "dr.", "dr ", "د.", "دكتور ", "الدكتور "
        };

        public static string ShortName(
            string? fullName,
            string? userName,
            bool isDoctor,
            string language)
        {
            var name = string.IsNullOrWhiteSpace(fullName)
                ? (userName ?? string.Empty).Trim()
                : fullName.Trim();

            // The stored name may already start with a title ("Dr. Demo Doctor").
            foreach (var prefix in TitlePrefixes)
            {
                if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    name = name[prefix.Length..].Trim();
                }
            }

            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var shortName = parts.Length >= 2
                ? $"{parts[0]} {char.ToUpperInvariant(parts[^1][0])}."
                : name;

            if (!isDoctor || string.IsNullOrEmpty(shortName))
            {
                return shortName;
            }

            return language == "ar" ? $"د. {shortName}" : $"Dr. {shortName}";
        }
    }
}
