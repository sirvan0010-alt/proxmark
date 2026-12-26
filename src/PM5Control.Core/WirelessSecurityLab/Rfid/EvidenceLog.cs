using System;
using System.Collections.Generic;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    public sealed class EvidenceLog
    {
        private readonly List<EvidenceEntry> _entries = new();
        private readonly object _lock = new();

        public void LogGeneration(UidCandidate candidate, FuzzingStrategy strategy)
        {
            ArgumentNullException.ThrowIfNull(candidate);
            lock (_lock)
            {
                _entries.Add(new EvidenceEntry
                {
                    Timestamp = DateTime.UtcNow,
                    Candidate = Snapshot(candidate),
                    Strategy = strategy,
                    EventType = "Generation"
                });
            }
        }

        public void LogAnalysis(PatternReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            lock (_lock)
            {
                byte[]? prefix = report.CommonPrefix;
                _entries.Add(new EvidenceEntry
                {
                    Timestamp = DateTime.UtcNow,
                    EventType = "Analysis",
                    Details = "prefix=" + (prefix is null ? "(none)" : Convert.ToHexString(prefix)) +
                              ", checksum=" + report.DetectedChecksum +
                              ", sequential=" + report.SequentialCorrelationDetected +
                              ", prefixConfidence=" + report.PrefixConfidence.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                });
            }
        }

        public void LogExplicitEmulation(byte[] uid, string mode)
        {
            ArgumentNullException.ThrowIfNull(uid);
            ArgumentNullException.ThrowIfNull(mode);
            lock (_lock)
            {
                _entries.Add(new EvidenceEntry
                {
                    Timestamp = DateTime.UtcNow,
                    Candidate = new UidCandidate { Uid = uid, Protocol = "Unknown", Source = "LegacyLog" },
                    EventType = "ExplicitEmulation",
                    Details = "Mode: " + mode
                });
            }
        }

        /// <summary>Returns a point-in-time snapshot, not a live read-only view.</summary>
        public IReadOnlyList<EvidenceEntry> GetEvidence()
        {
            lock (_lock) return Array.AsReadOnly(_entries.ToArray());
        }

        public void Clear()
        {
            lock (_lock) _entries.Clear();
        }

        private static UidCandidate Snapshot(UidCandidate candidate) => new()
        {
            Uid = candidate.Uid,
            Protocol = candidate.Protocol,
            Source = candidate.Source,
            Score = candidate.Score
        };
    }

    public sealed record EvidenceEntry
    {
        public DateTime Timestamp { get; init; }
        public UidCandidate? Candidate { get; init; }
        public FuzzingStrategy Strategy { get; init; }
        public string EventType { get; init; } = string.Empty;
        public string? Details { get; init; }
    }
}