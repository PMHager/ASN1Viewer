// Copyright (c) 2026 Peter-Michael Hager. All rights reserved.
// Proprietary and confidential. Shared solely for evaluation purposes.
// Intended to be released under an open-source license upon grant approval.

using System.Collections.Frozen;
using System.Globalization;
using System.Numerics;
using System.Text;
using static System.Math;

namespace Asn1View
{
    internal enum Class : byte
    {
        Universal = 0,                      // Defined in ITU-T X.680
        Application = 1,                    // Class for an outermost CHOICE of an application
        Context = 2,                        // Components of a SET, SEQUENCE, or CHOICE
        Private = 3,                        // Enterprise-specific extensions to standards
        invalid = byte.MaxValue
    }
    internal enum Form : byte
    {
        Primitive = 0,                      // Content octets directly encode an element value
        Constructed = 1,                    // Content octets contain tagged elements
        Indefinite = 2,                     // Content octets contain tagged elements terminated by an EndOfContents tag (EOC)
        invalid = byte.MaxValue
    }
    internal enum Universal : uint          // Tag assignments for the UNIVERSAL class in ITU-T X.680
    {
        EndOfContents = 0,                  // The reserved identifier for the End-of-Contents marker in an indefinite length encoding
        Boolean = 1,                        // The universal class tag value for Boolean: TRUE (FF) or FALSE (00)
        Integer = 2,                        // The universal class tag value for arbitrary precision Integer
        BitString = 3,                      // The universal class tag value for Bit String
        OctetString = 4,                    // The universal class tag value for Octet String (sequence of bytes)
        Null = 5,                           // The universal class tag value for Null
        ObjectIdentifier = 6,               // The universal class tag value for Object Identifier (numeric sequence representing an IRI)
        ObjectDescriptor = 7,               // The universal class tag value for Object Descriptor (human readable)
        External = 8,                       // The universal class tag value for External
        InstanceOf = External,              // The universal class tag value for Instance-Of
        Real = 9,                           // The universal class tag value for Real (Mantissa * Base^Exponent)
        Enumerated = 10,                    // The universal class tag value for Enumerated
        Embedded = 11,                      // The universal class tag value for Embedded-PDV (Presentation Data Value)
        UTF8String = 12,                    // The universal class tag value for UTF-8 String (RFC2044)
        RelativeObjectIdentifier = 13,      // The universal class tag value for Relative Object Identifier
        Time = 14,                          // The universal class tag value for Time
        Reserved15 = 15,                    // Reserved
        Sequence = 16,                      // The universal class tag value for constructed Sequence
        SequenceOf = Sequence,              // The universal class tag value for constructed Sequence-Of
        Set = 17,                           // The universal class tag value for constructed Set
        SetOf = Set,                        // The universal class tag value for constructed Set-Of
        NumericString = 18,                 // The universal class tag value for NumericString (digits only)
        PrintableString = 19,               // The universal class tag value for PrintableString
        T61String = 20,                     // The universal class tag value for T61String (TeletexString)
        TeletexString = T61String,          // The universal class tag value for TeletexString (T61String)
        VideotexString = 21,                // The universal class tag value for VideotexString
        IA5String = 22,                     // The universal class tag value for IA5String
        UtcTime = 23,                       // The universal class tag value for UTCTime
        GeneralizedTime = 24,               // The universal class tag value for GeneralizedTime
        GraphicString = 25,                 // The universal class tag value for GraphicString
        VisibleString = 26,                 // The universal class tag value for VisibleString (ISO646String)
        ISO646String = VisibleString,       // The universal class tag value for ISO646String (VisibleString)
        GeneralString = 27,                 // The universal class tag value for GeneralString
        UniversalString = 28,               // The universal class tag value for UniversalString
        UnrestrictedCharacterString = 29,   // The universal class tag value for an unrestricted character string
        BMPString = 30,                     // The universal class tag value for BMPString (Basic Multilingual Plane)
        Date = 31,                          // The universal class tag value for Date (YMD)
        TimeOfDay = 32,                     // The universal class tag value for Time-Of-Day (HMS Local-or-UTC)
        DateTime = 33,                      // The universal class tag value for Date-Time (YMD HMS Local-or-UTC)
        Duration = 34,                      // The universal class tag value for Duration of time
        ObjectIdentifierIRI = 35,           // The universal class tag value for Object Identifier Internationalized Resource Identifier (IRI)
        RelativeObjectIdentifierIRI = 36,   // The universal class tag value for Relative Object Identifier Internationalized Resource Identifier (IRI)
        invalid = uint.MaxValue
    }

