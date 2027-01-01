using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    /// <summary>Analyzes statistics of supplied observations; it does not generate candidates.</summary>
    public sealed class UidPatternAnalyzer
    {
        public PatternReport Analyze(IEnumerable<byte[]> knownUids)
        {
            ArgumentNullException.ThrowIfNull(knownUids);

            var samples = new List<byte[]>();
            foreach (byte[]? sample in knownUids)
            {
                if (sample is null)
                    throw new ArgumentException("Vzorek nesmí být null.", nameof(knownUids));
                samples.Add(RfidCore.Copy(sample));
            }

            if (samples.Count == 0)
                return new PatternReport();

            byte[]? prefix = FindCommonPrefix(samples);
            Dictionary<int, double> entropy = CalculateByteEntropy(samples);
            bool sequential = DetectSequential(samples);
            ChecksumDetection checksum = DetectChecksum(samples);
            int minLength = samples.Min(sample => sample.Length);
            int? checksumIndex = checksum.Any && samples[0].Length >= 2 ? samples[0].Length - 1 : null;
            double prefixConfidence = prefix is { Length: > 0 } && minLength > 0
                ? (double)prefix.Length / minLength
                : 0.0;

            return new PatternReport
            {
                CommonPrefix = prefix,
                PrefixConfidence = prefixConfidence,
                ByteEntropy = entropy,
                SequentialCorrelationDetected = sequential,
                DetectedChecksum = checksum.Primary,
                ChecksumAmbiguous = checksum.Ambiguous,
                ChecksumIndex = checksumIndex,
                ChecksumPosition = checksumIndex is >= 0 and <= byte.MaxValue ? (byte?)checksumIndex.Value : null,
                SampleCount = samples.Count,
                MinLength = minLength
            };
        }

        private static byte[]? FindCommonPrefix(IReadOnlyList<byte[]> samples)
        {
            int minLength = samples.Min(sample => sample.Length);
            if (minLength == 0) return null;

            int common = 0;
            for (; common < minLength; common++)
            {
                byte value = samples[0][common];
                bool allMatch = true;
                for (int i = 1; i < samples.Count; i++)
                {
                    if (samples[i][common] == value) continue;
                    allMatch = false;
                    break;
                }
                if (!allMatch) break;
            }

            return common == 0 ? null : samples[0].AsSpan(0, common).ToArray();
        }

        private static Dictionary<int, double> CalculateByteEntropy(IReadOnlyList<byte[]> samples)
        {
            var result = new Dictionary<int, double>();
            int maxLength = samples.Max(sample => sample.Length);

            for (int position = 0; position < maxLength; position++)
            {
                var counts = new Dictionary<byte, int>();
                int observed = 0;
                foreach (byte[] sample in samples)
                {
                    if (sample.Length <= position) continue;
                    counts.TryGetValue(sample[position], out int count);
                    counts[sample[position]] = count + 1;
                    observed++;
                }

                if (observed == 0) continue;
                double entropy = 0;
                foreach (int count in counts.Values)
                {
                    double probability = (double)count / observed;
                    entropy -= probability * Math.Log2(probability);
                }
                result[position] = entropy;
            }

            return result;
        }

        private static bool DetectSequential(IReadOnlyList<byte[]> samples)
        {
            // Two samples cannot establish a recurring sequential pattern.
            if (samples.Count < 3) return false;
            int length = samples[0].Length;
            if (length == 0 || samples.Any(sample => sample.Length != length)) return false;

            BigInteger previous = new(samples[0], isUnsigned: true, isBigEndian: true);
            BigInteger difference = BigInteger.Zero;

            for (int i = 1; i < samples.Count; i++)
            {
                BigInteger current = new(samples[i], isUnsigned: true, isBigEndian: true);
                BigInteger currentDifference = current - previous;
                if (i == 1)
                {
                    if (currentDifference.IsZero) return false;
                    difference = currentDifference;
                }
                else if (currentDifference != difference)
                {
                    return false;
                }
                previous = current;
            }

            return true;
        }

        private static ChecksumDetection DetectChecksum(IReadOnlyList<byte[]> samples)
        {
            if (samples.Count < 2) return default;
            int length = samples[0].Length;
            if (length < 2 || samples.Any(sample => sample.Length != length)) return default;

            bool xorMatches = true;
            bool lrcMatches = true;
            foreach (byte[] sample in samples)
            {
                byte xor = 0;
                int sum = 0;
                for (int i = 0; i < length - 1; i++)
                {
                    xor ^= sample[i];
                    sum += sample[i];
                }
                xorMatches &= xor == sample[^1];
                lrcMatches &= unchecked((byte)(-sum)) == sample[^1];
                if (!xorMatches && !lrcMatches) break;
            }

            return new ChecksumDetection(xorMatches, lrcMatches);
        }
    }
}