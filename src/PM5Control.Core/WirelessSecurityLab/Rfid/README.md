# RFID Research Engine

Offline tools for generating and analysing card UIDs. **No direct Proxmark communication** — transport clients will be added later.

## Modules

| File | Description |
|------|-------------|
| `FuzzingStrategy.cs` | Generation strategies (BitFlip, Nibble, Sequential, Pattern, Checksum, Prefix) |
| `UidCandidate.cs` | Single UID candidate representation |
| `UidGenerator.cs` | Candidate generator for selected strategies |
| `UidPatternAnalyzer.cs` | Analyses known UIDs (prefix, entropy, sequence, checksums) |
| `PatternReport.cs` | Analysis output model |
| `ChecksumAnalyzer.cs` | Detect / recompute XOR and LRC checksums |
| `ManufacturerPrefixAnalyzer.cs` | Manufacturer detection from first byte |
| `CandidateScorer.cs` | Scores candidates against a pattern report |
| `EvidenceLog.cs` | Audit trail of generation and analysis operations |

## Usage

```csharp
var generator = new UidGenerator();
var baseUid = new byte[] { 0x04, 0xA7, 0x31, 0x12 };
var candidates = generator.GenerateCandidates(
    baseUid,
    FuzzingStrategy.BitFlip | FuzzingStrategy.ChecksumBrute,
    maxCandidates: 500);

var analyzer = new UidPatternAnalyzer();
var report = analyzer.Analyze(knownUids);

var scorer = new CandidateScorer();
var scored = scorer.ScoreCandidates(candidates, report);

var log = new EvidenceLog();
foreach (var c in candidates)
    log.LogGeneration(c, FuzzingStrategy.BitFlip);
```

## Intentionally deferred

- `Pm3SerialTransport` — serial path to PM5
- `Pm5RfidTestClient` / `IRfidTestClient` — hardware emulation probes
- Full ISO14443-A frame parser
- GUI and session management

These modules stay offline-only so they compile without a transport implementation.


## Generator contract (Phase 6)

- Generation is offline and produces **raw, unvalidated byte candidates**. The legacy `Protocol` property is set to `RAW/UNVALIDATED`; it is not evidence of a valid ISO14443-A UID or a successful RF transaction.
- Candidate limits are enforced while consuming strategies. The public hard limits are 64 input bytes and 10,000 unique candidates; negative or oversized limits and unknown strategy bits are rejected.
- `ChecksumBrute` is retained as a compatibility enum name for `SuffixByteSweep`: it enumerates the final byte and does not calculate a checksum.
- `ManufacturerPrefix` is retained as a compatibility enum name for `PrefixPreserving`: it preserves byte zero but does not identify or validate a manufacturer. Long-input samples are deterministic for the same input.
- Nibble mutations omit unchanged values; pattern generation includes the final valid ascending sequence. Duplicate candidates retain combined strategy provenance in `Source`.
