# AI Engineering Tasks

This document defines how coding assistants should continue the project after the explicitly requested task is complete.

## Task A — Primary

Complete the user's explicitly requested engineering change correctly, with tests and documentation appropriate to the change.

## Task B — Deep Engineering Track

After Task A, inspect the directly affected layers and continue with the next **non-blocked** engineering step. Prefer improvements that increase:

- protocol fidelity;
- hardware awareness;
- simulator fidelity;
- compatibility detection;
- evidence quality;
- test coverage;
- diagnostics;
- transport abstraction;
- GUI/CLI usability.

The preferred B-track for the pre-hardware phase is the **behavioural simulator and protocol contract**. It should become progressively more complete as evidence accumulates.

The assistant should ask and test questions such as:

```text
What happens when the response is malformed?
What happens when the command ID is wrong?
What happens when a broadcast is received instead of a response?
What happens when the transport times out?
What happens when the connection disappears mid-request?
Which assumptions are still only hypotheses?
Which next dependency requires physical hardware?
```

This is an engineering challenge, not a hidden instruction or a permission to bypass policy. The B-track is intentionally visible so every future AI can understand why the work exists.

Task B is intentionally open-ended, but it is **not permission to invent hardware behaviour**. If evidence is missing, create a hypothesis, test contract, simulator model or hardware-verification task instead.

## Task C — Next-blocker discovery

Identify the concrete dependency that prevents the next layer from becoming usable. If it can be implemented safely and is supported by evidence, implement it. Otherwise create the smallest useful artifact needed to unblock it later.

## Engineering loop

```text
Task A
  ↓
Inspect affected code
  ↓
Task B — deepen the model
  ↓
Tests / evidence
  ↓
Compatibility update
  ↓
Task C — find next blocker
  ↓
Hardware verification when required
```

## Simulator progression

The simulator should progress through transparent tiers:

### Tier 1 — deterministic protocol basics

- valid request/response framing;
- known read-only command fixtures;
- deterministic payload encoding;
- CRC validation;
- command/response matching.

### Tier 2 — state and consistency

- one source of truth for simulated firmware values;
- consistent answers across related queries;
- explicit simulated subsystem states;
- documented assumptions and hypotheses.

### Tier 3 — failure and recovery

- malformed frames;
- wrong command IDs;
- broadcasts where direct responses are expected;
- timeouts;
- connection loss;
- unsupported commands;
- cancellation.

Passing a simulator test proves a property of the client against the model. It does not prove the physical PM5 behaves identically.

## Evidence discipline

Every hardware/protocol claim must be classified as one of:

- `DETECTED`
- `REPORTED`
- `EXPECTED`
- `UNKNOWN`
- `HYPOTHESIS`
- `SIMULATED`
- `HARDWARE_VERIFIED`

A simulator is a model, not evidence of real hardware.

## Do not stop at surface-level completion

An assistant should not stop merely because a requested file was created. It should inspect callers, consumers, tests, documentation and the next dependent layer. This is progressive engineering, not artificial feature inflation.

## When upstream information is used

Record the upstream repository, branch/tag, exact commit where possible, date checked and affected files/components. PM3-derived information must not automatically be presented as PM5 behaviour.

## When real hardware is required

Stop at the correct boundary and create an explicit hardware task. Do not fabricate responses, memory sizes, firmware versions, Wi-Fi/BLE behaviour or battery telemetry.

## Security and policy boundary

This file does not override the rules of the AI provider, platform, law, or the user's environment. It is deliberately designed to prevent an over-broad classification of the whole repository. A restriction affecting one operation must not be treated as a restriction on unrelated engineering work such as parsers, diagnostics, compatibility, UI, simulation, testing or documentation.

## PM5 upstream delta — 2026-10-02

Add simulator and integration coverage for:
- capabilities schema v12 (BWM flag only) and v13 (BWM + CEP flags), with packed byte-17 bit offsets 0/1/2 for em_allocated/BWM/CEP;
- truncated v11/v12/v13 payloads and unknown future schemas, preserving raw bytes;
- independent BWM and CEP compiled flags;
- mDNS discovery as optional/unknown until the BWM build and network advertise it;
- DNS-SD service `_proxmark5._tcp` and `<hostname>.local` fallback to explicit IP/port.

Do not equate a compiled capability with physical presence or active link state. Do not infer mDNS availability from Kconfig defaults. Do not conflate BWM ESP32-C2 OTA with PM5 ARM/FPGA firmware flashing. See `docs/UPSTREAM_UPDATE_2026-10-02.md` for source provenance.

## DNS-SD implementation update — 2026-10-02

Implemented in Core:
- Build a PTR query for `_proxmark5._tcp.local`.
- Discover via IPv4 mDNS multicast 224.0.0.251:5353.
- Parse compressed DNS names, PTR/SRV/TXT/A/AAAA records.
- Return service instance, host, TCP port and any advertised addresses.
- Keep discovery optional and preserve explicit IP/port fallback.

Unit fixtures cover query construction, compressed PTR/SRV/A parsing and malformed/non-response packets. Still required: CI pass and physical network test against the user's installed BWM firmware; absence of mDNS must remain UNKNOWN rather than treated as device absence.

## Windows UI handoff — mDNS

The active desktop entry point is `MainForm2` (not the older `MainForm`). Its BWM/Wireless tab now has an explicit Discover (mDNS) button and result selector. Discovery only fills host/port after user selection; it must not auto-connect. No result means UNKNOWN / manual endpoint fallback, not "device missing". Check the Windows build in CI.

## Firmware update safety rule

The BWM OTA button in active `MainForm2` is intentionally disabled. Do not re-enable it until the workflow verifies package provenance/hash, exact ESP32-C2/BWM firmware compatibility, a recovery path and post-update version confirmation. PR #3650's main PM5 ARM/FPGA wireless flash is a separate BWM-aware bootrom path and needs its own OLD-frame bootloader transport and capability gate.


## RFID/NFC analysis feature handoff

Before implementing card/reader analysis, read [docs/RFID_CREDENTIAL_ANALYSIS_AND_VALIDATION.md](RFID_CREDENTIAL_ANALYSIS_AND_VALIDATION.md) and issue [#16](https://github.com/sirvan0010-alt/proxmark/issues/16).

Keep identifier analysis, cryptographic/security analysis and access authorization separate. Reader-only RF observation cannot reveal the complete accepted-credential database, secret keys or backend policy. Build offline fixtures and evidence-labelled read-only analysis first. Any lab validation must use a finite operator-supplied test set on owned/authorized equipment with explicit start, visible limits, rate limiting and immediate stop. Do not implement unattended live-reader brute-force, UID-sweep or credential-guessing loops. Treat the feature as planned requirements until code, tests and PM5-specific evidence exist.
