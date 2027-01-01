using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    public enum ChecksumType
    {
        None = 0,
        Xor = 1,
        Lrc = 2,
        Bcc = 3,
        Crc = 4
    }

    /// <summary>Immutable statistics about a set of observed byte sequences.</summary>
    public sealed class PatternReport
    {
        private byte[]? _commonPrefix;
        private IReadOnlyDictionary<int, double> _byteEntropy =
            new ReadOnlyDictionary<int, double>(new Dictionary<int, double>());
        private double _prefixConfidence;
        private int _sampleCount;
        private int _minLength;

        public byte[]? CommonPrefix
        {
            get => _commonPrefix is null ? null : RfidCore.Copy(_commonPrefix);
            init => _commonPrefix = value is null ? null : RfidCore.Copy(value);
        }

        public double PrefixConfidence
        {
            get => _prefixConfidence;
            init
            {
                if (!double.IsFinite(value) || value < 0 || value > 1)
                    throw new ArgumentOutOfRangeException(nameof(value), "PrefixConfidence musí být konečné číslo v rozsahu 0–1.");
                _prefixConfidence = value;
            }
        }

        public IReadOnlyDictionary<int, double> ByteEntropy
        {
            get => _byteEntropy;
            init
            {
                var copy = new Dictionary<int, double>();
                if (value is not null)
                {
                    foreach (var pair in value)
                    {
                        if (pair.Key < 0 || !double.IsFinite(pair.Value) || pair.Value < 0)
                            throw new ArgumentException("ByteEntropy obsahuje neplatný index nebo hodnotu.", nameof(value));
                        copy.Add(pair.Key, pair.Value);
                    }
                }
                _byteEntropy = new ReadOnlyDictionary<int, double>(copy);
            }
        }

        public bool SequentialCorrelationDetected { get; init; }

        private ChecksumType _detectedChecksum;
        public ChecksumType DetectedChecksum
        {
            get => _detectedChecksum;
            init
            {
                if (!Enum.IsDefined(value))
                    throw new ArgumentOutOfRangeException(nameof(value));
                _detectedChecksum = value;
            }
        }

        public byte? ChecksumPosition { get; init; }

        private int? _checksumIndex;
        public int? ChecksumIndex
        {
            get => _checksumIndex;
            init
            {
                if (value is < 0)
                    throw new ArgumentOutOfRangeException(nameof(value));
                _checksumIndex = value;
            }
        }

        public bool ChecksumAmbiguous { get; init; }

        public int SampleCount
        {
            get => _sampleCount;
            init
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
                _sampleCount = value;
            }
        }

        public int MinLength
        {
            get => _minLength;
            init
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
                _minLength = value;
            }
        }
    }
}