using System.Globalization;
using System.IO.Compression;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using BloodshedMenu.Controls;
using Laniakea;

namespace BloodshedMenu;

/// <summary>
/// A share code for the Codex: every shared setting (switches, sliders, binds, colours) packed into one line
/// like "BLOOD1:…" for the clipboard. Buttons, live values and the Look chapter's personal choices stay out.
/// </summary>
public static class ConfigCode
{
    private const string Prefix = "BLOOD1:";

    private static readonly FieldInfo[] Fields = typeof(Settings)
        .GetFields(BindingFlags.Public | BindingFlags.Instance)
        .Where(f => !f.IsInitOnly
                    && f.GetCustomAttribute<BloodButtonAttribute>() is null
                    && f.GetCustomAttribute<NotSharedAttribute>() is null
                    && f.GetCustomAttribute<PersonalAttribute>() is null
                    && f.FieldType != typeof(string))
        .ToArray();

    public static string Export(Settings settings)
    {
        var values = new SortedDictionary<string, string>();
        foreach (var field in Fields)
        {
            var value = field.GetValue(settings);
            // Offerings: only the amount, so the code doesn't change with every press of a give button.
            if (value is Vector2 gift && IsGift(field)) value = gift.X;
            if (Write(value) is { } text) values[field.Name] = text;
        }

        var json = JsonSerializer.SerializeToUtf8Bytes(values);
        using var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.SmallestSize)) deflate.Write(json);
        return Prefix + Convert.ToBase64String(packed.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>Reads a code; null and a reason when it isn't one.</summary>
    public static Dictionary<string, string>? Read(string? text, out string problem)
    {
        problem = "";
        text = text?.Trim();
        if (string.IsNullOrEmpty(text) || !text.StartsWith(Prefix, StringComparison.Ordinal))
        {
            problem = Lang.Pick("In der Zwischenablage ist kein Codex-Code.", "There is no Codex code on the clipboard.");
            return null;
        }

        try
        {
            var body = text[Prefix.Length..].Replace('-', '+').Replace('_', '/');
            body = body.PadRight(body.Length + (4 - body.Length % 4) % 4, '=');
            using var deflate = new DeflateStream(new MemoryStream(Convert.FromBase64String(body)), CompressionMode.Decompress);
            using var json = new MemoryStream();
            deflate.CopyTo(json);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json.ToArray()) ?? [];
        }
        catch (Exception error) when (error is FormatException or InvalidDataException or JsonException)
        {
            problem = Lang.Pick("Der Code ist beschädigt.", "The code is damaged.");
            return null;
        }
    }

    /// <summary>Puts the code's values into <paramref name="settings"/>; returns how many were taken.</summary>
    public static int Apply(Settings settings, Dictionary<string, string> values)
    {
        var taken = 0;
        foreach (var field in Fields)
        {
            if (!values.TryGetValue(field.Name, out var text)) continue;
            object? value;
            if (IsGift(field))
            {
                // Offerings: take the amount (also from older "amount,presses" codes), never the press count:
                // that would give them on arrival.
                if (Parse(typeof(float), text.Split(',')[0]) is not float amount) continue;
                value = new Vector2(amount, ((Vector2)field.GetValue(settings)!).Y);
            }
            else if (Parse(field.FieldType, text) is not { } parsed) continue;
            else value = parsed;
            field.SetValue(settings, value);
            taken++;
        }
        return taken;
    }


    private static bool IsGift(FieldInfo field) => field.GetCustomAttribute<GiftRowAttribute>() is not null;

    private static string? Write(object? value) => value switch
    {
        bool b => b ? "1" : "0",
        int i => i.ToString(CultureInfo.InvariantCulture),
        float f => f.ToString("R", CultureInfo.InvariantCulture),
        Enum e => e.ToString(),
        Vector2 v => string.Join(",", new[] { v.X, v.Y }.Select(x => x.ToString("R", CultureInfo.InvariantCulture))),
        Vector4 v => string.Join(",", new[] { v.X, v.Y, v.Z, v.W }.Select(x => x.ToString("R", CultureInfo.InvariantCulture))),
        Bind bind => $"{bind.Key}:{bind.Mode}",
        _ => null,
    };

    private static object? Parse(Type type, string text)
    {
        if (type == typeof(bool)) return text == "1";
        if (type == typeof(int)) return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : null;
        if (type == typeof(float)) return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : null;
        if (type.IsEnum) return Enum.TryParse(type, text, out var e) && Enum.IsDefined(type, e!) ? e : null;
        if (type == typeof(Vector2))
        {
            var parts = text.Split(',');
            return parts.Length == 2
                   && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
                   && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y)
                ? new Vector2(x, y)
                : null;
        }
        if (type == typeof(Vector4))
        {
            var parts = text.Split(',');
            if (parts.Length != 4) return null;
            var n = new float[4];
            for (var k = 0; k < 4; k++)
                if (!float.TryParse(parts[k], NumberStyles.Float, CultureInfo.InvariantCulture, out n[k])) return null;
            return new Vector4(n[0], n[1], n[2], n[3]);
        }
        if (type == typeof(Bind))
        {
            var parts = text.Split(':');
            return parts.Length == 2 && Enum.TryParse<Key>(parts[0], out var key) && Enum.TryParse<BindMode>(parts[1], out var mode)
                ? new Bind(key, mode)
                : null;
        }
        return null;
    }
}

/// <summary>
/// Kept out of the Codex's share codes, but still sent to the game (Laniakea's own [NotShared] also keeps a
/// setting off the bridge). The language is one: the plugin words its notices in it.
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public sealed class PersonalAttribute : Attribute;
