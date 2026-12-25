// Copyright (c) 2026 Peter-Michael Hager. All rights reserved.
// Proprietary and confidential. Shared solely for evaluation purposes.
// Intended to be released under an open-source license upon grant approval.

using System.Collections.Frozen;
using System.Globalization;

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
        DepthLimitExceeded = uint.MaxValue - 1,
        invalid = uint.MaxValue
    }

    internal static partial class AsnExtensions
    {
        extension(List<Asn> asns)
        {
            internal int CountAll
            {
                get
                {
                    int count = asns.Count;
                    foreach (Asn asn in asns)
                    {
                        count += asn.Asns.CountAll;
                    }
                    return count;
                }
            }
        }
    }
    internal sealed partial class Asn
    {
        private const int DepthLimit = 250;
        private short _depth;
        private Class _class;
        private Form _form;
        private uint _tag;
        private RawBytes _raw;
        private readonly List<Asn> _asns = [];
        private Asn? _parent;
        private string? _type;
        internal short Depth => _depth;
        internal Class Class => _class;
        internal Form Form => _form;
        internal uint Tag => _tag;
        internal Universal Universal => IsUniversalClassForm() ? (Universal)_tag : Universal.invalid;
        internal RawBytes Raw => _raw;
        internal readonly struct RawBytes(
            ReadOnlyMemory<byte> tlv,
            ushort tagLength,
            ushort lengthLength,
            int offset)
        {
            internal ReadOnlySpan<byte> Tlv => tlv.Span;
            internal ReadOnlySpan<byte> Tag => tlv.Span[..tagLength];
            internal ReadOnlySpan<byte> Length => tlv.Span.Slice(tagLength, lengthLength);
            internal ReadOnlySpan<byte> Value => tlv.Span[(tagLength + lengthLength)..];
            internal int Offset => offset;
        };
        internal List<Asn> Asns => _asns;
        internal Asn? Parent => _parent;
        internal string Type
        {
            get
            {
                return _type ??= _class switch
                {
                    Class.Universal => (Universal)_tag switch
                    {
                        Universal.EndOfContents => "End Of Contents",
                        Universal.Boolean => "BOOLEAN",
                        Universal.Integer => $"INTEGER{_raw.Value.ToBigInteger().GetBitLength().ToString(CultureInfo.InvariantCulture).ToSuperscript()}",
                        Universal.BitString => $"BIT STRING{BitStringLength(ValueOctets).ToString(CultureInfo.InvariantCulture).ToSuperscript()}",
                        Universal.OctetString => $"OCTET STRING{ValueOctets.Length.ToString(CultureInfo.InvariantCulture).ToSuperscript()}",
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
                        Universal.DepthLimitExceeded => "DEPTH LIMIT EXCEEDED",
                        _ => $"[UNIVERSAL {Tag}]"
                    },
                    Class.Application => $"[APPLICATION {Tag}]",
                    Class.Context => _form switch
                    {
                        Form.Primitive => $"[{Tag}] IMPLICIT{_raw.Value.Length.ToString(CultureInfo.InvariantCulture).ToSuperscript()}",
                        Form.Constructed or
                        Form.Indefinite => $"[{Tag}] EXPLICIT",
                        _ => $"[CONTEXT {Tag}]"
                    },
                    Class.Private => $"[PRIVATE {Tag}]",
                    _ => string.Empty
                };
            }
            set => _type = value;
        }
        internal static int BitStringLength(ReadOnlySpan<byte> octets) =>
            octets.Length < 2 || octets[0] > 7 ? 0 : 8 * (octets.Length - 1) - octets[0];
        internal ReadOnlySpan<byte> ValueOctets =>
            _form != Form.Primitive && _class == Class.Universal && UniversalStringTypes.Contains((Universal)_tag)
            ? AllValueOctets((Universal)_tag) : _raw.Value;
        internal ReadOnlySpan<byte> ValueOctetsAs(Universal universal) =>
            _form == Form.Primitive ? _raw.Value : AllValueOctets(universal);
        internal bool Is(Class @class) => @class == _class;
        internal bool Is(Class @class, uint tag) => @class == _class && tag == _tag;
        internal bool Is(Class @class, Form form, uint tag) => _class == @class && IsForm(form) && _tag == tag;
        internal bool Is(Form form) => _form == form; 
        internal bool IsConstructed => _form == Form.Constructed || _form == Form.Indefinite;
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
            _form == form || form == Form.Constructed && _form == Form.Indefinite;
        private bool IsUniversalClassForm()
        {
            if (_class != Class.Universal)
                return false;
            if (UniversalPrimitiveTypes.Contains((Universal)_tag))
                return Is(Form.Primitive);
            if (UniversalConstructedTypes.Contains((Universal)_tag))
                return IsConstructed;
            return true;
        }
        private static readonly FrozenSet<Universal> UniversalPrimitiveTypes =
        [
            Universal.EndOfContents,
            Universal.Boolean,
            Universal.Integer,
            Universal.Null,
            Universal.ObjectIdentifier,
            Universal.Real,
            Universal.Enumerated,
            Universal.RelativeObjectIdentifier,
            Universal.Time,
            Universal.Date,
            Universal.TimeOfDay,
            Universal.DateTime,
            Universal.Duration,
            Universal.ObjectIdentifierIRI,
            Universal.RelativeObjectIdentifierIRI
        ];
        private static readonly FrozenSet<Universal> UniversalStringTypes =
        [
            Universal.BitString,
            Universal.OctetString,
            Universal.ObjectDescriptor,
            Universal.UTF8String,
            Universal.NumericString,
            Universal.PrintableString,
            Universal.T61String,
            Universal.VideotexString,
            Universal.IA5String,
            Universal.UtcTime,
            Universal.GeneralizedTime,
            Universal.GraphicString,
            Universal.VisibleString,
            Universal.GeneralString,
            Universal.UniversalString,
            Universal.BMPString
        ];
        private static readonly FrozenSet<Universal> UniversalConstructedTypes =
        [
            Universal.External,
            Universal.Embedded,
            Universal.Sequence,
            Universal.Set,
            Universal.UnrestrictedCharacterString
        ];
        private byte[] AllValueOctets(Universal universal)
        {
            using MemoryStream valueOctets = new();
            byte unusedBits = 0;
            if (universal == Universal.BitString)
            {
                valueOctets.WriteByte(0);
                AppendSubValueOctets(universal, valueOctets, ref unusedBits);
                byte[] bytes = valueOctets.ToArray();
                bytes[0] = unusedBits;
                return bytes;
            }
            AppendSubValueOctets(universal, valueOctets, ref unusedBits);
            return valueOctets.ToArray();
        }
        private void AppendSubValueOctets(Universal universal, MemoryStream valueOctets, ref byte unusedBits)
        {
            foreach (Asn asn in _asns)
            {
                if (asn.Is(universal))
                {
                    if (asn.Form == Form.Primitive)
                    {
                        ReadOnlySpan<byte> octets = asn.Raw.Value;
                        if (universal == Universal.BitString && octets.Length > 0)
                        {
                            unusedBits = octets[0];
                            valueOctets.Write(octets[1..]);
                        }
                        else
                        {
                            valueOctets.Write(octets);
                        }
                    }
                    else
                    {
                        asn.AppendSubValueOctets(universal, valueOctets, ref unusedBits);
                    }
                }
            }
        }
        private struct Slice(int offset, int length)
        {
            internal int Offset = offset;
            internal int Length = length;
            internal readonly int EndOffset => Offset + Length;
        }
        internal Asn(ReadOnlyMemory<byte> octets)
        {
            Slice item = new(0, octets.Length);
            int depth = 0;
            Decode(octets, ref item, depth);
        }
        private Asn(ReadOnlyMemory<byte> octets, ref Slice item, int depth)
        {
            Decode(octets, ref item, depth);
        }
        private void Decode(ReadOnlyMemory<byte> octets, ref Slice item, int depth)
        {
            int itemOffset = item.Offset;
            _depth = (short)depth++;
            if (item.Length > octets.Length - item.Offset) item.Length = octets.Length - item.Offset;
            if (Header.TryDecode(octets.Span, ref item, out Header header))
            {
                _class = header.Class;
                _form = header.Form;
                _tag = header.Tag;
                _raw = header.CreateRaw(octets, itemOffset);
                if (_depth < DepthLimit)
                {
                    bool isBitString = false;
                    if (IsConstructed
                    || (Is(Form.Primitive, Universal.OctetString) && 1 < header.Value.Length)
                    || (isBitString = Is(Form.Primitive, Universal.BitString) && header.Value.Length > 1 && _raw.Value[0] == 0)
                    || (_class == Class.Context && _form == Form.Primitive && 1 < header.Value.Length))
                    {
                        if (isBitString)
                        {
                            header.Value.Offset++;
                            header.Value.Length--;
                        }
                        while (0 < header.Value.Length)
                        {
                            int startValueOffset = header.Value.Offset;
                            Asn asn = new(octets, ref header.Value, depth)
                            {
                                _parent = this
                            };
                            if (header.Value.Offset <= startValueOffset
                            || asn.Class == Class.invalid
                            || asn.Universal == Universal.EndOfContents && header.Value.Length > 0
                            || asn.IsConstructed && asn.Asns.Count == 0 && !asn.Raw.Value.IsEmpty)
                            {
                                Asns.Clear();
                                break;
                            }
                            Asns.Add(asn);
                        }
                    }
                }
                else if(IsConstructed)
                {
                    _class = Class.Universal;
                    _form = Form.Primitive;
                    _tag = (uint)Universal.DepthLimitExceeded;
                }
            }
            else
            {
                _class = Class.invalid;
                _form = Form.invalid;
                _tag = (uint)Universal.invalid;
                _raw = new(Memory<byte>.Empty, 0, 0, itemOffset);
            }
        }
        internal void Add(Asn asn)
        {
            _asns.Add(asn);
            asn._depth = (short)(_depth + 1);
            asn._parent = this;
        }
        private struct Header
        {
            private const int DepthLimit = 2500;
            private readonly Class _class;
            private readonly Form _form;
            private readonly uint _tag;
            private readonly int _lengthOffset;
            internal Slice Value;
            internal readonly Class Class => _class;
            internal readonly Form Form => _form;
            internal readonly uint Tag => _tag;
            internal static bool TryDecode(ReadOnlySpan<byte> octets, ref Slice item, out Header header)
            {
                int depth = 0;
                header = new(octets, ref item, ref depth);
                return depth <= DepthLimit;
            }
            internal readonly RawBytes CreateRaw(ReadOnlyMemory<byte> octets, int itemOffset)
            {
                return new(octets[itemOffset..Value.EndOffset],     // tlv
                          (ushort)(_lengthOffset - itemOffset),     // tagLength
                          (ushort)(Value.Offset - _lengthOffset),   // lengthLength
                          itemOffset);
            }
            internal Header(ReadOnlySpan<byte> octets, ref Slice item, ref int depth)
            {
                const byte ASN_CLAS_MASK = 0b1100_0000;
                const byte ASN_CLAS_LSHR = 6;
                const byte ASN_FORM_MASK = 0b0010_0000;
                const byte ASN_FORM_LSHR = 5;
                const byte ASN_TAG1_MASK = 0b0001_1111;
                const byte ASN_LOOP_FLAG = 0b1000_0000;
                const byte ASN_DATA_MASK = 0b0111_1111;
                const uint ASN_TAGX_FREE = 0x01FF_FFFF;
                const byte ASN_TAGX_LSHL = 7;
                const uint ASN_LENX_FREE = 0x007F_FFFF;
                const byte ASN_LENX_LSHL = 8;
                int octetsLength = Math.Min(octets.Length, item.EndOffset);
                int thisDepth = ++depth;
                depth = int.MaxValue;
                Value.Offset = item.Offset;
                if (Value.Offset + 2 > octetsLength)
                    return;
                _class = (Class)((octets[Value.Offset] & ASN_CLAS_MASK) >> ASN_CLAS_LSHR);
                _form = (Form)((octets[Value.Offset] & ASN_FORM_MASK) >> ASN_FORM_LSHR);
                _tag = (uint)(octets[Value.Offset++] & ASN_TAG1_MASK);
                if (ASN_TAG1_MASK == _tag)
                {
                    _tag = 0;
                    do
                    {
                        if (Value.Offset >= octetsLength || _tag > ASN_TAGX_FREE)
                            return;
                        _tag <<= ASN_TAGX_LSHL;
                        _tag += (uint)(octets[Value.Offset] & ASN_DATA_MASK);
                    }
                    while (0 != (octets[Value.Offset++] & ASN_LOOP_FLAG));
                }
                if (Value.Offset >= octetsLength || Value.Offset > item.Offset + 128)
                    return;
                _lengthOffset = Value.Offset;
                Value.Length = octets[Value.Offset++];
                if (Value.Length > ASN_DATA_MASK)
                {
                    int c = Value.Length & ASN_DATA_MASK;
                    if (0 < c)
                    {
                        Value.Length = 0;
                        for (int i = 0; i < c; i++)
                        {
                            if (Value.Offset >= octetsLength || Value.Length > ASN_LENX_FREE)
                                return;
                            Value.Length <<= ASN_LENX_LSHL;
                            Value.Length += octets[Value.Offset++];
                        }
                    }
                    else if (Form.Constructed == _form)
                    {
                        Header subHeader;
                        Slice subItem = new(Value.Offset, octetsLength - Value.Offset) ;
                        do
                        {
                            int subDepth = thisDepth;
                            subHeader = new(octets, ref subItem, ref subDepth);
                            if (subDepth > DepthLimit + 1) return;
                        }
                        while (Universal.EndOfContents != (Universal)subHeader.Tag || Class.Universal != subHeader.Class);
                        if (0 != subHeader.Value.Length)
                            return;
                        Value.Length = subItem.Offset - Value.Offset;
                        _form = Form.Indefinite;
                    }
                    else return;
                }
                if (Value.EndOffset > octetsLength)
                    return;
                if (_class == Class.Universal)
                {
                    if (_form == Form.Primitive)
                    {
                        if (UniversalConstructedTypes.Contains((Universal)_tag)
                        || ((Universal)_tag == Universal.Null && Value.Length != 0)
                        || ((Universal)_tag == Universal.Boolean && Value.Length != 1))
                            return;
                    }
                    else if (UniversalPrimitiveTypes.Contains((Universal)_tag))
                        return;
                }
                item.Offset = Value.EndOffset;
                item.Length = octetsLength - item.Offset;
                depth = thisDepth;
                return;
            }
        }
    }
}
