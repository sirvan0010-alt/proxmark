# RFID continuation proposal audit — 2026-12-27

Source reviewed: user-supplied `Vložený text(20261227-163843).txt`.

Baseline reviewed:
- Branch: `feature/rfid-validation-manufacturer-registry`
- Baseline commit: `24f595a12fd8e6dd586ba4fe3f4832ad21012f6d`
- Baseline CI run: `51952789938` — completed successfully.
- This document records a static review only. No local build, unit-test execution, or physical Proxmark/RF test was performed during this review.

## Decision

Do not apply the supplied proposal as a patch. It targets a different object model than the repository currently exposes, contains correctness issues, and includes identity-generation / memory-dump / emulation-command construction paths that are outside the approved safe implementation scope.

Retain the useful ideas as future, separately reviewed work: richer descriptive statistics for observed samples, explicit checksum ambiguity reporting, deterministic evidence timestamps, and stronger tests around immutable snapshots. Do not merge those ideas with credential generation or emulation operations.

## Compatibility blockers

The supplied code is not compatible with the reviewed branch:

- Current `UidCandidate` exposes `Uid`, `Protocol`, `Source`, and `Score`; it does not expose `Identity`, `Data`, or `Model`.
- Current `ChipIdentityFactory` is validation-only. It has no `Create`, `CreateHidH10301`, or identity-rebuilding method.
- Current `ChipData` is constructed with `ReadOnlySpan<byte>` constructor arguments. It does not expose settable `Block0` or `Memory` properties.
- Current `PatternReport` does not expose `PositionCounts`, `HistogramSampleCount`, `DistinctCount`, or the proposed mutable dictionary shape.
- Current `EvidenceEntry.Timestamp` is `DateTime`; the proposal changes it to `DateTimeOffset` and changes `Strategy` to nullable. All callers and serialization contracts would need an explicit migration.
- The proposed test code refers to fixture members and model factories that are not established by the current API. It must not be treated as a compile-ready test suite.

## Findings by section

### 1. PatternReport and position histograms

The proposal's `PositionCounts` is not immutable: a read-only dictionary wrapper would still expose mutable `int[]` values. A correct design would need defensive copies on input and output, or immutable value collections.

The proposed confidence calculation is not a defensible probability estimate. It does not use `prefixLength` in the probability expression, and a probability requires an explicit statistical model and prior assumptions. Keep deterministic measurements such as prefix length, coverage, sample count, and distinct count separate from any explicitly modelled confidence estimate.

### 2. UidPatternAnalyzer

The current analyzer already:
- copies supplied samples before analysis;
- preserves input order;
- uses `BigInteger` for full-width sequence analysis;
- requires at least three samples for sequence detection;
- requires uniform sample lengths and at least two samples for generic XOR/LRC detection;
- reports both checksum relations through `ChecksumDetection` and `ChecksumAmbiguous`.

The proposed test `Analyzer_Single_Sample_Detects_Xor_And_Confidence_Is_NaN` encodes an incorrect expectation. One sample cannot establish a recurring checksum relation. The current analyzer's rejection of that inference is intentional and should remain.

The proposed sequential test should also distinguish a monotonic constant-step observation from evidence of a protocol-level sequence. A mathematical pattern is not proof of protocol semantics.

### 3. CandidateScorer

The proposed scorer changes score normalization to active weights and adds histogram-based candidate ranking. That is a behavioral/API change, not a drop-in fix.

The proposed `PositionFit` uses `counts.Count` as an index upper bound and stops at the first missing key. This only works if keys are guaranteed contiguous from zero. It also labels a normalized cross-entropy transform as a fit score; its meaning and calibration would need explicit documentation and tests.

No histogram-driven candidate-ranking enhancement is applied in this continuation. Keep the existing scorer behavior stable until a separate, safe and evidence-based scoring specification is reviewed.

### 4. HidProxGenerator

Not accepted for implementation. It enumerates new H10301 facility-code/card-number combinations from an existing identity. This is credential identity generation, not passive analysis. It is also incompatible with the current `UidCandidate` and validation-only `ChipIdentityFactory` APIs.

Safe future scope may include read-only parsing and validation of supplied H10301 observations, parity verification, format identification, and synthetic test fixtures that are not converted into operational credentials or device commands.

### 5. ClassicDumpBuilder

Not accepted for implementation. The proposed builder writes a transformed block zero and fills empty sector trailers with transport configuration. This creates a ready-to-load memory image and changes identity-bearing data. It is not merely a passive dump parser.

The implementation also assumes a different `ChipData` API than the current repository. Any future dump work should be limited to read-only parsing, structural validation, integrity reporting, and redacted/synthetic fixtures.

### 6. EmulationMemoryPlan

Not accepted for implementation. It creates operational `hf mf eload` and `hf mf sim` command strings. The proposal itself admits that the relevant command switches were not verified against the actual Iceman CLI help output.

There is also a command-quoting problem: removing quote characters from `dumpFilePath` is not a safe general command-line escaping strategy. A future non-operational planner may describe required inputs and validation prerequisites without emitting executable emulation commands.

### 7. EvidenceLog

The current implementation already returns a point-in-time list snapshot and snapshots the immutable `UidCandidate` fields. The supplied version is incompatible because it expects `candidate.Identity`, `candidate.Data`, and `ChipIdentityFactory.Create`.

Injectable time and UTC `DateTimeOffset` can be useful for deterministic tests, but changing the public timestamp type requires a caller/serialization migration. Also, the supplied test's attempt to mutate `Data.Block0[0]` is invalid for the empty fixture: the returned array is empty, so index zero throws. The author's own note correctly identifies this test defect.

## Recommended next work

1. Keep the current validated checksum behavior and add tests for ambiguous XOR/LRC cases using at least two uniform samples.
2. If position histograms are introduced, make both the map and each histogram immutable by defensive copying; keep them descriptive and separate from candidate-generation workflows.
3. Keep prefix coverage deterministic. Do not expose a probabilistic confidence value without a documented statistical model.
4. Add deterministic clock injection to evidence logging only after checking every caller and serialized representation; preserve compatibility or provide a deliberate migration.
5. Keep HID identity enumeration, identity-derived memory dump construction, and executable emulation-command generation out of this implementation.
6. Re-run the complete CI suite after any future code change. Hardware verification remains a separate step and must not be inferred from CI.

## Verification status

- Static comparison against the GitHub source files: performed.
- Proposal compile check: not performed; proposal is known to have API incompatibilities.
- Unit tests for this proposal: not run.
- Physical Proxmark5 / RF verification: not performed.
- Baseline CI at commit `24f595a12fd8e6dd586ba4fe3f4832ad21012f6d`: success.
