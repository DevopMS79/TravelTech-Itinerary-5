using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace TravelTech.Core.Converters
{
    // Handles nullable DateTime values and tolerates empty strings or multiple formats
    public class NullableDateTimeConverter : JsonConverter<DateTime?>
    {
        private static readonly string[] Formats = new[] { "o", "yyyy-MM-ddTHH:mm:ss.FFFFFFFK", "yyyy-MM-dd", "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-ddTHH:mm:ssZ" };

        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;

            if (reader.TokenType == JsonTokenType.String)
            {
                var s = reader.GetString();
                if (string.IsNullOrWhiteSpace(s))
                    return null;

                if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
                    return dt;

                if (DateTime.TryParseExact(s, Formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt))
                    return dt;

                // handle /Date(1234567890000)/ (also tolerates optional +/-offset)
                var msMatch = Regex.Match(s, @"^/Date\((\-?\d+)(?:[+-]\d+)?\)/$");
                if (msMatch.Success && long.TryParse(msMatch.Groups[1].Value, out var ms))
                {
                    try { return DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime; } catch { }
                }

                if (long.TryParse(s, out var l))
                {
                    try { return DateTimeOffset.FromUnixTimeMilliseconds(l).DateTime; } catch { }
                }

                throw new JsonException($"Unable to parse DateTime from '{s}'");
            }

            if (reader.TokenType == JsonTokenType.Number)
            {
                if (reader.TryGetInt64(out var l))
                {
                    try { return DateTimeOffset.FromUnixTimeMilliseconds(l).DateTime; } catch { }
                }
            }

            throw new JsonException($"Unexpected token parsing date. Token: {reader.TokenType}");
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (value.HasValue)
                writer.WriteStringValue(value.Value.ToString("o", CultureInfo.InvariantCulture));
            else
                writer.WriteNullValue();
        }
    }

    // Handles non-nullable DateTime fields similarly; returns default(DateTime) when input is empty/null
    public class DateTimeConverter : JsonConverter<DateTime>
    {
        private readonly NullableDateTimeConverter _inner = new();

        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var nullable = _inner.Read(ref reader, typeof(DateTime?), options);
            return nullable ?? default;
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString("o", CultureInfo.InvariantCulture));
        }
    }
}
