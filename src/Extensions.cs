// Copyright (c) 2026 Peter-Michael Hager. All rights reserved.
// Proprietary and confidential. Shared solely for evaluation purposes.
// Intended to be released under an open-source license upon grant approval.

using System.Buffers;
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text;

namespace Asn1View
{
    internal static partial class StringExtensions
    {
        extension(string str)
        {
            internal string UpTo(char exclude = ' ') =>
                str.IndexOf(exclude, StringComparison.Ordinal) is int idx and >= 0 ? str[..idx] : str;
            internal string UpTo(string exclude) =>
                str.IndexOf(exclude, StringComparison.Ordinal) is int idx and >= 0 ? str[..idx] : str;
            internal string LimitLength(int length, int last) =>
                str.Length > length ? str.AsSpan().LimitLength(length, last) : str;
            internal string WithoutAmpersandAndDots()
            {
                if (str.IsEmpty || !str.AsSpan().ContainsAny('&', '…'))
                    return str;
                Span<char> buffer = str.Length <= 256 ? stackalloc char[str.Length] : new char[str.Length];
                int i = 0;
                bool s = false;
                foreach (char c in str)
                {
                    if (c != '…' && !(s = c == '&' && !s))
                        buffer[i++] = c;
                }
                return new string(buffer[..i]);
            }
        }
        extension(string? str)
        {
            internal bool IsEmpty => string.IsNullOrEmpty(str);
            internal bool IsNotEmpty => !string.IsNullOrEmpty(str);
            internal bool IsWhiteSpace => string.IsNullOrWhiteSpace(str);
            internal bool IsNotWhiteSpace => !string.IsNullOrWhiteSpace(str);
            internal string WithPrefix(string prefix = "") => string.IsNullOrWhiteSpace(str) ? string.Empty : $"{prefix} {str}";
            internal string WrapInQuotes() => $"\"{str}\"";
            [return: NotNullIfNotNull(nameof(str))]
            internal string? UnwrapQuotes() =>
                str is not null && str.AsSpan().UnwrapQuotes() is ReadOnlySpan<char> s ? (s.Length == str.Length ? str : s.ToString()) : null;
            internal string WrapInParentheses() => $"({str})";
            [return: NotNullIfNotNull(nameof(str))]
            internal string? UnwrapParentheses() =>
                str is not null && str.AsSpan().UnwrapParentheses() is ReadOnlySpan<char> s ? (s.Length == str.Length ? str : s.ToString()) : null;
            internal string WrapInBrackets() => $"[{str}]";
            [return: NotNullIfNotNull(nameof(str))]
            internal string? UnwrapBrackets() =>
                str is not null && str.AsSpan().UnwrapBrackets() is ReadOnlySpan<char> s ? (s.Length == str.Length ? str : s.ToString()) : null;
            internal string WrapInBraces() => $"{{{str}}}";
            [return: NotNullIfNotNull(nameof(str))]
            internal string? UnwrapBraces() =>
                str is not null && str.AsSpan().UnwrapBraces() is ReadOnlySpan<char> s ? (s.Length == str.Length ? str : s.ToString()) : null;
        }
        extension<T>(T value) where T : ISpanFormattable
        {
            internal string WrapInQuotes(IFormatProvider? provider = null, ReadOnlySpan<char> format = default)
            {
                Span<char> buffer = stackalloc char[1536];
                buffer[0] = '"';
                if (value.TryFormat(buffer[1..], out int written, format, provider ?? CultureInfo.CurrentCulture))
                {
                    buffer[written + 1] = '"';
                    return new string(buffer[..(written + 2)]);
                }
                return $"({value.ToString(format.IsEmpty ? null : format.ToString(), provider ?? CultureInfo.CurrentCulture)})";
            }
            internal string WrapInParentheses(IFormatProvider? provider = null, ReadOnlySpan<char> format = default)
            {
                Span<char> buffer = stackalloc char[1536];
                buffer[0] = '(';
                if (value.TryFormat(buffer[1..], out int written, format, provider ?? CultureInfo.CurrentCulture))
                {
                    buffer[written + 1] = ')';
                    return new string(buffer[..(written + 2)]);
                }
                return $"({value.ToString(format.IsEmpty ? null : format.ToString(), provider ?? CultureInfo.CurrentCulture)})";
            }
            internal string WrapInBrackets(IFormatProvider? provider = null, ReadOnlySpan<char> format = default)
            {
                Span<char> buffer = stackalloc char[1536];
                buffer[0] = '[';
                if (value.TryFormat(buffer[1..], out int written, format, provider ?? CultureInfo.CurrentCulture))
                {
                    buffer[written + 1] = ']';
                    return new string(buffer[..(written + 2)]);
                }
                return $"({value.ToString(format.IsEmpty ? null : format.ToString(), provider ?? CultureInfo.CurrentCulture)})";
            }
            internal string WrapInBraces(IFormatProvider? provider = null, ReadOnlySpan<char> format = default)
            {
                Span<char> buffer = stackalloc char[1536];
                buffer[0] = '{';
                if (value.TryFormat(buffer[1..], out int written, format, provider ?? CultureInfo.CurrentCulture))
                {
                    buffer[written + 1] = '}';
                    return new string(buffer[..(written + 2)]);
                }
                return $"({value.ToString(format.IsEmpty ? null : format.ToString(), provider ?? CultureInfo.CurrentCulture)})";
            }
        }
        private static readonly SearchValues<char> Regularscripts = SearchValues.Create("0123456789+-=()");
        private static readonly SearchValues<char> Subscripts = SearchValues.Create("₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎");
        private static readonly SearchValues<char> Superscripts = SearchValues.Create("⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾");
        extension(ReadOnlySpan<char> str)
        {
            internal ReadOnlySpan<char> UpTo(ReadOnlySpan<char> exclude) =>
                str.IndexOf(exclude, StringComparison.Ordinal) is int idx and >= 0 ? str[..idx] : str;
            internal string LimitLength(int length, int last) =>
                str.Length > length && length > last && length > 0 && last >= 0
                ? string.Concat(str[..(length - 1 - last)], "…", str[^last..])
                : str.ToString();
            internal string WrapInQuotes() => $"\"{str}\"";
            internal ReadOnlySpan<char> UnwrapQuotes() =>
                (str = str.Trim()) is ['"', .. ReadOnlySpan<char> s, '"'] ? s.Trim() : str;
            internal string WrapInParentheses() => $"({str})";
            internal ReadOnlySpan<char> UnwrapParentheses() => (str = str.Trim()) is ['(', .. ReadOnlySpan<char> s, ')'] ? s.Trim() : str;
            internal string WrapInBrackets() => $"[{str}]";
            internal ReadOnlySpan<char> UnwrapBrackets() => (str = str.Trim()) is ['[', .. ReadOnlySpan<char> s, ']'] ? s.Trim() : str;
            internal string WrapInBraces() => $"{{{str}}}";
            internal ReadOnlySpan<char> UnwrapBraces() => (str = str.Trim()) is ['{', .. ReadOnlySpan<char> s, '}'] ? s.Trim() : str;
            internal string ToSubscript()
            {
                if (str.IsEmpty)
                    return string.Empty;
                if (!str.ContainsAny(Regularscripts))
                    return str.ToString();
                return string.Create(str.Length, str, static (span, str) =>
                {
                    int i = 0;
                    foreach (char chr in str)
                    {
                        span[i++] = chr switch
                        {
                            '0' => '₀', '1' => '₁', '2' => '₂', '3' => '₃', '4' => '₄',
                            '5' => '₅', '6' => '₆', '7' => '₇', '8' => '₈', '9' => '₉',
                            '+' => '₊', '-' => '₋', '=' => '₌', '(' => '₍', ')' => '₎',
                            _ => chr
                        };
                    }
                });
            }
            internal string ToSuperscript()
            {
                if (str.IsEmpty)
                    return string.Empty;
                if (!str.ContainsAny(Regularscripts))
                    return str.ToString();
                return string.Create(str.Length, str, static (span, str) =>
                {
                    int i = 0;
                    foreach (char chr in str)
                    {
                        span[i++] = chr switch
                        {
                            '0' => '⁰', '1' => '¹', '2' => '²', '3' => '³', '4' => '⁴',
                            '5' => '⁵', '6' => '⁶', '7' => '⁷', '8' => '⁸', '9' => '⁹',
                            '+' => '⁺', '-' => '⁻', '=' => '⁼', '(' => '⁽', ')' => '⁾',
                            _ => chr
                        };
                    }
                });
            }
            internal string FromSubscript()
            {
                if (str.IsEmpty)
                    return string.Empty;
                if (!str.ContainsAny(Superscripts))
                    return str.ToString();
                return string.Create(str.Length, str, static (span, str) =>
                {
                    int i = 0;
                    foreach (char chr in str)
                    {
                        span[i++] = chr switch
                        {
                            '₀' => '0', '₁' => '1', '₂' => '2', '₃' => '3', '₄' => '4',
                            '₅' => '5', '₆' => '6', '₇' => '7', '₈' => '8', '₉' => '9',
                            '₊' => '+', '₋' => '-', '₌' => '=', '₍' => '(', '₎' => ')',
                            _ => chr
                        };
                    }
                });
            }
            internal string FromSuperscript()
            {
                if (str.IsEmpty)
                    return string.Empty;
                if (!str.ContainsAny(Subscripts))
                    return str.ToString();
                return string.Create(str.Length, str, static (span, str) =>
                {
                    int i = 0;
                    foreach (char chr in str)
                    {
                        span[i++] = chr switch
                        {
                            '⁰' => '0', '¹' => '1', '²' => '2', '³' => '3', '⁴' => '4',
                            '⁵' => '5', '⁶' => '6', '⁷' => '7', '⁸' => '8', '⁹' => '9',
                            '⁺' => '+', '⁻' => '-', '⁼' => '=', '⁽' => '(', '⁾' => ')',
                            _ => chr
                        };
                    }
                });
            }
        }
        extension(int value)
        {
            internal string ToSubscript() => ((long)value).ToSubscript();
            internal string ToSuperscript() => ((long)value).ToSuperscript();
        }
        extension(long value)
        {
            internal string ToSubscript()
            {
                Span<char> buffer = stackalloc char[64];
                value.TryFormat(buffer, out int written, provider: CultureInfo.InvariantCulture);
                return buffer[..written].ToSubscript();
            }
            internal string ToSuperscript()
            {
                Span<char> buffer = stackalloc char[64];
                value.TryFormat(buffer, out int written, provider: CultureInfo.InvariantCulture);
                return buffer[..written].ToSuperscript();
            }
        }
        private readonly ref struct ToHexParms(ReadOnlySpan<byte> bytes, ReadOnlySpan<char> alphabet, string delimiter)
        {
            internal readonly ReadOnlySpan<byte> Bytes = bytes;
            internal readonly ReadOnlySpan<char> Alphabet = alphabet;
            internal readonly string Delimiter = delimiter;
        }
        extension(ReadOnlySpan<byte> bytes)
        {
            internal string ToHex(bool lowercase = false, string delimiter = "")
            {
                if (bytes.IsEmpty)
                    return string.Empty;
                if (delimiter.IsEmpty)
                    return lowercase ? Convert.ToHexStringLower(bytes) : Convert.ToHexString(bytes);
                ReadOnlySpan<char> alphabet = lowercase ? "0123456789abcdef" : "0123456789ABCDEF";
                int spanLength = bytes.Length * 2 + (bytes.Length - 1) * delimiter.Length;
                return string.Create(spanLength, new ToHexParms(bytes, alphabet, delimiter), static (span, parms) =>
                {
                    int i = 0;
                    byte b0 = parms.Bytes[0];
                    span[i++] = parms.Alphabet[b0 >> 4];
                    span[i++] = parms.Alphabet[b0 & 0xF];
                    foreach (byte b in parms.Bytes[1..])
                    {
                        parms.Delimiter.CopyTo(span[i..]);
                        i += parms.Delimiter.Length;
                        span[i++] = parms.Alphabet[b >> 4];
                        span[i++] = parms.Alphabet[b & 0xF];
                    }
                });
            }
            internal bool TryFromHex(Span<byte> destination, out int bytesWritten) =>
                OperationStatus.Done == Convert.FromHexString(bytes, destination, out _, out bytesWritten);
            internal BigInteger ToBigInteger(bool isUnsigned = false, bool isBigEndian = true) => 
                new(bytes, isUnsigned, isBigEndian);
            internal Encoding GetEncoding() => bytes switch
            {
                [0xFF, 0xFE, 0x00, 0x00, ..] => Encoding.UTF32,                 // UTF32LE: BOM = FF FE 00 00 
                [0x00, 0x00, 0xFE, 0xFF, ..] => Encoding.GetEncoding(12001),    // UTF32BE: BOM = 00 00 FE FF 
                [0xFF, 0xFE, ..] => Encoding.Unicode,                           // UTF16LE: BOM = FF FE 
                [0xFE, 0xFF, ..] => Encoding.BigEndianUnicode,                  // UTF16BE: BOM = FE FF 
                [0xEF, 0xBB, 0xBF, ..] => Encoding.UTF8,                        // UTF8:    BOM = EF BB BF 
                [0x2B, 0x2F, 0x76, ..] => Encoding.GetEncoding(65000),          // UTF7:    BOM = 2B 2F 76
                _ => Encoding.Default                                           // ANSI as default
            };
        }
    }
    internal static partial class SpanExtensions
    {
        extension<T>(ReadOnlySpan<T> span)
        {
            internal bool All(Func<T, bool> predicate)
            {
                foreach (var item in span)
                {
                    if (!predicate(item))
                        return false;
                }
                return true;
            }
            internal bool Any(Func<T, bool> predicate)
            {
                foreach (var item in span)
                {
                    if (predicate(item))
                        return true;
                }
                return false;
            }
            internal int Count(Func<T, bool> predicate)
            {
                int count = 0;
                foreach (var item in span)
                {
                    if (predicate(item))
                        count++;
                }
                return count;
            }
            internal int IndexOf(Func<T, bool> predicate)
            {
                for (int i = 0; i < span.Length; i++)
                {
                    if (predicate(span[i]))
                        return i;
                }
                return -1;
            }
            internal int LastIndexOf(Func<T, bool> predicate)
            {
                for (int i = span.Length - 1; i >= 0; i--)
                {
                    if (predicate(span[i]))
                        return i;
                }
                return -1;
            }
            internal T? FirstOrDefault(Func<T, bool> predicate)
            {
                foreach (var item in span)
                {
                    if (predicate(item))
                        return item;
                }
                return default;
            }
        }
    }
    internal static partial class DoubleExtensions
    {
        extension(double d)
        {
            internal string FormatDouble()
            {
                Span<char> buf = stackalloc char[32];
                if (!d.TryFormat(buf, out int cnt, default, CultureInfo.InvariantCulture))
                    return d.ToString(CultureInfo.InvariantCulture);
                ReadOnlySpan<char> span = buf[..cnt];
                int e = span.IndexOf('E');
                if (e < 0) return new string(span);
                int exp = int.Parse(span[(e + 1)..], CultureInfo.InvariantCulture);    // int: +0X -> X, -0X -> -X
                return $"{span[..e]}\u202F×\u202F10{exp.ToString(CultureInfo.InvariantCulture).ToSuperscript()}";
            }
        }
    }
    internal static partial class ObjectExtensions
    {
        extension<T>(T value)
        {
            internal bool In(params ReadOnlySpan<T> items) => items.Contains(value);
        }
        extension(ReadOnlySpan<char> value)
        {
            internal bool In(params ReadOnlySpan<string> items)
            {
                foreach (string item in items)
                {
                    if (value.SequenceEqual(item))
                        return true;
                }
                return false;
            }
        }
    }
    internal static partial class StructExtensions
    {
        extension<T>(T[] source) where T : struct
        {
            internal T[] Copy(int offset, int length) => source.AsSpan(offset, length).ToArray();
        }
        extension<T>(T obj) where T : struct, Enum
        {
            internal string GetDescription()
            {
                string name = obj.ToString();
                return typeof(T).GetField(name)?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? name;
            }
        }
    }
    internal static partial class ColorExtensions
    {
        extension(Color color)
        {
            internal Color Inverted()
            {
                return Color.FromArgb(color.A, 255 - color.R, 255 - color.G, 255 - color.B);
            }
            internal Color IntensifyMax()
            {
                int r = color.R;
                int g = color.G;
                int b = color.B;
                int max = Math.Max(Math.Max(r, g), b);
                return (max == 0) ? color : Color.FromArgb(color.A, (r * 255 + (max >> 1)) / max, (g * 255 + (max >> 1)) / max, (b * 255 + (max >> 1)) / max);
            }
            internal Color IntensifyForDarkMode(float lightnessBonus = 0.2f)
            {
                float h = color.GetHue();               // 0-360
                float s = color.GetSaturation();        // 0-1
                float l = color.GetBrightness();        // 0-1 (Lightness)
                l = Math.Min(1.0f, l + lightnessBonus); // Intensify up to white
                float v, r, g, b;
                r = g = b = l;
                v = (l <= 0.5f) ? (l * (1.0f + s)) : (l + s - l * s);
                if (v > 0)
                {
                    float m = l + l - v;
                    float sv = (v - m) / v;
                    h /= 60.0f;
                    int sextant = (int)h;
                    float fract = h - sextant;
                    float vsf = v * sv * fract;
                    float mid1 = m + vsf;
                    float mid2 = v - vsf;
                    switch (sextant)
                    {
                        case 0: r = v; g = mid1; b = m; break;
                        case 1: r = mid2; g = v; b = m; break;
                        case 2: r = m; g = v; b = mid1; break;
                        case 3: r = m; g = mid2; b = v; break;
                        case 4: r = mid1; g = m; b = v; break;
                        case 5: r = v; g = m; b = mid2; break;
                    }
                }
                return Color.FromArgb(color.A, (byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
            }
            internal Color LightenWithWhite(float amount = 0.3f)
            {
                int r = (int)(color.R + (255 - color.R) * amount);
                int g = (int)(color.G + (255 - color.G) * amount);
                int b = (int)(color.B + (255 - color.B) * amount);
                return Color.FromArgb(color.A, r, g, b);
            }
            internal Color DarkenWithBlack(float amount = 0.3f)
            {
                // amount = 0.0 (Original) bis 1.0 (Komplett Schwarz)
                int r = (int)(color.R * (1.0f - amount));
                int g = (int)(color.G * (1.0f - amount));
                int b = (int)(color.B * (1.0f - amount));

                return Color.FromArgb(color.A, r, g, b);
            }
        }
    }
    internal static partial class ObjectMergerExtensions
    {
        extension(object target)
        {
            internal void MergeNonNull(object source)
            {
                if (target == null || source == null) return;
                Type type = target.GetType(); // Get runtime type
                PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                foreach (var prop in properties)
                {
                    if (!prop.CanRead || !prop.CanWrite) continue;
                    var sourceValue = prop.GetValue(source);
                    if (sourceValue == null) continue;
                    if (sourceValue is string sourceStr && string.IsNullOrWhiteSpace(sourceStr)) continue;
                    var targetValue = prop.GetValue(target);
                    if (sourceValue is IDictionary sourceDict && targetValue is IDictionary targetDict) // Inner Dictionary
                    {
                        foreach (var key in sourceDict.Keys)
                        {
                            var sVal = sourceDict[key];
                            if (sVal == null) continue;
                            if (sVal is string sStr && string.IsNullOrWhiteSpace(sStr)) continue;
                            if (key.In(targetDict))
                            {
                                var tVal = targetDict[key];
                                if (tVal != null && !sVal.GetType().IsValueType && sVal is not string)
                                {
                                    tVal.MergeNonNull(sVal);    // Recursion
                                }
                                else
                                {
                                    targetDict[key] = sVal;
                                }
                            }
                            else
                            {
                                targetDict[key] = sVal;
                            }
                        }
                    }
                    else if (targetValue != null && !prop.PropertyType.IsValueType && prop.PropertyType != typeof(string)) // Structured sub-object
                    {
                        targetValue.MergeNonNull(sourceValue);  // Recursion
                    }
                    else
                    {
                        prop.SetValue(target, sourceValue);
                    }
                }
            }
        }
    }
}
