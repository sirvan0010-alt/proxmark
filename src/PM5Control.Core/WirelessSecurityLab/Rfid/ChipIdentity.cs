using System;
using System.Collections.Generic;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    public enum RfidProtocol
    {
        Unknown = 0,
        Iso14443A = 1,
        Em4100 = 2,
        HidProx = 3
    }

    public enum ChipModel
    {
        Unknown = 0,
        MifareClassic1K = 1,
        MifareClassic4K = 2,
        MifareUltralight = 3,
        Em4100 = 4,
        HidProxH10301 = 5,
        RawUid = 6,
        // Explicit variants appended to preserve existing serialized enum values.
        MifareUltralightEv1_48 = 7,
        MifareUltralightEv1_128 = 8,
        MifareUltralightC = 9,
        MifareUltralightNano = 10
    }

    /// <summary>
    /// Immutable snapshot of observed chip-identification fields.
    /// Byte arrays are copied on input and output. No values are inferred.
    /// </summary>
    public sealed class ChipIdentity : IEquatable<ChipIdentity>
    {
        private readonly byte[] _uid;
        private readonly byte[] _atqa;

        public ChipIdentity(
            ChipModel model = ChipModel.Unknown,
            RfidProtocol protocol = RfidProtocol.Unknown,
            ReadOnlySpan<byte> uid = default,
            ReadOnlySpan<byte> atqa = default,
            byte? sak = null,
            string? wiegandFormat = null,
            int? facilityCode = null,
            int? cardNumber = null)
        {
            Model = model;
            Protocol = protocol;
            _uid = RfidCore.Copy(uid);
            _atqa = RfidCore.Copy(atqa);
            Sak = sak;
            WiegandFormat = wiegandFormat ?? string.Empty;
            FacilityCode = facilityCode;
            CardNumber = cardNumber;
        }

        public ChipModel Model { get; }
        public RfidProtocol Protocol { get; }
        public byte[] Uid => RfidCore.Copy(_uid);
        public byte[] Atqa => RfidCore.Copy(_atqa);
        public byte? Sak { get; }
        public string WiegandFormat { get; }
        public int? FacilityCode { get; }
        public int? CardNumber { get; }
        public string Hex => Convert.ToHexString(_uid);
        public int BitLength => checked(_uid.Length * 8);

        internal ReadOnlySpan<byte> UidSpan => _uid;
        internal ReadOnlySpan<byte> AtqaSpan => _atqa;

        public bool Equals(ChipIdentity? other)
        {
            return other is not null &&
                   Model == other.Model &&
                   Protocol == other.Protocol &&
                   Sak == other.Sak &&
                   FacilityCode == other.FacilityCode &&
                   CardNumber == other.CardNumber &&
                   StringComparer.Ordinal.Equals(WiegandFormat, other.WiegandFormat) &&
                   _uid.AsSpan().SequenceEqual(other._uid) &&
                   _atqa.AsSpan().SequenceEqual(other._atqa);
        }

        public override bool Equals(object? obj) => obj is ChipIdentity other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Model);
            hash.Add(Protocol);
            hash.Add(Sak);
            hash.Add(FacilityCode);
            hash.Add(CardNumber);
            hash.Add(WiegandFormat, StringComparer.Ordinal);
            foreach (byte value in _uid) hash.Add(value);
            foreach (byte value in _atqa) hash.Add(value);
            return hash.ToHashCode();
        }
    }
}