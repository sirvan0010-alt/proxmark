# RFID validation and integration audit — stages E through I

## Stage E — data/operation boundary
- `ChipIdentityFactory` remains a validation-only façade. It does not rebuild identities, generate candidates or construct Proxmark commands.
- Unverified model profiles remain provisional; disagreements against them produce warnings rather than authoritative hard failures.
- Profiles promoted beyond `Unverified` require an absolute HTTPS evidence reference.
- Generic XOR/LRC matches remain descriptive byte relations, not protocol proof.

## Stage F — regression and CI foundation
- Regression coverage includes immutable snapshots, validation semantics, evidence-reference requirements, pattern analysis, checksum ambiguity, non-mutating scoring and simulator behaviour.
- CI on commit `425ea46fe2d07f51fe5ea1a57305f8fe8a2c954b` completed successfully on Ubuntu and Windows, including the integration/release-readiness gate.

## Stage G — primary-source profile review
- MIFARE Classic EV1 1K and 4K profiles now cite their separate NXP product datasheets.
- Both profiles accept 4-byte NUID and 7-byte UID representations, use 16-byte blocks and carry their respective 1024/4096-byte EEPROM capacities.
- The 4-byte representation is specifically a NUID (non-unique identifier), not a globally unique UID.
- Generic Ultralight, EM4100 and HID H10301 remain `Unverified`; their variant or framing semantics are not fully represented by the current model.

## Stage H — profile validation corrections
- The generic Ultralight validator now accepts aligned observations up to the documented 192-byte total EEPROM envelope of Ultralight C without the old false warning above 64 bytes.
- It still warns above 192 bytes and does not claim that 192 bytes are user-writable memory for every Ultralight variant.
- Classic UID-length regression tests cover both documented lengths and reject unsupported lengths.

## Stage I — offline simulator regression
- Added tests for command normalization (case and surrounding whitespace) and rejection of null/blank commands.
- Existing simulator tests continue to assert deterministic responses, explicit unsupported-command errors and the rule that simulated state never proves physical hardware status.

## Verification boundary
GitHub Actions build/test results demonstrate only the configured automated repository checks. They do not verify physical PM5 behaviour, RF protocol support, card compatibility or BWM telemetry. Hardware verification remains a separate task.
