using N3O.Umbraco.Attributes;
using Newtonsoft.Json;
using System;
using System.Globalization;

namespace N3O.Umbraco.Cloud.Platforms.Json;

[NoRegisterAll]
public class JavaScriptNumberJsonConverter : JsonConverter {
    public override bool CanRead => false;

    public override bool CanConvert(Type objectType) {
        var type = Nullable.GetUnderlyingType(objectType) ?? objectType;

        return type == typeof(decimal) || type == typeof(double);
    }

    public override object ReadJson(JsonReader reader,
                                    Type objectType,
                                    object existingValue,
                                    JsonSerializer serializer) {
        throw new NotSupportedException();
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
        var number = value is decimal d
                         ? double.Parse(d.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
                         : (double) value;

        writer.WriteRawValue(Format(number));
    }

    private static string Format(double number) {
        if (double.IsNaN(number) || double.IsInfinity(number)) {
            return "null";
        }

        if (number == 0) {
            return "0";
        }

        var sign = number < 0 ? "-" : "";
        var (digits, n) = Decompose(Math.Abs(number).ToString("R", CultureInfo.InvariantCulture));
        var k = digits.Length;

        if (k <= n && n <= 21) {
            return sign + digits + new string('0', n - k);
        }

        if (0 < n && n <= 21) {
            return sign + digits[..n] + "." + digits[n..];
        }

        if (-6 < n && n <= 0) {
            return sign + "0." + new string('0', -n) + digits;
        }

        var mantissa = k == 1 ? digits : digits[..1] + "." + digits[1..];
        var power = n - 1;

        return $"{sign}{mantissa}e{(power < 0 ? "-" : "+")}{Math.Abs(power)}";
    }

    private static (string Digits, int Exponent) Decompose(string text) {
        var exponentIndex = text.IndexOfAny(['E', 'e']);
        var power = exponentIndex < 0 ? 0 : int.Parse(text[(exponentIndex + 1)..], CultureInfo.InvariantCulture);
        var significand = exponentIndex < 0 ? text : text[..exponentIndex];
        var pointIndex = significand.IndexOf('.');
        var integerLength = pointIndex < 0 ? significand.Length : pointIndex;
        var allDigits = significand.Replace(".", "");
        var leadingZeros = allDigits.Length - allDigits.TrimStart('0').Length;
        var digits = allDigits.Trim('0');

        return (digits, integerLength - leadingZeros + power);
    }
}
