# Fuzzing and adversarial testing plan

## Fuzz targets by risk

1. Native framing: length prefixes, truncation, overlong frames, concatenated messages, invalid UTF-8.
2. Strict JSON schema: duplicate properties, nested duplicates, unknown fields, wrong types, deeply nested arrays/objects, number overflow.
3. CaptureEnvelope and config migrations: invalid versions, UUIDs, timestamps, Unicode and huge strings.
4. URL normalization and hostname matching: IDN edge cases, encoded delimiters, userinfo, ports, trailing dots, IPv6, invalid schemes and label boundaries.
5. Markdown formatter: controls, HTML, Markdown constructs, bidi, combining characters and extreme line lengths.
6. Filesystem path component validation and source identity parser.
7. Managed append parser only while append remains experimental; fuzz its bounded block parser with corrupt lengths/digests/operation IDs.

## Tooling

Use FsCheck v3 for property-based generation of valid/invalid domain values. Prototype SharpFuzz for native parser fuzzing and pin only after confirming the current Windows workflow and corpus persistence; use a supported Linux/WSL fuzz runner if native Windows coverage is too limited, with Windows regression tests for discovered cases. Do not start new work on archived OneFuzz. [R30-R32]

## Harness rules

- Pure parser target has no filesystem or network side effects.
- Cap input bytes and execution time; cap memory and recursion.
- Seed corpus from protocol fixtures and prior regressions.
- Persist minimized crashing inputs under tests/fuzz-corpus with provenance and a unit regression.
- Run a bounded smoke fuzz budget in routine CI; run longer campaign before release.
- Do not use real user vault or capture data.

## Adversarial scenarios beyond fuzzing

Race a selected directory with rename/reparse replacement between validation and final open; run simultaneous host processes; kill host at every write step; simulate disk full and locked file; restart/suspend MV3 worker; mutate configuration during a request; alter extension ID/registry host registration; scan logs for capture canaries. These require controlled harnesses, not just random inputs.

## Exit criteria

No crash, hang, unbounded allocation, unhandled parser exception, write side effect from rejected input, or reproducible privacy leak. All findings are minimized and retained as tests; unresolved High or Critical issue blocks release.
