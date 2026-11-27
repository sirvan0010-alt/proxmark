# RFID Credential Analysis and Controlled Validation

Status: **requirements / design specification — not implemented**  
Related tracking issue: [#16 — Unknown RFID/NFC Card Inspector with reader-field detection and visual protocol guide](https://github.com/sirvan0010-alt/proxmark/issues/16)

## 1. Purpose

Define an evidence-driven workflow for identifying unknown RFID/NFC cards, observing reader technology and assessing security properties. The goal is to automate analysis and controlled validation without implying that protocol detection proves authorization or that arbitrary candidate generation can discover valid credentials.

The feature is dual-use. Live-reader validation is restricted to a reader and credentials owned by the operator or explicitly authorized for testing. The application must not provide unattended brute-force or credential-guessing loops against live access-control readers.

## 2. Three distinct problems

The UI, data model and reports must keep these concepts separate:

1. **Identifier analysis** — identify and record card identifiers such as UID/ID where the protocol exposes them.
2. **Cryptographic/security analysis** — identify the card family and assess known design weaknesses or observed authentication properties. A weak cipher is not the same as a recovered key; a recovered key is not proof of authorization.
3. **Credential authorization** — determine whether a credential is accepted by a particular access-control system. This may depend on application data, cryptographic authentication, reader configuration, backend policy, permissions and revocation state.

Success in one category must never be presented as success in another.

## 3. Practical feasibility by technology

| Technology / configuration | Practical assessment |
|---|---|
| Legacy LF systems that authorize solely by a presented ID | Potentially weak if identifiers are observable and the system has no additional authentication. Exact behaviour is system-dependent. |
| MIFARE Classic / Crypto1 | Historically weak cryptographic design; known cryptanalytic techniques exist. Feasibility depends on card variant, configuration, available observations and key diversification. |
| MIFARE Classic using default/shared keys | Often a significant security weakness. Report evidence and scope; do not assume every sector uses a default key. |
| MIFARE Classic with unknown diversified keys | Risk cannot be determined from the family name alone. Additional authorized analysis is needed. |
| DESFire EV2/EV3 using AES correctly | Exhaustive random key guessing is computationally infeasible in practice; configuration and key-management mistakes remain separate risks. |
| Systems with backend authorization | UID or protocol emulation alone generally does not establish authorization. Backend records, application data, cryptographic proof and policy may all matter. |

These are technology-level assessments, not a verdict about a specific deployed system. The report must cite the exact evidence and avoid claiming that a card is vulnerable solely because of its family name.

## 4. Why random UID generation is not a realistic universal method

For a 4-byte identifier, the nominal value space is:

$$
2^{32} = 4,294,967,296
$$

For 10,000 independent, uniformly random guesses against one specific uniformly distributed target identifier, the approximate hit probability is:

$$
\frac{10,000}{2^{32}} \approx 0.0002328\%
$$

This is a mathematical illustration only. It assumes one target, uniform independent guesses and no side information. It is not a recommended test strategy. A 7-byte UID has a much larger nominal space. Predictable, sequential or non-random identifier allocation changes the assumptions, but does not establish that the reader accepts an identifier: authorization may depend on other data and checks.

## 5. Why exhaustive cryptographic key guessing is not a practical default

MIFARE Classic Crypto1 uses 48-bit keys, giving a nominal key space of:

$$
2^{48} = 281,474,976,710,656
$$

Naively testing the full space is impractical. Historically successful research against Crypto1 relies on weaknesses in the cipher/protocol and available observations, not simply trying every possible key. The application should distinguish known cryptographic weakness, observed authentication behaviour, a tested candidate key and independently verified access authorization.

For modern AES-based credentials, exhaustive random key guessing is not a realistic approach when correctly implemented. Analysis should focus on evidence, configuration and key-management assurance rather than pretending that a generic candidate generator can defeat modern authentication.

## 6. Reader-only observation: what can and cannot be inferred

When a Proxmark5 is placed near a reader without presenting a card, supported passive observation may identify or record:

- presence of an RF field, where supported;
- observed modulation/protocol activity;
- supported polling and anti-collision exchanges;
- captured frames and timing;
- a technology-family inference with confidence and provenance.

Reader-only observation does **not** by itself reveal:

- the reader's complete list of accepted UIDs;
- secret cryptographic keys;
- backend access-control policy or credential database;
- user permissions or revocation status;
- whether a hypothetical credential would be accepted.

The UI must report separately: READER_FIELD_DETECTED, PROTOCOL_OBSERVED, TECHNOLOGY_INFERRED, and AUTHORIZATION_POLICY_UNKNOWN. An absence of captured traffic is not proof that the reader is inactive or unsupported.

## 7. Controlled candidate validation

A future validation workflow may support an operator-controlled test against an owned or explicitly authorized laboratory reader, using a finite set of test credentials supplied or provisioned by the operator.

Requirements:

- explicit operator start for each test run;
- clear display of the target reader and authorization scope;
- finite, predeclared test set; no autonomous candidate generation against a live access reader;
- configurable conservative rate limit and maximum test count;
- visible progress, cancellation and immediate stop;
- no hidden retries or background continuation after cancellation;
- record only necessary results; protect or redact identifiers and secrets;
- distinguish RF/protocol response, card authentication, reader acceptance and backend authorization;
- provide a simulator and recorded-trace fixtures for CI so routine development does not require a live reader;
- default to offline simulation until the operator explicitly selects an authorized test setup.

The application must not implement an unattended brute-force, UID-sweep or credential-guessing loop against live access-control readers.

## 8. Proposed user workflow

### A. Unknown Card Inspector

1. Operator presents a card they own or are authorized to examine.
2. Application performs supported bounded LF/HF identification.
3. It records protocol and card-family evidence, UID/ID only where available and permitted, and relevant observed parameters.
4. It assesses known technology-level risks without claiming a successful exploit.
5. It repeats non-destructive observations where useful to check consistency.
6. It creates a report with evidence state, confidence, limitations and recommended authorized laboratory checks.

### B. Reader Field / Protocol Observer

1. Operator selects passive reader observation.
2. Application reports field detection separately from protocol capture.
3. It stores supported traces with timestamps and transport/device provenance.
4. It infers likely technology only where evidence supports it.
5. It explicitly marks credential policy, accepted identifiers and secret keys as unknown unless independently established through authorized configuration access.

### C. Controlled Lab Validation

1. Operator identifies the owned/authorized test reader.
2. Operator supplies a finite test fixture or selects pre-provisioned lab credentials.
3. Application shows the test count, rate limit and stop control before execution.
4. Results are classified by protocol stage and authorization outcome.
5. The report records scope, fixture identity, timestamps and limitations.

## 9. Evidence and reporting model

Use the repository's existing evidence discipline. Each claim should carry, where applicable:

- evidence state (DETECTED, REPORTED, EXPECTED, HYPOTHESIS, SIMULATED, UNKNOWN, or the applicable verified state);
- source operation and protocol;
- timestamp;
- device model/revision and firmware/client version;
- raw trace reference or redacted capture;
- parsed value;
- confidence and reason;
- whether the observation was passive, card-present, simulated or controlled lab validation.

Do not store secret keys, Wi-Fi passwords or unnecessary personal identifiers in ordinary diagnostic reports. UID/ID values should be redactable or hashed in shareable exports.

## 10. Acceptance criteria

- [ ] Card identification distinguishes LF/HF and reports only capabilities actually supported by the connected PM5 firmware.
- [ ] Unknown/unsupported protocol results remain UNKNOWN; no guessed family is promoted to detected.
- [ ] Card family, cryptographic assessment and access authorization are separate report sections.
- [ ] Reader field detection, protocol observation and technology inference are separate states.
- [ ] Reader-only reports explicitly state that accepted credentials, keys and backend policy cannot be inferred from RF observation alone.
- [ ] Risk statements are technology- and evidence-specific, not blanket claims based on a card label.
- [ ] Random UID/key-space examples are explanatory mathematics, not an operational live-reader guessing feature.
- [ ] Controlled validation uses only operator-supplied finite lab fixtures on owned/authorized equipment.
- [ ] Test execution has explicit start, visible bounds, rate limit, cancellation and stop.
- [ ] No unattended brute-force, UID-sweep or credential-guessing loop is implemented against live readers.
- [ ] Simulator/recorded-trace tests cover normal, malformed, incomplete and ambiguous observations.
- [ ] Reports preserve provenance, evidence state, confidence and privacy controls.
- [ ] PM3 reference support is not represented as PM5 hardware support without PM5-specific evidence.

## 11. Implementation sequence

1. **Research and protocol inventory:** map supported LF/HF identification and reader-observation capabilities to exact upstream source versions and PM5 applicability.
2. **Data model:** add evidence-labelled card, reader-observation and authorization-result models.
3. **Offline fixtures:** add recorded/synthetic traces and deterministic simulator tests.
4. **Read-only Card Inspector:** implement only verified non-destructive identification.
5. **Passive Reader Observer:** implement only verified capture modes and explicit inference limits.
6. **Report/export:** include provenance, confidence and redaction.
7. **Lab validation design:** implement only after a separate review of test-reader integration, operator scope, finite fixtures and stop/rate-limit behaviour.
8. **Hardware verification:** validate each claimed PM5 operation on the exact hardware/firmware and preserve evidence.

No implementation status is implied by this document. Every step must be marked complete only after code, tests and required evidence exist.

## 12. Relationship to issue #16

Issue #16 remains the feature-tracking discussion. This document is the durable repository specification. Keep the issue, this document, the master plan and roadmap synchronized as implementation progresses.


---

## Appendix A — Practical assessment: automated guessing of access credentials

This appendix preserves the practical explanation requested for the project. It is an engineering assessment, not an instruction to run guessing attempts against third-party or live access-control systems.

**Automated guessing of RFID/NFC access credentials is technically possible in some narrow legacy scenarios, but its practical success varies drastically by technology.** Some older systems may be weak. Against correctly configured modern credentials, random guessing is generally futile even if Proxmark successfully captures communication and identifies the card family.

### A.1 Three different problems

Keep these separate in implementation, UI and reporting:

1. **Identifier guessing** — for example, guessing a card UID.
2. **Cryptographic key recovery or guessing** — obtaining the key needed to authenticate.
3. **Credential acceptance testing** — determining whether a particular credential is authorized by a specific reader/access-control system.

These are different problems. Success in one does not imply success in another.

### A.2 Practical feasibility by technology

| Technology / configuration | Practical feasibility |
|---|---|
| Older LF card/system where the reader checks only an ID | Potentially highly vulnerable if the ID is observable or predictable and no additional authentication exists. |
| MIFARE Classic using Crypto1 | Historically weak cryptographic design; known cryptanalytic attacks exist. Practical feasibility depends on card variant, configuration and available observations. |
| MIFARE Classic using default or shared keys | Often a serious weakness; actual sector configuration must be established rather than assumed. |
| MIFARE Classic with unknown diversified keys | Cannot be judged from the card-family name alone; additional authorized analysis is needed. |
| MIFARE DESFire EV2/EV3 using AES correctly | Random exhaustive key guessing is practically infeasible. Configuration and key-management weaknesses are separate issues. |
| Modern system with backend authorization | UID imitation alone generally does not establish access; application data, cryptographic authentication and backend policy may all be involved. |

MIFARE Classic illustrates why “guessing” can be a misleading description. Crypto1 uses 48-bit keys, but its effective security is substantially weaker than the nominal key length suggests. Historical attacks exploit weaknesses in the cipher/protocol and available observations rather than simply enumerating every possible key.

### A.3 What does trying 10,000 random UIDs mean?

For a 4-byte UID, the nominal identifier space is:

$$
2^{32} = 4,294,967,296
$$

If there is exactly one target UID, and guesses are independent and uniformly random, 10,000 guesses give an approximate hit probability of:

$$
\frac{10,000}{2^{32}} \approx 0.0002328\%
$$

This is the probability of hitting that one specific UID under those assumptions. It is not the probability that a reader grants access. A reader may require application data, cryptographic authentication, backend registration or additional authorization checks. A 7-byte UID has a much larger nominal space.

**Engineering conclusion:** generating 10,000 random UIDs is not a realistic universal way to discover a valid credential. Predictable or sequential identifier allocation changes the mathematical assumptions, but does not remove other authorization checks. This calculation is explanatory only and must not become a live-reader UID-sweep feature.

### A.4 Cryptographic key-space example

MIFARE Classic Crypto1 uses 48-bit keys. The nominal key space is:

$$
2^{48} = 281,474,976,710,656
$$

Naively testing the entire key space is impractical. Practical historical attacks rely on weaknesses in Crypto1, nonce/protocol behaviour, known keys or cryptanalytic methods—not simply brute-forcing all combinations.

For modern AES-based credentials correctly implemented, exhaustive random key guessing is not a realistic approach.

### A.5 Candidate credentials tested against a reader

A reader can recognize a card at the RF/protocol level and still reject it. Possible reasons include:

- the UID is not registered in the access-control database;
- required application data is absent or incorrect;
- cryptographic authentication fails;
- the credential lacks the required permissions;
- the system requires additional checks or backend approval.

Therefore, successful RF communication or card emulation is not equivalent to successful authorization.

### A.6 What is realistic for Proxmark5 Control Center?

The strongest practical feature is automated **identification, evidence collection and analysis**, not indiscriminate candidate generation.

A useful workflow is:

1. Detect whether the observed technology is LF or HF, using operations verified for the connected PM5 firmware.
2. Identify the likely protocol and card family, retaining uncertainty where evidence is incomplete.
3. Record available parameters such as ATQA, SAK and UID where applicable and permitted.
4. Assess known technology-level weaknesses, without claiming that a weakness proves exploitability of the specific deployment.
5. For MIFARE Classic, report Crypto1-related risk and the evidence supporting that assessment.
6. Generate a report with evidence state, confidence, provenance and limitations.
7. In an owned/authorized laboratory setup, validate a finite operator-supplied test fixture with explicit start, visible bounds, rate limit and immediate stop.

### A.7 What must not be inferred from reader-only sniffing

An automated system cannot reliably determine solely by placing Proxmark near a reader:

- which UIDs are registered as authorized;
- which secret keys the reader or backend uses;
- what permissions a credential has;
- whether the backend will authorize a hypothetical credential.

Passive sniffing can reveal a field and, where supported, protocol activity and portions of communication. It does not automatically reveal the complete access policy.

### A.8 Overall engineering assessment

Automating card identification and reader/protocol analysis is realistic and valuable for Proxmark5 Control Center. Automated cryptographic analysis can also be useful for particular historically weak technologies, provided each conclusion is evidence-based and technology-specific.

A universal “generate cards until one opens any reader” capability is not realistic. Against modern systems it would generally generate invalid candidates and unnecessary attempts. The project should prioritize read-only analysis, offline simulation and controlled laboratory validation with finite test credentials on owned or explicitly authorized equipment.

This appendix supplements the requirements and acceptance criteria above. It does not mark any feature as implemented and does not authorize unattended brute-force, UID-sweep or credential-guessing loops against live access-control readers.
