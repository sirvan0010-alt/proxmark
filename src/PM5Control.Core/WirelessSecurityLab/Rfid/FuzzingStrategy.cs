using System;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    [Flags]
    public enum FuzzingStrategy
    {
        None = 0,
        BitFlip = 1 << 0,
        NibbleByteMutation = 1 << 1,
        IncrementalDecremental = 1 << 2,
        PatternBased = 1 << 3,
        // Legacy name: this strategy enumerates the final byte; it does not calculate checksums.
        ChecksumBrute = 1 << 4,
        SuffixByteSweep = ChecksumBrute,
        // Legacy name: this strategy preserves byte zero and does not identify a manufacturer.
        ManufacturerPrefix = 1 << 5,
        PrefixPreserving = ManufacturerPrefix,
        All = BitFlip | NibbleByteMutation | IncrementalDecremental | PatternBased | ChecksumBrute | ManufacturerPrefix
    }
}