using System;
using System.Collections.Generic;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    /// <summary>
    /// Immutable candidate payload with defensive UID copies. Score is immutable
    /// metadata; Source and Score are intentionally excluded from value equality.
    /// </summary>
    public sealed record UidCandidate
    {
        private byte[] _uid = Array.Empty<byte>();
        private double _score;

        public byte[] Uid
        {
            get => RfidCore.Copy(_uid);
            init => _uid = RfidCore.Copy(value);
        }

        private string _protocol = "Unknown";
        public string Protocol
        {
            get => _protocol;
            init => _protocol = value ?? "Unknown";
        }

        public int BitLength => checked(_uid.Length * 8);
        public string Hex => Convert.ToHexString(_uid);

        private string _source = "Observed";
        public string Source
        {
            get => _source;
            init => _source = value ?? "Observed";
        }

        public double Score
        {
            get => _score;
            init
            {
                if (!double.IsFinite(value) || value < 0 || value > 1)
                    throw new ArgumentOutOfRangeException(nameof(value), "Score musí být konečné číslo v rozsahu 0–1.");
                _score = value;
            }
        }

        public bool Equals(UidCandidate? other)
        {
            return other is not null &&
                   StringComparer.Ordinal.Equals(Protocol, other.Protocol) &&
                   _uid.AsSpan().SequenceEqual(other._uid);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Protocol, StringComparer.Ordinal);
            foreach (byte value in _uid) hash.Add(value);
            return hash.ToHashCode();
        }
    }

    public sealed class UidEqualityComparer : IEqualityComparer<UidCandidate>
    {
        public static UidEqualityComparer Instance { get; } = new();

        public bool Equals(UidCandidate? x, UidCandidate? y) =>
            ReferenceEquals(x, y) || (x is not null && x.Equals(y));

        public int GetHashCode(UidCandidate obj)
        {
            ArgumentNullException.ThrowIfNull(obj);
            return obj.GetHashCode();
        }
    }
}