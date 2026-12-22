using System;
using System.Collections.Generic;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    public sealed record UidCandidate
    {
        public byte[] Uid { get; init; } = Array.Empty<byte>();
        public string Protocol { get; init; } = "Unknown";
        public int BitLength => Uid.Length * 8;
        public string Hex => Convert.ToHexString(Uid);
        public string Source { get; init; } = "Generated";
        public double Score { get; set; }
    }

    public sealed class UidEqualityComparer : IEqualityComparer<UidCandidate>
    {
        public bool Equals(UidCandidate? x, UidCandidate? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null) return false;
            if (!StringComparer.Ordinal.Equals(x.Protocol, y.Protocol)) return false;
            if (x.Uid is null || y.Uid is null) return x.Uid is null && y.Uid is null;
            if (x.Uid.Length != y.Uid.Length) return false;
            for (int i = 0; i < x.Uid.Length; i++)
                if (x.Uid[i] != y.Uid[i]) return false;
            return true;
        }

        public int GetHashCode(UidCandidate obj)
        {
            if (obj is null) throw new ArgumentNullException(nameof(obj));
            var hash = new HashCode();
            hash.Add(obj.Protocol, StringComparer.Ordinal);
            if (obj.Uid is not null)
                foreach (byte value in obj.Uid) hash.Add(value);
            return hash.ToHashCode();
        }
    }
}