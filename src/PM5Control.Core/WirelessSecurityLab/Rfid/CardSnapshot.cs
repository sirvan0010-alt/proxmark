using System;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    /// <summary>Provenance metadata for an observation; it is not proof of authenticity.</summary>
    public sealed record CaptureProvenance
    {
        public string Source { get; init; } = "Unknown";
        public string Reader { get; init; } = string.Empty;
        public DateTimeOffset? CapturedAt { get; init; }
    }

    /// <summary>
    /// Immutable logical snapshot. A null Identity or Provenance is representable
    /// so that validators can report malformed/imported records instead of crashing.
    /// </summary>
    public sealed record CardSnapshot
    {
        public ChipIdentity? Identity { get; init; }
        public ChipData? Data { get; init; }
        public CaptureProvenance? Provenance { get; init; }
    }
}