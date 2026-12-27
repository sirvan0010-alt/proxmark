# RFID validation audit — stages E and F

Status: implementation and CI verification record for PR #18.

## Stage E — data/operation boundary and validation semantics

- `ChipIdentityFactory` remains a validation-only façade. It does not rebuild identities, generate candidates or construct Proxmark commands.
- The model-profile catalog currently contains only `Unverified` entries. These entries must not be treated as authoritative hardware facts.
- Identity/profile protocol and UID-length disagreements against an `Unverified` profile are now warnings (`ProtocolMismatchUnverified`, `UidLengthUnverified`), not hard validation errors.
- Each use of an unverified profile emits `ProfileUnverified`, making the evidence limitation visible to downstream reports.
- Once a profile is marked `DatasheetReviewed` or `UpstreamReviewed`, the catalog validator requires an absolute HTTPS evidence reference. Unknown evidence-status enum values are rejected.
- Protocol-independent structural checks, capture provenance checks and model-specific memory-layout checks remain in place. These checks do not prove that the physical chip or PM5 hardware was identified correctly.
- Generic XOR/LRC matches remain descriptive byte relations, not protocol proof. `ChecksumDetection.Ambiguous` must be preserved when both relations match.
- The legacy `UidGenerator` and legacy strategy aliases were not expanded or connected to live-reader operations. No candidate-to-emulation command path is introduced by this change.

## Stage F — regression and integration coverage

Added regression coverage for:
- unverified profile warnings and non-authoritative model constraints;
- required HTTPS evidence references for profiles promoted beyond `Unverified`;
- rejection of undefined evidence-status enum values.

The existing test suite continues to cover immutable input/output snapshots, model-specific memory checks, provenance timestamps, full-width sequence analysis, ambiguous checksum detection, non-mutating scoring and point-in-time evidence snapshots.

## Verification boundary

The GitHub Actions workflow is the authoritative build/test gate for this PR. A passing run demonstrates the repository's automated checks on its configured Ubuntu and Windows runners. It does not verify physical PM5 behaviour, RF protocol support, card compatibility or BWM telemetry. Those require separate hardware evidence.

No merge or Draft-to-Ready transition is implied by this record.
