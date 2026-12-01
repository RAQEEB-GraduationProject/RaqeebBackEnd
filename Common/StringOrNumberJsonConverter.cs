using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RAQEEB.Common
{
    // Lets a string property accept a JSON string OR a JSON number:
    //   "value": "eat_less"   -> "eat_less"
    //   "value": "5"          -> "5"
    //   "value": 5            -> "5"
    // Used for check-in answers, so the mobile app can send number answers either way
    // instead of getting a confusing "could not convert" error.
    public class StringOrNumberJsonConverter : JsonConverter<string>
    {
        public override string? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.String:
                    return reader.GetString();

                case JsonTokenType.Number:
                    return reader.TryGetInt64(out var whole)
                        ? whole.ToString(CultureInfo.InvariantCulture)
                        : Encoding.UTF8.GetString(reader.ValueSpan); // e.g. "5.5" - rejected later as not a whole number

                case JsonTokenType.Null:
                    return null;

                default:
                    throw new JsonException("The value must be a text or a number.");
            }
        }

        public override void Write(
            Utf8JsonWriter writer,
            string value,
            JsonSerializerOptions options)
        {
            writer.WriteStringValue(value);
        }
    }
}
