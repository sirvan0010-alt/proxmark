# RFID validation and integration audit — stages E through J

## Stage E — data/operation boundary
- `ChipIdentityFactory` remains a validation-only façade. It does not rebuild identities, generate candidates or construct Proxmark commands.
- Unverified model profiles remain provisional; disagreements against them produce warnings rather than authoritative hard failures.
- Profiles promoted beyond `Unverified` require an absolute HTTPS evidence reference.
- Generic XOR/LRC matches remain descriptive byte relations, not protocol proof.

## Stage F — regression and CI foundation
- Regression coverage includes immutable snapshots, validation semantics, evidence-reference requirements, pattern analysis, checksum ambiguity, non-mutating scoring and simulator behaviour.
- CI on commit `425ea46fe2d07f51fe5ea1a57305f8fe8a2c954b` completed successfully on Ubuntu and Windows, including the integration/release-readiness gate.

## Stage G — primary-source profile review
- MIFARE Classic EV1 1K and 4K profiles cite separate NXP product datasheets and accept the documented 4-byte NUID / 7-byte UID representations.
- The 4-byte Classic representation is a NUID, not a guarantee of global uniqueness.
- NXP primary sources now cover the explicit Ultralight EV1 48/128 B, C and Nano variants. EM4100 and HID H10301 remain unverified pending stronger source/model contracts.

## Stage H — catalogue and evidence corrections
- Added explicit enum/profile entries for Ultralight EV1 48 B, EV1 128 B, C and Nano while retaining the generic family profile for compatibility.
- Separated user read/write capacity from total EEPROM capacity. EV1 total EEPROM is 80/164 B, C is 192 B; Nano total EEPROM remains unknown in the cited source.
- Variant-specific validation checks total dump size only where a primary source supports it. Nano is not assigned an invented total capacity.
- Added regression tests for distinct profile metadata, UID length, evidence status and variant-specific size checks.

## Stage I — offline simulator regression
- Added tests for command normalization (case and surrounding whitespace) and rejection of null/blank commands.
- Existing simulator tests continue to assert deterministic responses, explicit unsupported-command errors and the rule that simulated state never proves physical hardware status.

## Stage J — follow-up boundary
- The generic Ultralight profile remains available for legacy callers; callers should choose an explicit variant only when the model is independently known.
- Variant selection is descriptive metadata, not chip authentication. A 7-byte UID alone cannot prove EV1/C/Nano.

## Verification boundary
GitHub Actions build/test results demonstrate only the configured automated repository checks. They do not verify physical PM5 behaviour, RF protocol support, card compatibility or BWM telemetry. Hardware verification remains a separate task.
