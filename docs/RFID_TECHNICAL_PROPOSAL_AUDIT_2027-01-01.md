# RFID technical proposal audit — 2027-01-01

## Source and verification boundary

Source reviewed: user-supplied `Vložený text(20270101-003618).txt` (1,133 lines), containing proposed C# implementations and tests for the seven areas below.

Repository: `sirvan0010-alt/proxmark`
Review branch: `feature/rfid-validation-manufacturer-registry`
Review baseline: `17a3264a838797a018772b5abc4424a899224c5d`
Related PR: [#18](https://github.com/sirvan0010-alt/proxmark/pull/18)

This is a static review of the supplied text against its own code and the previously recorded repository audit. It is not a successful build, test run, command execution or physical-device verification. The supplied proposal explicitly says it was not compiled or run. The current PR baseline CI run 52139224517 succeeded for the baseline commit only; that result does not validate this new proposal.

## Executive disposition

Do not merge the supplied proposal as a single patch. It combines descriptive analysis, statistical ranking, credential-identity generation, memory-image construction and executable emulation command generation. These concerns must be separated.

The audit is not a blanket rejection of the files. It defines a work queue:
- descriptive analysis and evidence handling: eligible for redesign and implementation after API compatibility and correctness fixes;
- passive format parsing and structural/integrity validation: eligible for read-only implementation;
- synthetic-only fixtures: eligible when they cannot be converted into operational credentials or device actions;
- generation of access-control identities from observed credentials, identity-derived ready-to-load memory images, and executable emulation commands: not part of the accepted implementation scope.

## File-by-file findings

### 1. PatternReport.cs

**Disposition:** redesign; descriptive report can be implemented.

Findings:
- The class is documented as immutable, but `CommonPrefix` is a mutable byte array, `ByteEntropy` and `PositionCounts` are mutable dictionaries, and every `int[]` histogram remains mutable. `init` prevents property reassignment after construction; it does not make referenced objects immutable.
- The report accepts inconsistent states: histogram sample count can disagree with actual histogram totals; histogram arrays can have lengths other than 256; indices can be negative or non-contiguous; entropy can be NaN, infinite or outside its expected range.
- `PrefixConfidence` is not a defensible probability as currently defined. Its formula depends on distinct sample count but not prefix length, and no statistical model or assumptions are documented. Do not publish it as confidence until a model is justified and tested.
- `ChecksumPosition` is a byte while `ChecksumIndex` is an int; the two can disagree and the byte field truncates the conceptual index domain.

Recommended safe work:
- make the report deeply immutable through defensive copies or immutable collections;
- validate histogram shape, counts and finite entropy values;
- retain deterministic measurements (prefix length, coverage, sample count, distinct count);
- remove or rename probabilistic confidence until a documented statistical model exists;
- use one canonical checksum index representation.

### 2. UidPatternAnalyzer.cs

**Disposition:** read-only analysis is eligible after corrections.

Findings:
- The analyzer stores the caller's byte-array references in its local list rather than copying each sample. A caller or concurrent producer can mutate those arrays during analysis, making results unstable or internally inconsistent. Copy inputs at the boundary.
- `DetectChecksum` allows one sample. The included test deliberately expects a single sample to establish XOR; that is a single coincidence, not evidence of a recurring checksum rule. Require at least two suitable observations, and report ambiguity explicitly.
- The XOR/LRC loop uses all samples and returns None when both hypotheses fail; if both pass, it marks ambiguity and selects XOR as the primary enum. Preserve both match flags in the report rather than making downstream code infer the alternative.
- `ComputePrefixConfidence` ignores prefix length in its probability expression and can approach 1.0 solely as the number of distinct samples increases. The probability interpretation is unsupported.
- Sequential detection correctly requires uniform lengths and at least three distinct values, but a constant numeric step is only a descriptive correlation; it does not prove a protocol counter or identifier semantics.
- `ToUInt64` ends with a redundant `v == 0 ? 0 : v` expression.
- The use of a `HashSet<byte[]>` is only content-based because it relies on the custom comparer; that comparer must be tested for equal-content arrays and hash consistency.

Recommended safe work:
- snapshot inputs before analysis;
- require a minimum sample count for checksum inference;
- expose XOR and LRC match state separately;
- keep sequential detection explicitly descriptive;
- add tests for duplicate samples, mixed lengths, mutation after call, ambiguous checksum, single-sample rejection, empty input and large identifiers.

### 3. CandidateScorer.cs

**Disposition:** descriptive scoring can be redesigned; do not treat as a drop-in replacement.

Findings:
- The constructor checks negative weights but does not reject NaN or infinity. NaN bypasses the negative check and can propagate into the final score; infinite weights can produce undefined normalization.
- Score normalization changes to the sum of active weights. This is a material behaviour change and must be versioned/documented rather than silently substituted.
- `PositionFit` uses `counts.Count` as though it were the largest valid position index and breaks at the first missing key. That assumes contiguous keys starting at zero. Iterate actual positions or validate the invariant.
- Histogram arrays and sample count are trusted without checking that each histogram has 256 non-negative counts and that totals match the declared sample count.
- The Laplace-smoothed cross-entropy transform is a heuristic ranking score, not a calibrated probability. Its direction and interpretation need tests and documentation.
- A candidate shorter than the common prefix receives a zero prefix score but still consumes the full prefix weight. This may be intentional, but should be an explicit scoring policy.
- Candidate identity nullability/validity is not checked at the scorer boundary.

Recommended safe work:
- reject non-finite weights and invalid sums;
- validate report invariants before scoring;
- define behaviour for sparse histograms and shorter candidates;
- label the output as a heuristic score, not probability/confidence;
- add deterministic tests for weight edge cases and normalization changes.

### 4. HidProxGenerator.cs

**Disposition:** do not implement operational identity enumeration.

The proposed class enumerates new HID H10301 facility-code/card-number combinations from an existing identity. This is not passive format analysis; it creates access-control credential identities. The generated candidates are then represented as normal candidates, which makes the operational boundary unclear.

Safe replacement scope:
- parse a user-supplied observation;
- validate H10301 field widths and parity on supplied data;
- identify format and report observed fields;
- use clearly synthetic, non-deployable fixtures for unit tests;
- never enumerate alternative credentials from a real observed identity or provide a path from synthetic test values to live reader/emulator actions.

The current proposal's generation tests are therefore not accepted as implementation acceptance tests.

### 5. ClassicDumpBuilder.cs

**Disposition:** do not implement a ready-to-load identity-derived dump builder; read-only dump inspection is eligible.

Technical findings:
- `WriteBlock0` writes SAK and ATQA into bytes 5–7 of the MIFARE Classic manufacturer block. ATQA and SAK are anticollision response values, not fields to insert into those manufacturer-memory bytes. The proposal overwrites observed manufacturer bytes and constructs a block-0 image with an incorrect layout.
- The method copies only source bytes 8–15 after overwriting bytes 5–7, so it does not preserve the full observed manufacturer block.
- The builder fills empty sector trailers with transport keys/access configuration and creates a complete memory image intended for loading. This is operational memory-image construction, not read-only validation.
- `ClassicDump` stores the constructor's byte array without cloning it. The constructor is internal, but a deep immutability claim still needs a defensive copy or a clearly documented ownership transfer.
- The 4K trailer test contradicts the implementation: for block 143 (`128 + 15`), `IsTrailerBlock` returns true because `(143 - 128) % 16 == 15`; the test expects false. That test should fail if executed.
- The BCC calculation is only appropriate for the specific 4-byte UID case enforced by the method; do not generalize it to cascade UIDs.

Safe replacement scope:
- parse an existing dump without changing its bytes;
- validate exact size, block alignment, sector/trailer positions and structural integrity;
- report manufacturer-block bytes separately from ATQA/SAK observed over the RF protocol;
- use synthetic fixtures for validation;
- do not create or populate a ready-to-load emulator image.

### 6. EmulationMemoryPlan.cs

**Disposition:** no executable emulation-command builder.

Findings:
- The proposal itself marks the `hf mf eload` and `hf mf sim` option shapes as unverified. Command names/descriptions alone do not prove the switches.
- `dumpFilePath.Replace("\\\"","")` removes quote characters rather than applying correct platform/CLI argument escaping. It is not a safe general quoting strategy and can alter a legitimate path.
- The generated strings are executable `hf mf eload` and `hf mf sim` commands, directly connecting the proposed identity/dump generation to emulation.
- The `dump` argument is used only for its model. The builder does not verify that the path points to the supplied dump, that the file exists, or that its contents match the `ClassicDump` object.
- The plan derives a firmware type integer and option names without verified source evidence. Do not promote these assumptions to a command contract.
- The test only checks expected strings; it does not validate command semantics or safety.

Safe replacement scope:
- return a non-executable validation report listing model, dump size, required evidence and missing prerequisites;
- keep command names and option metadata as source-backed documentation only;
- do not generate or dispatch emulator commands.

### 7. EvidenceLog.cs and EvidenceEntry

**Disposition:** evidence logging is eligible after deep-snapshot and migration review.

Findings:
- `candidate with { }` is a shallow record copy. It is safe only if all nested identity/data objects are themselves deeply immutable. Verify that contract rather than assuming it.
- `GetEvidence` similarly clones the record and candidate, but not arbitrary mutable nested state.
- `LogAnalysis` serializes a subset of report information into a string, losing the structured histogram/checksum evidence needed for later re-analysis.
- `DateTimeOffset` UTC and injected clock are useful for deterministic tests, but changing from `DateTime` requires caller and serialization migration.
- `Strategy` becoming nullable is also a public schema change and needs a versioned migration.
- `LogExplicitEmulation` is an operationally oriented event path; preserve audit records for already-performed authorized actions, but do not couple evidence logging to an emulator command runner.
- The final test dereferences `Data.Block0[0]` on a fixture whose Block0 is empty; it will throw `IndexOutOfRangeException`. The source text itself acknowledges this and suggests a corrected non-empty fixture.

Recommended safe work:
- preserve point-in-time deep snapshots;
- inject a clock while preserving a deliberate timestamp schema;
- retain structured analysis fields in evidence records;
- test mutation of original input and returned snapshots;
- separate evidence recording from operational execution.

## Test suite review

The supplied tests were not run. Static inspection identifies at least these test defects:
1. `Dump_4K_Uses_Large_Sector_Trailers` expects block 143 to be non-trailer although the implementation returns true.
2. `Evidence_Is_Snapshot_And_NaN_Confidence_Is_Text` indexes an empty Block0 array and throws.
3. `Analyzer_Single_Sample_Detects_Xor_And_Confidence_Is_NaN` encodes a checksum inference from one sample; this is a design flaw even though the sample does match the XOR relation.
4. `Memory_Plan_Builds_Eload_And_Sim_Steps` asserts command-string output without verifying command options or execution safety.
5. HID generator tests assert credential identity enumeration and are not acceptable for the approved implementation scope.

No compile or unit-test result is claimed for the proposal.

## Ordered implementation backlog

| ID | Work item | Disposition | Acceptance gate |
|---|---|---|---|
| RFID-AUD-01 | Deeply immutable PatternReport and validated histogram model | Eligible | Defensive-copy tests; invalid histogram rejection |
| RFID-AUD-02 | Snapshot-safe read-only UID/observation analyzer | Eligible | Input-mutation tests; minimum sample rules; checksum ambiguity tests |
| RFID-AUD-03 | Finite, documented descriptive scorer | Eligible | NaN/Infinity/negative/sparse-histogram tests; deterministic score semantics |
| RFID-AUD-04 | Read-only HID H10301 parser/validator | Eligible | Supplied observations only; parity/format tests; no identity enumeration |
| RFID-AUD-05 | Read-only Classic dump parser/integrity report | Eligible | No dump construction or mutation; manufacturer block layout tests |
| RFID-AUD-06 | Non-operational emulation prerequisite report | Eligible | No executable command strings or dispatch path |
| RFID-AUD-07 | Deep-snapshot evidence log with structured analysis | Eligible | Mutation isolation; timestamp/schema migration tests |
| RFID-AUD-08 | Integration/API migration and complete regression suite | Blocked | Resolve current repository API/call sites; full CI green |
| RFID-AUD-09 | Hardware verification | Separate later gate | Authorized, finite, explicitly approved lab procedure; evidence recorded |

## Current status

- Static review of supplied proposal: **complete**.
- Compile check of supplied proposal: **not performed**.
- Supplied tests: **not run**.
- Current PR #18 baseline CI run 52139224517: **success on baseline commit only**.
- Physical PM5/RF verification: **not performed**.
- No source implementation from this proposal was applied by this audit.
