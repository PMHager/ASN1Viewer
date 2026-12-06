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
            internal ReadOnlySpan<byte> Tlv => tlv.Span;
            internal ReadOnlySpan<byte> Tag => tlv.Span[..tagLength];
            internal ReadOnlySpan<byte> Length => tlv.Span.Slice(tagLength, lengthLength);
            internal ReadOnlySpan<byte> Value => tlv.Span[(tagLength + lengthLength)..];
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
                    _type = _class switch
                    {
                        Class.Universal => (Universal)_tag switch
                        {
                            Universal.EndOfContents => "End Of Contents",
                            Universal.Boolean => "BOOLEAN",
                            Universal.Integer => $"INTEGER{_raw.Value.ToBigInteger().GetBitLength().ToString(CultureInfo.InvariantCulture).ToSuperscript()}",
                            Universal.BitString => $"BIT STRING{BitStringLength(ValueOctets).ToString().ToSuperscript()}",
                            Universal.OctetString => $"OCTET STRING{ValueOctets.Length.ToString().ToSuperscript()}",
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
                            _ => $"[UNIVERSAL {Tag}]"
                        },
                        Class.Application => $"[APPLICATION {Tag}]",
                        Class.Context => _form switch
                        {
                            Form.Primitive => $"[{Tag}] IMPLICIT{_raw.Value.Length.ToString().ToSuperscript()}",
                            Form.Constructed or 
                            Form.Indefinite => $"[{Tag}] EXPLICIT",
                            _ => $"[CONTEXT {Tag}]"
                        },
                        Class.Private => $"[PRIVATE {Tag}]",
                        _ => string.Empty
                    };
                }
                return _type;
            }
            set => _type = value;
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
        internal ReadOnlySpan<byte> ValueOctets =>
            _form != Form.Primitive && _class == Class.Universal && UniversalStringTypes.Contains((Universal)_tag)
            ? AllValueOctets((Universal)_tag) : _raw.Value;
        internal ReadOnlySpan<byte> ValueOctetsAs(Universal universal) =>
            _form == Form.Primitive ? _raw.Value : AllValueOctets(universal);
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
            if (UniversalPrimitiveTypes.Contains((Universal)_tag))
                return _form == Form.Primitive;
            if (UniversalConstructedTypes.Contains((Universal)_tag))
                return _form == Form.Constructed || _form == Form.Indefinite;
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
            if (length > octets.Length - offset) length = octets.Length - offset;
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
                        || asn.Universal == Universal.EndOfContents && item.ValueLength > 0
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
        private byte[] AllValueOctets(Universal universal)
        {
            using MemoryStream ms = new();
            byte unusedBits = 0;
            if (universal == Universal.BitString)
            {
                ms.WriteByte(0);
                AppendChildValueOctets(universal, ms, ref unusedBits);
                byte[] bytes = ms.ToArray();
                bytes[0] = unusedBits;
                return bytes;
            }
            AppendChildValueOctets(universal, ms, ref unusedBits);
            return ms.ToArray();
        }
        private void AppendChildValueOctets(Universal universal, MemoryStream ms, ref byte unusedBits)
        {
            foreach (Asn child in _asns)
            {
                if (child.Is(universal))
                {
                    if (child.Form == Form.Primitive)
                    {
                        ReadOnlySpan<byte> octets = child.Raw.Value;
                        if (universal == Universal.BitString && octets.Length > 0)
                        {
                            unusedBits = octets[0];
                            ms.Write(octets[1..]);
                        }
                        else
                        {
                            ms.Write(octets);
                        }
                    }
                    else
                    {
                        child.AppendChildValueOctets(universal, ms, ref unusedBits);
                    }
                }
            }
        }
        private static int BitStringLength(ReadOnlySpan<byte> octets) => octets.Length < 2 || octets[0] > 7 ? 0 : 8 * (octets.Length - 1) - octets[0];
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
                int ttlLen = (octets.Length < offset + length) ? octets.Length : offset + length;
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
                        if (UniversalConstructedTypes.Contains((Universal)_tag)
                        || ((Universal)_tag == Universal.Null && ValueLength != 0)
                        || ((Universal)_tag == Universal.Boolean && ValueLength != 1))
                            return;
                    }
                    else if (UniversalPrimitiveTypes.Contains((Universal)_tag))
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
