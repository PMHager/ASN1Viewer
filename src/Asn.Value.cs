// Copyright (c) 2026 Peter-Michael Hager. All rights reserved.
// Proprietary and confidential. Shared solely for evaluation purposes.
// Intended to be released under an open-source license upon grant approval.

using System.Buffers;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Asn1View
{
    internal sealed partial class Asn
    {
        private string? _value;
        internal string Value
        {
            get => _value ??= _class switch
            {
                Class.Universal => (Universal)_tag switch
                {
                    Universal.EndOfContents => string.Empty,
                    Universal.Boolean => DecodeBoolean(ValueOctets),
                    Universal.Integer => DecodeInteger(ValueOctets),
                    Universal.BitString => DecodeBitString(ValueOctets),
                    Universal.OctetString => DecodeOctetString(ValueOctets),
                    Universal.Null => string.Empty,
                    Universal.ObjectIdentifier => DecodeObjectIdentifier(ValueOctets),
                    Universal.ObjectDescriptor => DecodeRestrictedString(ValueOctets),
                    Universal.External => string.Empty,
                    Universal.Real => DecodeReal(ValueOctets),
                    Universal.Enumerated => DecodeInteger(ValueOctets),
                    Universal.Embedded => string.Empty,
                    Universal.UTF8String => DecodeUTF8String(ValueOctets),
                    Universal.RelativeObjectIdentifier => DecodeObjectIdentifier(ValueOctets, true),
                    Universal.Time => DecodeTime(ValueOctets),
                    Universal.Sequence => string.Empty,
                    Universal.Set => string.Empty,
                    Universal.NumericString => DecodeNumericString(ValueOctets),
                    Universal.PrintableString => DecodePrintableString(ValueOctets),
                    Universal.T61String => DecodeRestrictedString(ValueOctets),
                    Universal.VideotexString => DecodeRestrictedString(ValueOctets),
                    Universal.IA5String => DecodeIA5String(ValueOctets),
                    Universal.UtcTime => DecodeUtcTime(ValueOctets),
                    Universal.GeneralizedTime => DecodeGeneralizedTime(ValueOctets),
                    Universal.GraphicString => DecodeRestrictedString(ValueOctets),
                    Universal.VisibleString => DecodeVisibleString(ValueOctets),
                    Universal.GeneralString => DecodeRestrictedString(ValueOctets),
                    Universal.UniversalString => DecodeUniversalString(ValueOctets),
                    Universal.UnrestrictedCharacterString => string.Empty,
                    Universal.BMPString => DecodeBMPString(ValueOctets),
                    Universal.Date => DecodeDate(ValueOctets),
                    Universal.TimeOfDay => DecodeTimeOfDay(ValueOctets),
                    Universal.DateTime => DecodeDateTime(ValueOctets),
                    Universal.Duration => DecodeDuration(ValueOctets),
                    Universal.ObjectIdentifierIRI => DecodeUTF8String(ValueOctets),
                    Universal.RelativeObjectIdentifierIRI => DecodeUTF8String(ValueOctets),
                    _ => _asns.Count > 0 ? string.Empty : DecodeOctetString(ValueOctets)
                },
                Class.Application or
                Class.Context or
                Class.Private => _asns.Count > 0 ? string.Empty : DecodeOctetString(ValueOctets),
                _ => string.Empty
            };
            set => _value = value;
        }
        private static string DecodeString(ReadOnlySpan<byte> octets, Encoding codepage)
        {
            if (octets.IsEmpty) return "\"\"";
            int charCount = codepage.GetCharCount(octets);
            return string.Create(charCount + 2, new DecodeCodepageParms(octets, codepage), static (span, parms) =>
            {
                span[0] = '"';
                parms.Codepage.GetChars(parms.Octets, span[1..^1]);
                span[^1] = '"';
            });
        }
        private readonly ref struct DecodeCodepageParms(ReadOnlySpan<byte> octets, Encoding codepage)
        {
            internal readonly ReadOnlySpan<byte> Octets = octets;
            internal readonly Encoding Codepage = codepage;
        }
        private static readonly Encoding Utf32BigEndian = Encoding.GetEncoding(12001);
        private static string DecodeString(ReadOnlySpan<byte> octets, SearchValues<byte> allowed)
        {
            if (octets.IsEmpty) return "\"\""; ;
            return string.Create(octets.Length + 2, new DecodeAllowedParms(octets, allowed), static (span, parms) =>
            {
                int i = 0;
                span[i++] = '"';
                foreach (byte octet in parms.Octets)
                {
                    span[i++] = (parms.Allowed.Contains(octet)) ? (char)octet : '?';
                }
                span[i] = '"';
            });
        }
        private readonly ref struct DecodeAllowedParms(ReadOnlySpan<byte> octets, SearchValues<byte> allowed)
        {
            internal readonly ReadOnlySpan<byte> Octets = octets;
            internal readonly SearchValues<byte> Allowed = allowed;
        }
        private static string DecodeString(ReadOnlySpan<byte> octets, byte min, byte max)
        {
            if (octets.IsEmpty) return "\"\"";
            return string.Create(octets.Length + 2, new DecodeRangeParms(octets, min, max), static (span, parms) =>
            {
                int i = 0;
                span[i++] = '"';
                foreach (byte octet in parms.Octets)
                {
                    span[i++] = (parms.Min <= octet && octet <= parms.Max) ? (char)octet : '?';
                }
                span[i] = '"';
            });
        }
        private readonly ref struct DecodeRangeParms(ReadOnlySpan<byte> octets, byte min, byte max)
        {
            internal readonly ReadOnlySpan<byte> Octets = octets;
            internal readonly byte Min = min;
            internal readonly byte Max = max;
        }
        internal static string DecodeUniversalString(ReadOnlySpan<byte> octets) =>
            octets.Length % 4 == 0
            ? DecodeString(octets, Utf32BigEndian)
            : $"INVALID UniversalString: '{octets.ToHex()}'H";
        internal static string DecodeBMPString(ReadOnlySpan<byte> octets) =>
            octets.Length % 2 == 0
            ? octets switch
            {
                [0xFF, 0xFE, ..] => DecodeString(octets[2..], Encoding.Unicode),            // UTF16LE: BOM = FF FE
                [0xFE, 0xFF, ..] => DecodeString(octets[2..], Encoding.BigEndianUnicode),   // UTF16BE: BOM = FE FF
                _ => DecodeString(octets, Encoding.BigEndianUnicode)
            }
            : $"INVALID BMPString: '{octets.ToHex()}'H";
        internal static string DecodeUTF8String(ReadOnlySpan<byte> octets) => DecodeString(octets, Encoding.UTF8);
        internal static string DecodeRestrictedString(ReadOnlySpan<byte> octets) => DecodeString(octets, Encoding.Latin1);
        internal static string DecodeNumericString(ReadOnlySpan<byte> octets) => DecodeString(octets, NumericChars);
        private static readonly SearchValues<byte> NumericChars = SearchValues.Create("0123456789 "u8);
        internal static string DecodePrintableString(ReadOnlySpan<byte> octets) => DecodeString(octets, PrintableChars);
        private static readonly SearchValues<byte> PrintableChars =
            SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 '()+,-./:=?"u8);
        internal static string DecodeVisibleString(ReadOnlySpan<byte> octets) => DecodeString(octets, 0x20, 0x7E);
        internal static string DecodeIA5String(ReadOnlySpan<byte> octets) => DecodeString(octets, Encoding.ASCII);
        internal static string DecodeUtcTime(ReadOnlySpan<byte> octets)
        {
            Span<char> buffer = stackalloc char[64];
            if (octets.Length <= buffer.Length && Encoding.ASCII.TryGetChars(octets, buffer, out int written)
            && DateTimeOffset.TryParseExact(buffer[..written], UtcTimeFormats, AsnTimeCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
                return dto.LocalDateTime.WrapInParentheses(CultureInfo.CurrentCulture);
            return $"INVALID UTCTime: '{Encoding.ASCII.GetString(octets)}'";
        }
        private static readonly string[] UtcTimeFormats =
        [
            "yyMMddHHmmss'Z'",
            "yyMMddHHmm'Z'",
            "yyMMddHHmmsszzz",
            "yyMMddHHmmzzz",
            "yyMMddHHmmss",
            "yyMMddHHmm"
        ];
        private static readonly CultureInfo AsnTimeCulture = CreateAsnTimeCulture();
        private static CultureInfo CreateAsnTimeCulture()
        {
            CultureInfo culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.Calendar.TwoDigitYearMax = 2049; // RFC 5280: 50..49 => 1950....2049
            return CultureInfo.ReadOnly(culture);
        }
        internal static string DecodeGeneralizedTime(ReadOnlySpan<byte> octets)
        {
            Span<char> buffer = stackalloc char[64];
            if (octets.Length <= buffer.Length && Encoding.ASCII.TryGetChars(octets, buffer, out int written))
            {
                buffer[..written].Replace(',', '.');
                if (DateTimeOffset.TryParseExact(buffer[..written], GeneralizedTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
                    return dto.LocalDateTime.WrapInParentheses(CultureInfo.CurrentCulture);
            }
            return $"INVALID GeneralizedTime: '{Encoding.ASCII.GetString(octets)}'";
        }
        private static readonly string[] GeneralizedTimeFormats =
        [
            "yyyyMMddHHmmss'Z'",
            "yyyyMMddHHmmss.FFFFFFF'Z'",
            "yyyyMMddHHmm'Z'",
            "yyyyMMddHH'Z'",
            "yyyyMMddHHmmsszzz",
            "yyyyMMddHHmmss.FFFFFFFzzz",
            "yyyyMMddHHmmzzz",
            "yyyyMMddHHmmss",
            "yyyyMMddHHmmss.FFFFFFF",
            "yyyyMMddHHmm",
            "yyyyMMddHH"
        ];
        internal static string DecodeTime(ReadOnlySpan<byte> octets)
        {
            Span<char> buffer = stackalloc char[64];
            if (octets.Length <= buffer.Length && Encoding.ASCII.TryGetChars(octets, buffer, out int written) 
            && written > 0 && !buffer[..written].Contains('/') && buffer[0] != 'R' && buffer[0] !='P'
            && DateTimeOffset.TryParse(buffer[..written], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
                return dto.LocalDateTime.WrapInParentheses(CultureInfo.CurrentCulture);
            return DecodeRestrictedString(octets);
        }
        internal static string DecodeUnixTime(ReadOnlySpan<byte> octets)
        {
            BigInteger unixTime = octets.ToBigInteger();
            return long.MinValue <= unixTime && unixTime <= long.MaxValue
                ? DateTime.UnixEpoch.AddSeconds((long)unixTime).ToLocalTime().WrapInParentheses(CultureInfo.CurrentCulture)
                :  $"INVALID UNIX TIME INTEGER: '{octets.ToHex()}'H";
        }
        internal static string DecodeDate(ReadOnlySpan<byte> octets)
        {
            Span<char> buffer = stackalloc char[64];
            if (octets.Length <= buffer.Length && Encoding.ASCII.TryGetChars(octets, buffer, out int written)
            && DateOnly.TryParseExact(buffer[..written], DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
                return date.WrapInParentheses(CultureInfo.CurrentCulture);
            return $"INVALID DATE: '{Encoding.ASCII.GetString(octets)}'";
        }
        private static readonly string[] DateFormats =
        [
            "yyyyMMdd",
            "yyyy-MM-dd"
        ];
        internal static string DecodeTimeOfDay(ReadOnlySpan<byte> octets)
        {
            Span<char> buffer = stackalloc char[64];
            if (octets.Length <= buffer.Length && Encoding.ASCII.TryGetChars(octets, buffer, out int written))
            {
                buffer[..written].Replace(',', '.');
                if (DateTimeOffset.TryParseExact(buffer[..written], TimeOfDayFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
                    return dto.LocalDateTime.ToLongTimeString().WrapInParentheses();
            }
            return $"INVALID TIME-OF-DAY: '{Encoding.ASCII.GetString(octets)}'";
        }
        private static readonly string[] TimeOfDayFormats =
        [
            "HHmmss",
            "HHmmss.FFFFFFF",
            "HHmmss'Z'",
            "HHmmss.FFFFFFF'Z'",
            "HHmmsszzz",
            "HHmmss.FFFFFFFzzz",
            "HH:mm:ss",
            "HH:mm:ss.FFFFFFF",
            "HH:mm:ss'Z'",
            "HH:mm:ss.FFFFFFF'Z'",
            "HH:mm:sszzz",
            "HH:mm:ss.FFFFFFFzzz"
        ];
        internal static string DecodeDateTime(ReadOnlySpan<byte> octets)
        {
            Span<char> buffer = stackalloc char[64];
            if (octets.Length <= buffer.Length && Encoding.ASCII.TryGetChars(octets, buffer, out int written))
            {
                buffer[..written].Replace(',', '.');
                if (DateTimeOffset.TryParseExact(buffer[..written], DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
                return dto.LocalDateTime.WrapInParentheses(CultureInfo.CurrentCulture);
            }
            return $"INVALID DATE-TIME: '{Encoding.ASCII.GetString(octets)}'";
        }
        private static readonly string[] DateTimeFormats =
        [
            "yyyyMMdd'T'HHmmss",
            "yyyyMMdd'T'HHmmss.FFFFFFF",
            "yyyyMMdd'T'HHmmss'Z'",
            "yyyyMMdd'T'HHmmss.FFFFFFF'Z'",
            "yyyyMMdd'T'HHmmsszzz",
            "yyyyMMdd'T'HHmmss.FFFFFFFzzz",
            "yyyy-MM-dd'T'HH:mm:ss",
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF",
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
            "yyyy-MM-dd'T'HH:mm:sszzz",
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"
        ];
        internal static string DecodeDuration(ReadOnlySpan<byte> octets)
        {
            string text = Encoding.ASCII.GetString(octets).Replace(',', '.');
            if (text.Length < 2 || text[0] != 'P')
                return $"INVALID DURATION: '{text}'";
            List<string> parts = [];
            bool inTime = false;
            int start = 1;
            for (int i = 1; i < text.Length; i++)
            {
                char c = text[i];
                if (c == 'T')
                {
                    if (inTime || i != start) return $"INVALID DURATION: '{text}'";
                    inTime = true;
                    start = i + 1;
                }
                else if (char.IsLetter(c))
                {
                    ReadOnlySpan<char> num = text.AsSpan(start, i - start);
                    if (num.IsEmpty || !double.TryParse(num, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _))
                        return $"INVALID DURATION: '{text}'";
                    string unit = (inTime, c) switch
                    {
                        (false, 'Y') => "Y",
                        (false, 'M') => "M",
                        (false, 'W') => "W",
                        (false, 'D') => "D",
                        (true, 'H') => "h",
                        (true, 'M') => "m",
                        (true, 'S') => "s",
                        _ => string.Empty
                    };
                    if (unit.Length == 0)
                        return $"INVALID DURATION: '{text}'";
                    parts.Add($"{num} {unit}");
                    start = i + 1;
                }
            }
            return start == text.Length && parts.Count > 0
                ? string.Join(", ", parts).WrapInParentheses()
                : $"INVALID DURATION: '{text}'";
        }
        internal static string DecodeOctetString(ReadOnlySpan<byte> octets) =>
              octets.Length == 1 && octets[0] == 0x00 ? "FALSE"
            : octets.Length == 1 && octets[0] == 0xFF ? "TRUE"
            : octets.IndexOfAnyExceptInRange((byte)32, (byte)127) < 0 ? DecodeRestrictedString(octets)
            : $"'{octets.ToHex()}'H";
        internal static string DecodeBitString(ReadOnlySpan<byte> octets) =>
            BitStringLength(octets) switch
            {
                null => $"INVALID BIT STRING: '{octets.ToHex()}'H",
                0 => "''B",
                int length => string.Create(3 + length, octets, static (chars, octets) =>
                {
                    int b = 0;
                    byte octet;
                    chars[b++] = '\'';
                    int l = octets.Length - 1;
                    for (int i = 1; i < l; i++)
                    {
                        octet = octets[i];
                        for (int n = 7; n >= 0; n--)
                            chars[b++] = (char)('0' + ((octet >> n) & 1));
                    }
                    octet = octets[l];
                    for (int n = 7; n >= octets[0]; n--)
                        chars[b++] = (char)('0' + ((octet >> n) & 1));
                    chars[b++] = '\'';
                    chars[b] = 'B';
                })
            };
        internal static string DecodeBoolean(ReadOnlySpan<byte> octets) => 
            octets.Length == 1 
            ? (octets[0] != 0) ? "TRUE" : "FALSE" 
            : $"INVALID BOOLEAN: '{octets.ToHex()}'H";
        internal static string DecodeInteger(ReadOnlySpan<byte> octets) => octets.ToBigInteger().WrapInParentheses(CultureInfo.CurrentCulture, "R");
        internal static string DecodeReal(ReadOnlySpan<byte> octets)
        {
            if (octets.IsEmpty)                     // +0
                return "(0)";
            int offset = 0;
            byte b = octets[offset++];
            switch (b & 0b1100_0000)
            {
                case 0b0000_0000:
                    return DecimalRealToString(octets);
                case 0b0100_0000:
                    if (octets.Length > 1)
                        return $"INVALID REAL: '{octets.ToHex()}'H";
                    return b switch
                    {
                        0b0100_0000 => "(+∞)",
                        0b0100_0001 => "(-∞)",
                        0b0100_0010 => "(NaN)",
                        0b0100_0011 => "(-0)",
                        _ => $"INVALID REAL: '{octets.ToHex()}'H"
                    };
            }
            if (octets.Length < 3)                  // BinaryRealToString
                return $"INVALID REAL: '{octets.ToHex()}'H";
            bool negative = (b & 0b0100_0000) != 0;
            int baseF = (b & 0b0011_0000) switch
            {
                0b0000_0000 => 1,                   // Base 2:  2¹
                0b0001_0000 => 3,                   // Base 8:  2³
                0b0010_0000 => 4,                   // Base 16: 2⁴
                _ => 0                              // Reserved
            };
            if (baseF == 0)
                return $"INVALID REAL: '{octets.ToHex()}'H";
            int scaleF = (b & 0b0000_1100) >> 2;    // F (0..3)
            b &= 0b0000_0011;
            int length = (b == 0b0000_0011) ? octets[offset++] : b + 1;
            if (length == 0 || octets.Length <= offset + length)
                return $"INVALID REAL: '{octets.ToHex()}'H";
            BigInteger exponent = new(octets.Slice(offset, length), false, true);
            BigInteger mantissa = new(octets[(offset + length)..], true, true);
            if (mantissa.IsZero)
                return negative ? "(-0)" : "(0)";
            exponent = exponent * baseF + scaleF;
            if (mantissa.GetBitLength() <= 53 && int.MinValue <= exponent && exponent <= int.MaxValue)
            {
                double d = Math.ScaleB((double)mantissa, (int)exponent);
                if (negative) d = -d;
                if (!double.IsInfinity(d) && d != 0.0)
                    return d.FormatDouble().WrapInParentheses();
            }
            string exp = exponent.IsZero
                ? string.Empty
                : $"\u202F×\u202F2{exponent.ToString(CultureInfo.InvariantCulture).ToSuperscript()}";
            return $"({(negative ? "-" : "")}{mantissa}{exp})";
        }
        private static string DecimalRealToString(ReadOnlySpan<byte> octets)
        {
            if (octets[0] is not (1 or 2 or 3) || octets.Length < 2)
                return $"INVALID REAL: '{octets.ToHex()}'H";
            ReadOnlySpan<byte> field = octets[1..];
            Span<char> chars = field.Length <= 128 ? stackalloc char[field.Length] : new char[field.Length];
            chars = chars[..Encoding.ASCII.GetChars(field, chars)];
            chars = chars.TrimStart(' ');
            chars.Replace(',', '.');
            if (double.TryParse(chars, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)
            && !double.IsInfinity(d))
            {
                if (d == 0.0)
                    return BitConverter.DoubleToInt64Bits(d) < 0 ? "(-0)" : "(0)";
                return d.FormatDouble().WrapInParentheses();
            }
            return chars.ToString().WrapInParentheses();
        }
        internal static string DecodeObjectIdentifier(ReadOnlySpan<byte> octets, bool relative = false)
        {
            const ulong ASN_DATA_FREE = 0xFE000000_00000000;
            const byte ASN_LOOP_FLAG = 0b1000_0000;
            const byte ASN_DATA_MASK = 0b0111_1111;
            const byte ASN_DATA_LSHL = 7;
            const string CCITT = "0.";
            const string ISO = "1.";
            const string JOINT = "2.";
            if (octets.IsEmpty || (octets[^1] & ASN_LOOP_FLAG) != 0)
                return $"INVALID Object Identifier: '{octets.ToHex()}'H";
            DefaultInterpolatedStringHandler sh = new(octets.Length, octets.Length);
            ulong sid = 0;
            foreach (byte octet in octets)
            {
                if (0 != (sid & ASN_DATA_FREE))
                {
                    sh.Clear();
                    return $"INVALID Object Identifier: '{octets.ToHex()}'H";
                }
                sid <<= ASN_DATA_LSHL;
                sid += (ulong)(octet & ASN_DATA_MASK);
                if ((octet & ASN_LOOP_FLAG) == 0)
                {
                    if (!sh.Text.IsEmpty)
                        sh.AppendLiteral(".");
                    else if (!relative)
                    {
                        (string sid1, sid) = sid switch
                        {
                            < 40 => (CCITT, sid),       // First subidentifier {itu-t(0),(sid)}
                            < 80 => (ISO, sid - 40),    // First subidentifier {iso(1),(sid-40)}
                            _ => (JOINT, sid - 80)      // First subidentifier {joint-iso-itu-t(2),(sid-80)}
                        };
                        sh.AppendLiteral(sid1);
                    }
                    sh.AppendFormatted(sid);            // Next subidentifiers
                    sid = 0;
                }
            }
            return sh.ToStringAndClear();
        }
    }
}
