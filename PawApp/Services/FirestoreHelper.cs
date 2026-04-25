using System.Text.Json;

namespace PawApp.Services;

/// <summary>
/// Helpers for converting between C# objects and Firestore REST API JSON format.
/// Firestore wraps every value in a typed object e.g. {"stringValue":"foo"} or {"integerValue":"4"}.
/// </summary>
public static class FirestoreHelper
{
    // ── Serialise a flat Dictionary<string,object?> → Firestore "fields" node ──

    public static JsonElement ToFirestoreFields(Dictionary<string, object?> data)
    {
        var fields = new Dictionary<string, object>();
        foreach (var kv in data)
        {
            fields[kv.Key] = WrapValue(kv.Value);
        }
        var json = JsonSerializer.Serialize(new { fields });
        return JsonDocument.Parse(json).RootElement;
    }

    private static object WrapValue(object? value) => value switch
    {
        null               => new { nullValue  = "NULL_VALUE" },
        string s           => new { stringValue  = s },
        bool b             => new { booleanValue = b },
        int i              => new { integerValue  = i.ToString() },
        long l             => new { integerValue  = l.ToString() },
        double d           => new { doubleValue   = d },
        decimal dec        => new { doubleValue   = (double)dec },
        DateTime dt        => new { timestampValue = dt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ") },
        _                  => new { stringValue  = value.ToString() }
    };

    // ── Read a single field value from a Firestore document ──

    public static string? GetString(JsonElement fields, string key)
    {
        if (fields.TryGetProperty(key, out var f))
        {
            if (f.TryGetProperty("stringValue", out var v)) return v.GetString();
        }
        return null;
    }

    public static int GetInt(JsonElement fields, string key)
    {
        if (fields.TryGetProperty(key, out var f))
        {
            System.Diagnostics.Debug.WriteLine($"[FIRESTORE DEBUG] Field '{key}' exists, properties: {string.Join(", ", f.EnumerateObject().Select(p => p.Name))}");
            if (f.TryGetProperty("integerValue", out var v))
            {
                var strVal = v.GetString();
                System.Diagnostics.Debug.WriteLine($"[FIRESTORE DEBUG] Field '{key}' integerValue='{strVal}'");
                return int.TryParse(strVal, out var i) ? i : 0;
            }
            // Try doubleValue as fallback (Firestore sometimes stores ints as doubles)
            if (f.TryGetProperty("doubleValue", out var dv))
            {
                var dblVal = dv.GetDouble();
                System.Diagnostics.Debug.WriteLine($"[FIRESTORE DEBUG] Field '{key}' doubleValue='{dblVal}'");
                return (int)dblVal;
            }
        }
        else
        {
            System.Diagnostics.Debug.WriteLine($"[FIRESTORE DEBUG] Field '{key}' NOT FOUND in document");
        }
        return 0;
    }

    public static bool GetBool(JsonElement fields, string key)
    {
        if (fields.TryGetProperty(key, out var f))
        {
            if (f.TryGetProperty("booleanValue", out var v))
                return v.GetBoolean();
        }
        return false;
    }

    public static decimal GetDecimal(JsonElement fields, string key)
    {
        if (fields.TryGetProperty(key, out var f))
        {
            if (f.TryGetProperty("doubleValue", out var v))
                return (decimal)v.GetDouble();
            if (f.TryGetProperty("integerValue", out var vi))
                return decimal.TryParse(vi.GetString(), out var d) ? d : 0;
        }
        return 0;
    }

    public static DateTime GetDateTime(JsonElement fields, string key)
    {
        return GetDateTimeNullable(fields, key) ?? DateTime.Today;
    }

    public static DateTime? GetDateTimeNullable(JsonElement fields, string key)
    {
        if (fields.TryGetProperty(key, out var f))
        {
            if (f.TryGetProperty("timestampValue", out var v))
            {
                var timestampStr = v.GetString();
                System.Diagnostics.Debug.WriteLine($"[TIMESTAMP DEBUG] {key} raw value: '{timestampStr}'");
                if (!string.IsNullOrEmpty(timestampStr))
                {
                    // Parse using DateTimeOffset to properly handle UTC
                    if (DateTimeOffset.TryParse(timestampStr, out var dto))
                    {
                        var utcResult = dto.UtcDateTime;
                        System.Diagnostics.Debug.WriteLine($"[TIMESTAMP DEBUG] {key} parsed as UTC: {utcResult}");
                        return utcResult;
                    }
                }
            }
        }
        return null;
    }

    /// <summary>Extracts the document ID from a Firestore "name" path.</summary>
    public static string IdFromName(string name)
    {
        var parts = name.Split('/');
        return parts.Last();
    }
}
