using System;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    /// <summary>
    /// Immutable container for observed memory fragments. Empty arrays mean
    /// that the corresponding data was not supplied; they do not mean zeroed memory.
    /// </summary>
    public sealed class ChipData : IEquatable<ChipData>
    {
        private readonly byte[] _block0;
        private readonly byte[] _memory;

        public static ChipData Empty { get; } = new();

        public ChipData(ReadOnlySpan<byte> block0 = default, ReadOnlySpan<byte> memory = default)
        {
            _block0 = RfidCore.Copy(block0);
            _memory = RfidCore.Copy(memory);
        }

        public byte[] Block0 => RfidCore.Copy(_block0);
        public byte[] Memory => RfidCore.Copy(_memory);
        public bool HasBlock0 => _block0.Length != 0;
        public bool HasMemory => _memory.Length != 0;

        internal ReadOnlySpan<byte> Block0Span => _block0;
        internal ReadOnlySpan<byte> MemorySpan => _memory;

        public bool Equals(ChipData? other) =>
            other is not null &&
            _block0.AsSpan().SequenceEqual(other._block0) &&
            _memory.AsSpan().SequenceEqual(other._memory);

        public override bool Equals(object? obj) => obj is ChipData other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (byte value in _block0) hash.Add(value);
            hash.Add(-1);
            foreach (byte value in _memory) hash.Add(value);
            return hash.ToHashCode();
        }
    }
}