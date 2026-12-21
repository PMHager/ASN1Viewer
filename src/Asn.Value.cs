// Copyright (c) 2026 Peter-Michael Hager. All rights reserved.
// Proprietary and confidential. Shared solely for evaluation purposes.
// Intended to be released under an open-source license upon grant approval.

using System.Buffers;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace Asn1View
{
    internal sealed partial class Asn
    {
        private string? _value;
        internal string Value
        {
            get
            {
                return _value ??= _class switch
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
                        Universal.RelativeObjectIdentifier => DecodeRelativeObjectIdentifier(ValueOctets),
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
            }
            set => _value = value;
        }
        internal static string DecodeUniversalString(ReadOnlySpan<byte> octets)
        {
            if (octets.Length % 4 != 0)
                return $"INVALID UniversalString: '{octets.ToHex()}'H";
            try
            {
                return $"\"{Encoding.GetEncoding(12001).GetString(octets)}\"";
            }
            catch (ArgumentException)
            {
                return $"INVALID UniversalString: '{octets.ToHex()}'H";
            }
        }
        internal static string DecodeBMPString(ReadOnlySpan<byte> octets)
        {
            if (octets.Length % 2 != 0)
                return $"INVALID BMPString: '{octets.ToHex()}'H";
            try
            {
                if (2 <= octets.Length && 0xFF == octets[0] && 0xFE == octets[1])                                         // UTF16LE: BOM = FF FE 
                    return $"\"{Encoding.Unicode.GetString(octets[2..])}\"";
                else if (2 <= octets.Length && 0xFE == octets[0] && 0xFF == octets[1])                                         // UTF16BE: BOM = FE FF 
                    return $"\"{Encoding.BigEndianUnicode.GetString(octets[2..])}\"";
                else
                    return $"\"{Encoding.BigEndianUnicode.GetString(octets)}\"";
            }
            catch (ArgumentException)
            {
                return $"INVALID BMPString: '{octets.ToHex()}'H";
            }
        }
        internal static string DecodeUTF8String(ReadOnlySpan<byte> octets) => $"\"{Encoding.UTF8.GetString(octets)}\"";
        internal static string DecodeRestrictedString(ReadOnlySpan<byte> octets) => $"\"{Encoding.Latin1.GetString(octets)}\"";
        private static string DecodeRestrictedString(
            ReadOnlySpan<byte> octets,
            SearchValues<char>? allowed = null,
            byte minByte = 0x00,
            byte maxByte = 0xFF)
        {
            Span<char> chars = octets.Length <= 256 ? stackalloc char[octets.Length] : new char[octets.Length];
            int i = 0;
            foreach (byte b in octets)
            {
                char c = (char)b;
                chars[i++] = (minByte <= b && b <= maxByte && (allowed is null || allowed.Contains(c))) ? c : '?';
            }
            return new string(chars).WrapInQuotes();
        }
        private static readonly SearchValues<char> NumericChars =
            SearchValues.Create("0123456789 ");
        internal static string DecodeNumericString(ReadOnlySpan<byte> octets) =>
            DecodeRestrictedString(octets, NumericChars, 0x20, 0x39);
        private static readonly SearchValues<char> PrintableChars =
            SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 '()+,-./:=?");
        internal static string DecodePrintableString(ReadOnlySpan<byte> octets) =>
            DecodeRestrictedString(octets, PrintableChars, 0x20, 0x7A);
        internal static string DecodeVisibleString(ReadOnlySpan<byte> octets) =>
            DecodeRestrictedString(octets, minByte: 0x20, maxByte: 0x7E);
        internal static string DecodeIA5String(ReadOnlySpan<byte> octets) =>
            Encoding.ASCII.GetString(octets).WrapInQuotes();
        private static readonly CultureInfo AsnTimeCulture = CreateAsnTimeCulture();
        private static CultureInfo CreateAsnTimeCulture()
        {
            CultureInfo culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.Calendar.TwoDigitYearMax = 2049; // RFC 5280: 50..49 => 1950....2049
            return culture;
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
        internal static string DecodeUtcTime(ReadOnlySpan<byte> octets)
        {
            string text = Encoding.ASCII.GetString(octets);
            return DateTimeOffset.TryParseExact(text, UtcTimeFormats, AsnTimeCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto)
                ? dto.LocalDateTime.ToString(CultureInfo.CurrentCulture).WrapInParentheses()
                : $"INVALID UTCTime: '{text}'";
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
        internal static string DecodeGeneralizedTime(ReadOnlySpan<byte> octets)
        {
            string text = Encoding.ASCII.GetString(octets).Replace(',', '.');
            return DateTimeOffset.TryParseExact(text, GeneralizedTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto)
                ? dto.LocalDateTime.ToString(CultureInfo.CurrentCulture).WrapInParentheses()
                : $"INVALID GeneralizedTime: '{text}'";
        }
        internal static string DecodeTime(ReadOnlySpan<byte> octets)
        {
            string text = Encoding.ASCII.GetString(octets);
            return !text.Contains('/', StringComparison.Ordinal) && !text.StartsWith('R') && !text.StartsWith('P')
                && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto)
                ? dto.LocalDateTime.ToString(CultureInfo.CurrentCulture).WrapInParentheses()
                : DecodeRestrictedString(octets);
        }
        internal static string DecodeUnixTime(ReadOnlySpan<byte> octets)
        {
            BigInteger unixTime = octets.ToBigInteger();
            return long.MinValue <= unixTime && unixTime <= long.MaxValue
                ? DateTime.UnixEpoch.AddSeconds((long)unixTime).ToLocalTime().ToString(CultureInfo.CurrentCulture).WrapInParentheses()
                :  $"INVALID INTEGER: '{octets.ToHex()}'H";
        }
        private static readonly string[] DateFormats =
        [
            "yyyyMMdd",
            "yyyy-MM-dd"
        ];
        internal static string DecodeDate(ReadOnlySpan<byte> octets)
        {
            string text = Encoding.ASCII.GetString(octets);
            return DateOnly.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
                ? date.ToString(CultureInfo.CurrentCulture).WrapInParentheses()
                : $"INVALID DATE: '{text}'";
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
        internal static string DecodeTimeOfDay(ReadOnlySpan<byte> octets)
        {
            string text = Encoding.ASCII.GetString(octets).Replace(',', '.');
            return DateTimeOffset.TryParseExact(text, TimeOfDayFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto)
                ? dto.LocalDateTime.ToLongTimeString().WrapInParentheses()
                : $"INVALID TIME-OF-DAY: '{text}'";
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
        internal static string DecodeDateTime(ReadOnlySpan<byte> octets)
        {
            string text = Encoding.ASCII.GetString(octets).Replace(',', '.');
            return DateTimeOffset.TryParseExact(text, DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto)
                ? dto.LocalDateTime.ToString(CultureInfo.CurrentCulture).WrapInParentheses()
                : $"INVALID DATE-TIME: '{text}'";
        }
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
             : octets.All(b => 31 < b && b < 128) ? DecodeRestrictedString(octets)
             : $"'{octets.ToHex()}'H";
        internal static string DecodeBitString(ReadOnlySpan<byte> octets)
        {
            int length = BitStringLength(octets);
            if (length == 0)
            {
                return octets.Length < 1 || octets[0] > 7 || (octets.Length == 1 && octets[0] != 0)
                    ? $"INVALID BIT STRING: '{octets.ToHex()}'H"
                    : "''B";
            }
            Span<byte> bits = new byte[3 + length];
            int i, n, b = 0;
            bits[b++] = (byte)'\'';
            for (i = 1; i < octets.Length - 1; i++)
                for (n = 7; n >= 0; n--)
                    bits[b++] = (byte)('0' + (1 & (octets[i] >> n)));
            for (n = 7; n >= octets[0]; n--)
                bits[b++] = (byte)('0' + (1 & (octets[i] >> n)));
            bits[b++] = (byte)'\'';
            bits[b++] = (byte)'B';
            return Encoding.ASCII.GetString(bits);
        }
        internal static string DecodeBoolean(ReadOnlySpan<byte> octets) => octets.Length == 1 ? (octets[0] != 0) ? "TRUE" : "FALSE" : "INVALID";
        internal static string DecodeInteger(ReadOnlySpan<byte> octets) => $"({octets.ToBigInteger():R})";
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
            BigInteger mantissa = new(octets.Slice(offset + length), true, true);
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
            ReadOnlySpan<byte> field = octets.Slice(1);
            Span<char> chars = field.Length <= 128 ? stackalloc char[field.Length] : new char[field.Length];
            chars = chars.Slice(0, Encoding.ASCII.GetChars(field, chars));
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
        internal static string DecodeObjectIdentifier(ReadOnlySpan<byte> octets)
        {
            const ulong ASN_DATA_FREE = 0xFE00000000000000;
            const byte ASN_LOOP_FLAG = 0b1000_0000;
            const byte ASN_DATA_MASK = 0b0111_1111;
            const byte ASN_DATA_LSHL = 7;
            const byte CCITT = 0;
            const byte ISO = 1;
            const byte JOINT = 2;
            List<ulong> oid = [];
            ulong sid;
            int i = 0;
            while (i < octets.Length)
            {
                sid = (ulong)(octets[i] & ASN_DATA_MASK);        // Load first subidentifier octet
                while (0 != (octets[i++] & ASN_LOOP_FLAG))
                {
                    if (i >= octets.Length || 0 != (sid & ASN_DATA_FREE))
                        return $"INVALID Object Identifier: '{octets.ToHex()}'H";
                    sid <<= ASN_DATA_LSHL;
                    sid += (ulong)(octets[i] & ASN_DATA_MASK);   // Load ext. subidentifier octets
                }
                if (0 < oid.Count)
                    oid.Add(sid);               // Third and above subidentifiers
                else if (sid < 40)
                    oid = [CCITT, sid];         // First subidentifier {itu-t(0)} and second subidentifier
                else if (sid < 80)
                    oid = [ISO, sid - 40];      // First subidentifier {iso(1)} and second subidentifier
                else
                    oid = [JOINT, sid - 80];    // First  subidentifier {joint-iso-itu-t(2)} and second subidentifier
            }
            return string.Join(".", oid);
        }
        internal static string DecodeRelativeObjectIdentifier(ReadOnlySpan<byte> span)
        {
            const ulong ASN_DATA_FREE = 0xFE00000000000000;
            const byte ASN_LOOP_FLAG = 0x80;
            const byte ASN_DATA_MASK = 0x7F;
            const byte ASN_DATA_LSHL = 7;
            List<ulong> oid = [];
            int i = 0;
            while (i < span.Length)
            {
                ulong sid = (ulong)(span[i] & ASN_DATA_MASK);
                while (0 != (span[i++] & ASN_LOOP_FLAG))
                {
                    if (i >= span.Length || 0 != (sid & ASN_DATA_FREE))
                        return $"INVALID Relative Object Identifier: '{span.ToHex()}'H";
                    sid <<= ASN_DATA_LSHL;
                    sid += (ulong)(span[i] & ASN_DATA_MASK);
                }
                oid.Add(sid);
            }
            return string.Join(".", oid);
        }
    }
}
