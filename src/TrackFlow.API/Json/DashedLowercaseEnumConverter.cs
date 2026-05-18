using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace TrackFlow.API.Json;

public sealed class DashedLowercaseEnumConverter<T> : JsonConverter<T> where T : struct, Enum
{
    private static readonly Dictionary<T, string> WriteCache = BuildWriteCache();
    private static readonly Dictionary<string, T> ReadCache = BuildReadCache();

    [SuppressMessage("Globalization", "CA1308", Justification = "Wire format is always lowercase ASCII; no locale-sensitive comparison")]
    private static Dictionary<T, string> BuildWriteCache()
    {
        var cache = new Dictionary<T, string>();
        foreach (T value in Enum.GetValues<T>())
        {
            var name = Enum.GetName(value)!;
            cache[value] = Regex.Replace(name, "([a-z])([A-Z])", "$1-$2").ToLowerInvariant();
        }
        return cache;
    }

    private static Dictionary<string, T> BuildReadCache()
    {
        var cache = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
        foreach (var (enumValue, wireForm) in BuildWriteCache())
        {
            var name = Enum.GetName(enumValue)!;
            cache[wireForm] = enumValue;       // "on-hold"
            cache[name] = enumValue;            // "OnHold"
        }
        return cache;
    }

    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        if (value is not null)
        {
            if (ReadCache.TryGetValue(value, out var result))
                return result;
            var normalized = value.Replace("-", string.Empty, StringComparison.Ordinal)
                                  .Replace("_", string.Empty, StringComparison.Ordinal);
            if (ReadCache.TryGetValue(normalized, out result))
                return result;
        }
        throw new JsonException($"Invalid {typeof(T).Name} value: '{value}'");
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(WriteCache[value]);
    }
}