    internal sealed partial class Asn
    {
        private Class _class;
        private Form _form;
        private uint _tag;
        private RawBytes _raw;
        private readonly List<Asn> _asns = [];
        private Asn? _parent;
        private string? _type;
        private string? _value;
        internal Class Class
        {
            get => _class;
        }
        internal Form Form
        {
            get => _form;
        }
        internal uint Tag
        {
            get => _tag;
        }
        internal Universal Universal
        {
            get => _class == Class.Universal && _form != Form.invalid ? (Universal)_tag : Universal.invalid;
        }
        internal RawBytes Raw
        {
            get => _raw;
            init => _raw = value;
        }
        internal readonly struct RawBytes(
            ReadOnlyMemory<byte> tlv,
            ushort tagLength,
            ushort lengthLength,
            int offset)
        {
            internal ReadOnlyMemory<byte> Tlv => tlv;
            internal ReadOnlyMemory<byte> Tag => tlv[..tagLength];
            internal ReadOnlyMemory<byte> Length => tlv.Slice(tagLength, lengthLength);
            internal ReadOnlyMemory<byte> Value => tlv[(tagLength + lengthLength)..];
            internal int Offset => offset;
        };
        internal List<Asn> Asns
        {
            get => _asns;
        }
        internal Asn? Parent
        {
            get => _parent;
        }
        internal string Type
        {
            get
            {
                if (_type is null)
                {
                    ReadOnlySpan<byte> value = _raw.Value.Span;
                    _type = _class switch
                    {
                        Class.Universal => (Universal)_tag switch
                        {
                            Universal.EndOfContents => "End Of Contents",
                            Universal.Boolean => "BOOLEAN",
                            Universal.Integer => $"INTEGER{value.ToBigInteger().GetBitLength().ToString(CultureInfo.InvariantCulture).ToSuperscript()}",
                            Universal.BitString => $"BIT STRING{BitStringLength(GetAllStringBytes()).ToString().ToSuperscript()}",
                            Universal.OctetString => $"OCTET STRING{GetAllStringBytes().Length.ToString().ToSuperscript()}",
                            Universal.Null => "NULL",
                            Universal.ObjectIdentifier => "OBJECT IDENTIFIER",
                            Universal.ObjectDescriptor => "ObjectDescriptor",
                            Universal.External => "EXTERNAL",
                            Universal.Real => "REAL",
                            Universal.Enumerated => "ENUMERATED",
                            Universal.Embedded => "EMBEDDED PDV",
                            Universal.UTF8String => "UTF8String",
                            Universal.RelativeObjectIdentifier => "RELATIVE-OID",
                            Universal.Time => "TIME",
                            Universal.Reserved15 => "Reserved",
                            Universal.Sequence => "SEQUENCE",
                            Universal.Set => "SET",
                            Universal.NumericString => "NumericString",
                            Universal.PrintableString => "PrintableString",
                            Universal.T61String => "T61String",
                            Universal.VideotexString => "VideotexString",
                            Universal.IA5String => "IA5String",
                            Universal.UtcTime => "UTCTime",
                            Universal.GeneralizedTime => "GeneralizedTime",
                            Universal.GraphicString => "GraphicString",
                            Universal.VisibleString => "VisibleString",
                            Universal.GeneralString => "GeneralString",
                            Universal.UniversalString => "UniversalString",
                            Universal.UnrestrictedCharacterString => "CHARACTER STRING",
                            Universal.BMPString => "BMPString",
                            Universal.Date => "DATE",
                            Universal.TimeOfDay => "TIME-OF-DAY",
                            Universal.DateTime => "DATE-TIME",
                            Universal.Duration => "DURATION",
                            Universal.ObjectIdentifierIRI => "OID-IRI",
                            Universal.RelativeObjectIdentifierIRI => "RELATIVE-OID-IRI",
                            _ => string.Format($"[UNIVERSAL {Tag}]")
                        },
                        Class.Application => string.Format($"[APPLICATION {Tag}]"),
                        Class.Context => _form switch
                        {
                            Form.Primitive => string.Format($"[{Tag}] IMPLICIT{value.Length.ToString().ToSuperscript()}"),
                            Form.Constructed or Form.Indefinite => string.Format($"[{Tag}] EXPLICIT"),
                            _ => string.Format($"[CONTEXT {Tag}]")
                        },
                        Class.Private => string.Format($"[PRIVATE {Tag}]"),
                        _ => string.Empty
                    };
                }
                return _type;
            }
            set => _type = value;
        }
        internal string Value
        {
            get
            {
                if (_value is null)
                {
                    if (_raw.Tlv.IsEmpty)
                    {
                        return _value = string.Empty;
                    }
                    ReadOnlySpan<byte> value = _raw.Value.Span;
                    _value = _class switch
                    {
                        Class.Universal => (Universal)_tag switch
                        {
                            Universal.EndOfContents => string.Empty,
                            Universal.Boolean => BooleanToString(value),
                            Universal.Integer => IntegerToString(value),
                            Universal.BitString => BitStringToString(GetAllStringBytes()),
                            Universal.OctetString => OctetsToString(GetAllStringBytes()),
                            Universal.Null => string.Empty,
                            Universal.ObjectIdentifier => OidToString(value),
                            Universal.ObjectDescriptor => RestrictedStringToString(GetAllStringBytes()),
                            Universal.External => string.Empty,
                            Universal.Real => RealToString(value),
                            Universal.Enumerated => IntegerToString(value),
                            Universal.Embedded => string.Empty,
                            Universal.UTF8String => UTF8StringToString(GetAllStringBytes()),
                            Universal.RelativeObjectIdentifier => RelativeOidToString(value),
                            Universal.Time => TimeToString(value),
                            Universal.Sequence => string.Empty,
                            Universal.Set => string.Empty,
                            Universal.NumericString => RestrictedStringToString(GetAllStringBytes()),
                            Universal.PrintableString => RestrictedStringToString(GetAllStringBytes()),
                            Universal.T61String => RestrictedStringToString(GetAllStringBytes()),
                            Universal.VideotexString => RestrictedStringToString(GetAllStringBytes()),
                            Universal.IA5String => RestrictedStringToString(GetAllStringBytes()),
                            Universal.UtcTime => UtcTimeToString(GetAllStringBytes()),
                            Universal.GeneralizedTime => GeneralizedTimeToString(GetAllStringBytes()),
                            Universal.GraphicString => RestrictedStringToString(GetAllStringBytes()),
                            Universal.VisibleString => RestrictedStringToString(GetAllStringBytes()),
                            Universal.GeneralString => RestrictedStringToString(GetAllStringBytes()),
                            Universal.UniversalString => UniversalStringToString(GetAllStringBytes()),
                            Universal.UnrestrictedCharacterString => string.Empty,
                            Universal.BMPString => BMPStringToString(GetAllStringBytes()),
                            Universal.Date => DateToString(value),
                            Universal.TimeOfDay => TimeOfDayToString(value),
                            Universal.DateTime => DateTimeToString(value),
                            Universal.Duration => DurationToString(value),
                            Universal.ObjectIdentifierIRI => RestrictedStringToString(value),
                            Universal.RelativeObjectIdentifierIRI => RestrictedStringToString(value),
                            _ => RestrictedStringToString(value)
                        },
                        Class.Application => RestrictedStringToString(value),
                        Class.Context => _form switch
                        {
                            Form.Primitive => OctetsToString(value),
                            Form.Constructed or Form.Indefinite => string.Empty,
                            _ => string.Empty
                        },
                        Class.Private => _form switch
                        {
                            Form.Primitive => RestrictedStringToString(value),
                            Form.Constructed or Form.Indefinite => string.Empty,
                            _ => string.Empty
                        },
                        _ => string.Empty
                    };
                }
                return _value;
            }
            set => _value = value;
        }
        internal int AsnsTotalCount // => _asns.Count + _asns.Sum(asn => asn.TotalAsnCount); // Annotation: 25% slower
        {
            get
            {
                int count = _asns.Count;
                foreach (Asn asn in _asns)
                {
                    count += asn.AsnsTotalCount;
                }
                return count;
            }
        }
        internal bool IsConstructed =>
            Form.Constructed == _form || Form.Indefinite == _form;
        internal bool Is(Class @class, Form form, uint tag) =>
            @class == _class && IsForm(form) && tag == _tag;
        internal bool Is(Class @class, uint tag) =>
            @class == _class && tag == _tag;
        internal bool Is(Form form, Universal universal) =>
            _class == Class.Universal && IsForm(form) && universal == (Universal)_tag;
        internal bool Is(Form form, IReadOnlySet<Universal> universals) =>
            _class == Class.Universal && IsForm(form) && universals.Contains((Universal)_tag);
        internal bool Is(Form form, params ReadOnlySpan<Universal> universals) =>
            _class == Class.Universal && IsForm(form) && universals.Contains((Universal)_tag);
        internal bool Is(Universal universal) =>
            universal == (Universal)_tag && IsUniversalClassForm();
        internal bool Is(IReadOnlySet<Universal> universals) =>
            universals.Contains((Universal)_tag) && IsUniversalClassForm();
        internal bool Is(params ReadOnlySpan<Universal> universals) =>
            universals.Contains((Universal)_tag) && IsUniversalClassForm();
        private bool IsForm(Form form) =>
            form == _form || form == Form.Constructed && _form == Form.Indefinite;
        private bool IsUniversalClassForm()
        {
            if (_class != Class.Universal)
                return false;
            if (StrictlyPrimitiveTags.Contains((Universal)_tag))
                return _form == Form.Primitive;
            if (StrictlyConstructedTags.Contains((Universal)_tag))
                return _form == Form.Constructed || _form == Form.Indefinite;
            return true;
        }
        private static readonly FrozenSet<Universal> StrictlyPrimitiveTags =
        [
            Universal.EndOfContents, Universal.Boolean, Universal.Integer,
            Universal.Null, Universal.ObjectIdentifier, Universal.Real,
            Universal.Enumerated, Universal.RelativeObjectIdentifier, Universal.Time,
            Universal.Date, Universal.TimeOfDay, Universal.DateTime, Universal.Duration,
            Universal.ObjectIdentifierIRI, Universal.RelativeObjectIdentifierIRI
        ];
        private static readonly FrozenSet<Universal> StrictlyConstructedTags =
        [
            Universal.External,
            Universal.Embedded,
            Universal.Sequence,
            Universal.Set,
            Universal.UnrestrictedCharacterString
        ];
        internal Asn(byte[] octets)
        {
            int offset = 0;
            int length = octets.Length;
            Decode(octets, ref offset, ref length, parent: null);
        }
        internal Asn(ReadOnlySpan<byte> octets) : this(octets.ToArray())
        {
        }
        private Asn(byte[] octets, ref int offset, ref int length, Asn? parent)
        {
            Decode(octets, ref offset, ref length, parent);
        }
        private void Decode(byte[] octets, ref int offset, ref int length, Asn? parent)
        {
            int tlvOffset = offset;
            length = Min(length, octets.Length - offset);
            Item item = new(octets, ref offset, ref length);
            if (item.Valid)
            {
                _class = item.Class;
                _form = item.Form;
                _tag = item.Tag;
                _raw = new(
                    octets.AsMemory(tlvOffset, item.ValueLength + item.ValueOffset - tlvOffset),
                    (ushort)(item.LengthOffset - tlvOffset),
                    (ushort)(item.ValueOffset - item.LengthOffset),
                    tlvOffset);
                _parent = parent;
                bool isBitString = false;
                if (IsConstructed
                || (Is(Form.Primitive, Universal.OctetString) && 1 < item.ValueLength)
                || (isBitString = Is(Form.Primitive, Universal.BitString) && 1 < item.ValueLength && 0 == octets[item.ValueOffset])
                || (true && _class == Class.Context && _form == Form.Primitive && 1 < item.ValueLength))
                {
                    if (isBitString)
                    {
                        item.ValueOffset++;
                        item.ValueLength--;
                    }
                    while (0 < item.ValueLength)
                    {
                        int startValueOffset = item.ValueOffset;
                        Asn asn = new(octets, ref item.ValueOffset, ref item.ValueLength, this);
                        if (item.ValueOffset <= startValueOffset
                        || asn.Class == Class.invalid
                        || asn.Universal == Universal.EndOfContents && 0 < item.ValueLength
                        || asn.IsConstructed && asn.Asns.Count == 0 && !asn.Raw.Value.IsEmpty)
                        {
                            Asns.Clear();
                            break;
                        }
                        Asns.Add(asn);
                    }
                }
            }
            else
            {
                _class = Class.invalid;
                _form = Form.invalid;
                _tag = (uint)Universal.invalid;
                _raw = new(Memory<byte>.Empty, 0, 0, tlvOffset);
            }
        }
        internal void Add(Asn asn)
        {
            _asns.Add(asn);
            asn._parent = this;
        }
        internal ReadOnlySpan<byte> GetAllStringBytes() => GetAllStringBytes((Universal)_tag);
        internal ReadOnlySpan<byte> GetAllStringBytes(Universal universal)
        {
            if (_form == Form.Primitive)
                return _raw.Value.Span;
            byte unusedBits = 0;
            using MemoryStream ms = new();
            AppendAllChildren(universal, ms, ref unusedBits);
            if (universal == Universal.BitString)
            {
                byte[] bytes = new byte[1 + ms.Length];
                bytes[0] = unusedBits;
                ms.Position = 0;
                ms.ReadExactly(bytes.AsSpan(1));
                return bytes;
            }
            return ms.ToArray();
        }
        private void AppendAllChildren(Universal universal, MemoryStream ms, ref byte unusedBits)
        {
            foreach (Asn child in _asns)
            {
                if (child.Is(universal))
                {
                    if (child.Form == Form.Primitive)
                    {
                        ReadOnlySpan<byte> raw = child.Raw.Value.Span;
                        if (universal == Universal.BitString && raw.Length > 0)
                        {
                            unusedBits = raw[0];
                            ms.Write(raw[1..]);
                        }
                        else
                        {
                            ms.Write(raw);
                        }
                    }
                    else
                    {
                        child.AppendAllChildren(universal, ms, ref unusedBits);
                    }
                }
            }
        }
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
        internal static string UtcTimeToString(ReadOnlySpan<byte> span)
        {
            string text = Encoding.ASCII.GetString(span);
            if (DateTimeOffset.TryParseExact(text, UtcTimeFormats, AsnTimeCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
            {
                return dto.LocalDateTime.ToString(CultureInfo.CurrentCulture).WrapInParentheses();
            }
            return $"INVALID UTCTime: '{text}'";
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
        internal static string GeneralizedTimeToString(ReadOnlySpan<byte> span)
        {
            string text = Encoding.ASCII.GetString(span).Replace(',', '.');
            if (DateTimeOffset.TryParseExact(text, GeneralizedTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
            {
                return dto.LocalDateTime.ToString(CultureInfo.CurrentCulture).WrapInParentheses();
            }
            return $"INVALID GeneralizedTime: '{text}'";
        }
        internal static string TimeToString(ReadOnlySpan<byte> span)
        {
            string text = Encoding.ASCII.GetString(span);
            if (!text.Contains('/') && !text.StartsWith('R') && !text.StartsWith('P')
            && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
            {
                return dto.LocalDateTime.ToString(CultureInfo.CurrentCulture).WrapInParentheses();
            }
            return RestrictedStringToString(span);
        }
        internal static string UnixTimeToString(long unixTime) =>
            DateTime.UnixEpoch.AddSeconds(unixTime).ToLocalTime().ToString(CultureInfo.CurrentCulture).WrapInParentheses();
        private static readonly string[] DateFormats =
        [
            "yyyyMMdd",
            "yyyy-MM-dd"
        ];
        internal static string DateToString(ReadOnlySpan<byte> span)
        {
            string text = Encoding.ASCII.GetString(span);
            if (DateOnly.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
                return date.ToString(CultureInfo.CurrentCulture).WrapInParentheses();
            return $"INVALID DATE: '{text}'";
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
        internal static string TimeOfDayToString(ReadOnlySpan<byte> span)
        {
            string text = Encoding.ASCII.GetString(span).Replace(',', '.');
            if (DateTimeOffset.TryParseExact(text, TimeOfDayFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
                return dto.LocalDateTime.ToLongTimeString().WrapInParentheses();
            return $"INVALID TIME-OF-DAY: '{text}'";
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
        internal static string DateTimeToString(ReadOnlySpan<byte> span)
        {
            string text = Encoding.ASCII.GetString(span).Replace(',', '.');
            if (DateTimeOffset.TryParseExact(text, DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset dto))
                return dto.LocalDateTime.ToString(CultureInfo.CurrentCulture).WrapInParentheses();
            return $"INVALID DATE-TIME: '{text}'";
        }
        internal static string DurationToString(ReadOnlySpan<byte> span)
        {
            string text = Encoding.ASCII.GetString(span).Replace(',', '.');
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
                    if (num.IsEmpty || !double.TryParse(num, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double val))
                        return $"INVALID DURATION: '{text}'";
                    string unit = (inTime, c) switch
                    {
                        (false, 'Y') => "Y",    // val == 1 ? "year" : "years",
                        (false, 'M') => "M",    // val == 1 ? "month" : "months",
                        (false, 'W') => "W",    // val == 1 ? "week" : "weeks",
                        (false, 'D') => "D",    // val == 1 ? "day" : "days",
                        (true, 'H') => "h",     // val == 1 ? "hour" : "hours",
                        (true, 'M') => "m",     // val == 1 ? "minute" : "minutes",
                        (true, 'S') => "s",     // val == 1 ? "second" : "seconds",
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
        internal static string UniversalStringToString(ReadOnlySpan<byte> span)
        {
            if (span.Length % 4 != 0)
                return $"INVALID UniversalString: '{span.ToHex()}'H";
            try
            {
                return $"\"{Encoding.GetEncoding(12001).GetString(span)}\"";
            }
            catch (ArgumentException)
            {
                return $"INVALID UniversalString: '{span.ToHex()}'H";
            }
        }
        internal static string BMPStringToString(ReadOnlySpan<byte> span)
        {
            if (span.Length % 2 != 0)
                return $"INVALID BMPString: '{span.ToHex()}'H";
            try
            {
                return $"\"{Encoding.BigEndianUnicode.GetString(span)}\"";
            }
            catch (ArgumentException)
            {
                return $"INVALID BMPString: '{span.ToHex()}'H";
            }
        }
        internal static string UTF8StringToString(ReadOnlySpan<byte> span) => $"\"{Encoding.UTF8.GetString(span)}\"";
        internal static string RestrictedStringToString(ReadOnlySpan<byte> span) => $"\"{Encoding.Latin1.GetString(span)}\"";
        internal static string OctetsToString(ReadOnlySpan<byte> span) =>
               span.Length == 1 && span[0] == 0x00 ? "FALSE"
             : span.Length == 1 && span[0] == 0xFF ? "TRUE"
             : span.All(b => 31 < b && b < 128) ? RestrictedStringToString(span)
             : $"'{span.ToHex()}'H";
        private static int BitStringLength(ReadOnlySpan<byte> span) => span.Length < 2 || span[0] > 7 ? 0 : 8 * (span.Length - 1) - span[0];
        internal static string BitStringToString(ReadOnlySpan<byte> span)
        {
            int length = BitStringLength(span);
            if (length == 0)
            {
                if (span.Length < 1 || span[0] > 7 || (span.Length == 1 && span[0] != 0))
                    return $"INVALID BIT STRING: '{span.ToHex()}'H";
                return "''B";
            }
            Span<byte> bits = new byte[3 + length];
            int i, n, b = 0;
            bits[b++] = (byte)'\'';
            for (i = 1; i < span.Length - 1; i++)
                for (n = 7; n >= 0; n--)
                    bits[b++] = (byte)('0' + (1 & (span[i] >> n)));
            for (n = 7; n >= span[0]; n--)
                bits[b++] = (byte)('0' + (1 & (span[i] >> n)));
            bits[b++] = (byte)'\'';
            bits[b++] = (byte)'B';
            return Encoding.ASCII.GetString(bits);
        }
        internal static string BooleanToString(ReadOnlySpan<byte> span) => span.Length == 1 ? (span[0] != 0) ? "TRUE" : "FALSE" : "INVALID";
        internal static string IntegerToString(ReadOnlySpan<byte> span) => $"({span.ToBigInteger():R})";
        internal static string RealToString(ReadOnlySpan<byte> span)
        {
            if (span.IsEmpty)                       // +0
                return "(0)";
            int offset = 0;
            byte b = span[offset++];
            switch (b & 0b1100_0000)
            {
                case 0b0000_0000:
                    return DecimalRealToString(span);
                case 0b0100_0000:
                    if (span.Length > 1)
                        return $"INVALID REAL: '{span.ToHex()}'H";
                    return b switch
                    {
                        0b0100_0000 => "(+∞)",
                        0b0100_0001 => "(-∞)",
                        0b0100_0010 => "(NaN)",
                        0b0100_0011 => "(-0)",
                        _ => $"INVALID REAL: '{span.ToHex()}'H"
                    };
            }
            if (span.Length < 3)                    // BinaryRealToString
                return $"INVALID REAL: '{span.ToHex()}'H";
            bool negative = (b & 0b0100_0000) != 0;
            int baseF = (b & 0b0011_0000) switch
            {
                0b0000_0000 => 1,                   // Base 2:  2^1
                0b0001_0000 => 3,                   // Base 8:  2^3
                0b0010_0000 => 4,                   // Base 16: 2^4
                _ => 0                              // Reserved
            };
            if (baseF == 0)
                return $"INVALID REAL: '{span.ToHex()}'H";
            int scaleF = (b & 0b0000_1100) >> 2;    // F (0..3)
            b &= 0b0000_0011;
            int length = (b == 0b0000_0011) ? span[offset++] : b + 1;
            if (length == 0 || span.Length <= offset + length)
                return $"INVALID REAL: '{span.ToHex()}'H";
            BigInteger exponent = new(span.Slice(offset, length), false, true);
            BigInteger mantissa = new(span.Slice(offset + length), true, true);
            if (mantissa.IsZero)
                return negative ? "(-0)" : "(0)";
            exponent = exponent * baseF + scaleF;
            if (mantissa.GetBitLength() <= 53 && int.MinValue <= exponent && exponent <= int.MaxValue)
            {
                double d = Math.ScaleB((double)mantissa, (int)exponent);
                if (negative) d = -d;
                if (!double.IsInfinity(d))
                    return d.ToString("G15", CultureInfo.InvariantCulture).WrapInParentheses();
            }
            string sign = negative ? "-" : "";
            return $"({sign}{mantissa}×2{exponent.ToString().ToSuperscript()})";
        }
        private static string DecimalRealToString(ReadOnlySpan<byte> span)
        {
            if (span[0] is not (1 or 2 or 3) || span.Length < 2)
                return $"INVALID REAL: '{span.ToHex()}'H";
            ReadOnlySpan<byte> field = span.Slice(1);
            Span<char> chars = field.Length <= 128 ? stackalloc char[field.Length] : new char[field.Length];
            chars = chars.Slice(0, Encoding.ASCII.GetChars(field, chars));
            chars = chars.TrimStart(' ');
            chars.Replace(',', '.');
            if (double.TryParse(chars, NumberStyles.Float, CultureInfo.InvariantCulture, out double result)
            && !double.IsInfinity(result))
            {
                if (result == 0.0)
                    return BitConverter.DoubleToInt64Bits(result) < 0 ? "(-0)" : "(0)";
                return result.ToString("G15", CultureInfo.InvariantCulture).WrapInParentheses();
            }
            return chars.ToString().WrapInParentheses();
        }
        internal static string OidToString(ReadOnlySpan<byte> span)
        {
            const ulong ASN_DATA_FREE = 0xFE00000000000000;
            const byte ASN_LOOP_FLAG = 0x80;
            const byte ASN_DATA_MASK = 0x7F;
            const byte ASN_DATA_LSHL = 7;
            const byte CCITT = 0;
            const byte ISO = 1;
            const byte JOINT = 2;
            List<ulong> oid = [];
            ulong sid;
            int i = 0;
            while (i < span.Length)
            {
                sid = (ulong)(span[i] & ASN_DATA_MASK);        // Load first subidentifier octet
                while (0 != (span[i++] & ASN_LOOP_FLAG))
                {
                    if (i >= span.Length || 0 != (sid & ASN_DATA_FREE))
                        return $"INVALID Object Identifier: '{span.ToHex()}'H";
                    sid <<= ASN_DATA_LSHL;
                    sid += (ulong)(span[i] & ASN_DATA_MASK);   // Load ext. subidentifier octets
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
        internal static string RelativeOidToString(ReadOnlySpan<byte> span)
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
        private record struct Item
        {
            private readonly bool _valid;
            private readonly Class _class;
            private readonly Form _form;
            private readonly uint _tag;
            internal int ValueOffset;
            internal int LengthOffset;
            internal int ValueLength;
            internal readonly bool Valid
            {
                get => _valid;
            }
            internal readonly Class Class
            {
                get => _valid ? _class : Class.invalid;
            }
            internal readonly Form Form
            {
                get => _valid ? _form : Form.invalid;
            }
            internal readonly uint Tag
            {
                get => _valid ? _tag : (uint)Universal.invalid;
            }
            internal Item(ReadOnlySpan<byte> octets,
                        ref int offset,
                        ref int length)
            {
                const byte ASN_CLAS_MASK = 0xC0;
                const byte ASN_FORM_MASK = 0x20;
                const byte ASN_TAG1_MASK = 0x1F;
                const byte ASN_CLAS_LSHR = 6;
                const byte ASN_FORM_LSHR = 5;
                const byte ASN_LOOP_FLAG = 0x80;
                const byte ASN_DATA_MASK = 0x7F;
                const byte ASN_TAGX_LSHL = 7;
                const byte ASN_LENX_LSHL = 8;
                const uint ASN_TAGX_FREE = 0x01FFFFFF;
                const uint ASN_LENX_FREE = 0x007FFFFF;
                int i, c;
                int ttlLen = Min(offset + length, octets.Length);
                ValueOffset = offset;
                if (ttlLen < ValueOffset + 2)
                    return;
                _class = (Class)((octets[ValueOffset] & ASN_CLAS_MASK) >> ASN_CLAS_LSHR);
                _form = (Form)((octets[ValueOffset] & ASN_FORM_MASK) >> ASN_FORM_LSHR);
                _tag = (uint)(octets[ValueOffset++] & ASN_TAG1_MASK);
                if (ASN_TAG1_MASK == _tag)
                {
                    _tag = 0;
                    do
                    {
                        if (ttlLen <= ValueOffset || ASN_TAGX_FREE < _tag)
                            return;
                        _tag <<= ASN_TAGX_LSHL;
                        _tag += (uint)(octets[ValueOffset] & ASN_DATA_MASK);
                    }
                    while (0 != (octets[ValueOffset++] & ASN_LOOP_FLAG));
                }
                if (ttlLen <= ValueOffset || offset + 128 < ValueOffset)
                    return;
                LengthOffset = ValueOffset;
                ValueLength = octets[ValueOffset++];
                if (ValueLength > ASN_DATA_MASK)
                {
                    c = ValueLength & ASN_DATA_MASK;
                    if (0 < c)
                    {
                        ValueLength = 0;
                        for (i = 0; i < c; i++)
                        {
                            if (ttlLen <= ValueOffset || ASN_LENX_FREE < ValueLength)
                                return;
                            ValueLength <<= ASN_LENX_LSHL;
                            ValueLength += octets[ValueOffset++];
                        }
                    }
                    else if (Form.Constructed == _form)
                    {
                        int subOfs = ValueOffset;
                        int subLen = ttlLen - offset;
                        Item item;
                        do
                        {
                            item = new(octets, ref subOfs, ref subLen);
                        }
                        while (item.Valid && Universal.EndOfContents != (Universal)item.Tag);
                        if (!item.Valid || 0 != item.ValueLength)
                            return;
                        ValueLength = subOfs - ValueOffset;
                        _form = Form.Indefinite;
                    }
                    else
                        return;
                }
                if (ttlLen < ValueOffset + ValueLength)
                    return;
                if (_class == Class.Universal)
                {
                    if (_form == Form.Primitive)
                    {
                        if (StrictlyConstructedTags.Contains((Universal)_tag)
                        || ((Universal)_tag == Universal.Null && ValueLength != 0)
                        || ((Universal)_tag == Universal.Boolean && ValueLength != 1))
                            return;
                    }
                    else if (StrictlyPrimitiveTags.Contains((Universal)_tag))
                        return;
                }
                offset = ValueOffset + ValueLength;
                length = ttlLen - offset;
                _valid = true;
                return;
            }
        }
    }
}
