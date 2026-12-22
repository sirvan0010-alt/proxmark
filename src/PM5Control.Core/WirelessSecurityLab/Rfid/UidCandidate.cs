using System;
using System.Collections.Generic;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    /// <summary>
    /// Candidate value object with defensive byte-array copies at API boundaries.
    /// </summary>
    public sealed record UidCandidate
    {
        private byte[] _uid = Array.Empty<byte>();

        public byte[] Uid
        {
            get => _uid is null ? null! : (byte[])_uid.Clone();
            init => _uid = value is null ? null! : (byte[])value.Clone();
        }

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

            byte[]? xUid = x.Uid;
            byte[]? yUid = y.Uid;
            if (xUid is null || yUid is null) return xUid is null && yUid is null;
            if (xUid.Length != yUid.Length) return false;
            for (int i = 0; i < xUid.Length; i++)
                if (xUid[i] != yUid[i]) return false;
            return true;
        }

        public int GetHashCode(UidCandidate obj)
        {
            if (obj is null) throw new ArgumentNullException(nameof(obj));
            var hash = new HashCode();
            hash.Add(obj.Protocol, StringComparer.Ordinal);
            byte[]? uid = obj.Uid;
            if (uid is not null)
                foreach (byte value in uid) hash.Add(value);
            return hash.ToHashCode();
        }
    }
}