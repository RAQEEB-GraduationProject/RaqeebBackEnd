namespace RAQEEB.Common
{
    // Allowed values for a caregiver's relationship to the patient.
    // A fixed list (not free text) so the apps can show a dropdown and translate each value
    // (e.g. "Daughter" → "ابنة") – free text would arrive in any spelling / language.
    public static class CaregiverRelationships
    {
        public static readonly string[] All =
        {
            "Spouse", "Son", "Daughter", "Mother", "Father", "Sibling", "Relative", "Friend", "Other"
        };

        // Used by [RegularExpression] on the DTOs (case-insensitive).
        public const string Pattern = @"^(?i)(Spouse|Son|Daughter|Mother|Father|Sibling|Relative|Friend|Other)$";

        // "daughter" → "Daughter"; null / blank → null.
        public static string? Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();

            return All.FirstOrDefault(r => string.Equals(r, trimmed, StringComparison.OrdinalIgnoreCase));
        }
    }
}
