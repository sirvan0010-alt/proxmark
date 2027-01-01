using System;
using System.Collections.Generic;
using System.Linq;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    /// <summary>
    /// Scores supplied candidates without modifying them. Entropy is intentionally
    /// not used as a candidate feature until the report contains per-value histograms.
    /// </summary>
    public sealed class CandidateScorer
    {
        private readonly ChecksumAnalyzer _checksumAnalyzer;

        public CandidateScorer() : this(new ChecksumAnalyzer()) { }

        public CandidateScorer(ChecksumAnalyzer checksumAnalyzer)
        {
            _checksumAnalyzer = checksumAnalyzer ?? throw new ArgumentNullException(nameof(checksumAnalyzer));
        }

        public List<UidCandidate> ScoreCandidates(IEnumerable<UidCandidate> candidates, PatternReport report)
        {
            ArgumentNullException.ThrowIfNull(candidates);
            ArgumentNullException.ThrowIfNull(report);

            byte[] prefix = report.CommonPrefix ?? Array.Empty<byte>();
            var scored = new List<UidCandidate>();

            foreach (UidCandidate? candidate in candidates)
            {
                if (candidate is null) continue;
                byte[] uid = candidate.Uid;
                double score = 0;

                if (prefix.Length > 0 && uid.Length >= prefix.Length)
                {
                    int matches = 0;
                    for (int i = 0; i < prefix.Length; i++)
                        if (uid[i] == prefix[i]) matches++;
                    score += 0.4 * ((double)matches / prefix.Length);
                }

                if (report.DetectedChecksum != ChecksumType.None && uid.Length >= 2)
                {
                    ChecksumDetection detection = _checksumAnalyzer.Detect(uid);
                    bool match = report.ChecksumAmbiguous
                        ? detection.Any
                        : report.DetectedChecksum switch
                        {
                            ChecksumType.Xor => detection.XorMatches,
                            ChecksumType.Lrc => detection.LrcMatches,
                            _ => false
                        };
                    if (match) score += 0.3;
                }

                scored.Add(candidate with { Score = Math.Round(Math.Clamp(score, 0, 0.7), 3) });
            }

            return scored.OrderByDescending(candidate => candidate.Score).ToList();
        }
    }
}