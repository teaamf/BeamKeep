# Implementation task graph

Task owners are roles defined in [PHASED_ROADMAP.md](PHASED_ROADMAP.md), not assigned people. All tasks require the stated evidence before closure. “No benchmark” means the task is pure/documentation-only and has no measurable runtime work.

## Feasibility and contracts

### F01 — Validate incremental product value

- **Objective:** compare BeamKeep's proposed browser research flow with Obsidian Web Clipper on the user's real tasks.
- **Owner / dependencies:** UX/Product; Stage 0; no code dependency.
- **Modules / inputs:** research task script, product contract, official Web Clipper behavior.
- **Scope:** setup, action count, routing clarity, capture fidelity, failure recovery, user-stated reason to choose BeamKeep.
- **Exclusions:** do not reopen Windows desktop choice; no implementation or competitor feature copying.
- **Research prerequisites:** R10 and product contract.
- **Tests / security / performance:** moderated task observations; privacy-safe notes; no system benchmark.
- **Acceptance:** documented comparison and one explicit BeamKeep advantage or “not yet differentiated.”
- **Reviewer / evidence:** independent architecture reviewer; anonymized task matrix, procedure, findings, decision.

### F02 — Chrome and Edge bridge feasibility

- **Objective:** prove each browser with the exact Native Messaging registration and extension origin.
- **Owner / dependencies:** Browser Integration + Windows Architecture; Stage 1; separate Chrome and Edge runs.
- **Modules / inputs:** extension manifest/build, packaged host manifest/installer, current stable browsers.
- **Scope:** context menu, shortcut, host launch, handshake, response, restart, wrong origin, extension ID and registry view.
- **Exclusions:** no wildcard origin; no browser-history collection; no inferred cross-browser pass.
- **Research prerequisites:** R01-R09 and Source Version Matrix.
- **Tests / security / performance:** real E2E plus wrong-origin negative; no content in logs; capture cold/warm latency.
- **Acceptance:** repeated successful and negative flows in both stable browsers with exact versions and IDs recorded.
- **Reviewer / evidence:** QA/Compatibility and independent Security; video/log transcript redacted, registry snapshot and build hashes.

### F03 — Resolve MV3 chooser lifecycle

- **Objective:** ensure unmatched capture is not silently lost if worker terminates.
- **Owner / dependencies:** Browser Integration + UX; F02 setup only.
- **Modules / inputs:** extension worker, popup, current two-minute pending logic.
- **Scope:** choose popup-owned flow or reviewed bounded persistent record; define expiry, cancel and operation identity.
- **Exclusions:** no unbounded capture queue, no extension sync, no hidden replay.
- **Research prerequisites:** R06 and current adversarial review.
- **Tests / security / performance:** force worker suspend, popup close, browser restart, timeout, duplicate action; verify memory/storage cleanup.
- **Acceptance:** all lifecycle cases have visible state and no accidental duplicate write.
- **Reviewer / evidence:** independent Browser reviewer; stable Chrome/Edge traces and regression tests.

### F04 — Select Obsidian create mechanism

- **Objective:** compare direct create, official URI, and CLI before committing V1 transport.
- **Owner / dependencies:** Obsidian/Destination + QA; disposable vault and Windows.
- **Modules / inputs:** SafeVault create, official URI docs, current Obsidian CLI.
- **Scope:** app open/closed, note creation, Unicode, encoding, error/receipt, file observation, timing, privacy.
- **Exclusions:** no arbitrary update/delete; no dependence on Advanced URI or REST plugin.
- **Research prerequisites:** R10-R15.
- **Tests / security / performance:** URI/log leakage; CLI argument encoding; direct path containment; p50/p95 timing.
- **Acceptance:** written comparison chooses one create-only V1 path and version/setup floor.
- **Reviewer / evidence:** independent Obsidian/Destination reviewer; disposable-vault scripts, hashes and screenshots/logs.

### F05 — Separate Sync and OneDrive compatibility experiments

- **Objective:** produce truthful provider-specific compatibility results.
- **Owner / dependencies:** QA + Filesystem Security + Obsidian/Destination; F04 candidate path.
- **Modules / inputs:** disposable Obsidian Sync vault; disposable OneDrive Files On-Demand vault.
- **Scope:** Sync open/offline/concurrent/conflict matrix; OneDrive hydration/residency/reparse matrix; separate reports.
- **Exclusions:** no combined “cloud sync” conclusion; no reparse allowlist implementation before proof.
- **Research prerequisites:** R15, R23-R24.
- **Tests / security / performance:** remote copy verification, hashes, root identity, conflict preservation, hydration race.
- **Acceptance:** per-state pass/fail/unsupported policy with repeatable evidence; no claim exceeds tested state.
- **Reviewer / evidence:** independent Filesystem Security and QA; event timelines, OS/provider versions, fixture hashes.

### C01 — Freeze domain and protocol contracts

- **Objective:** define versioned capture, provenance, routing, transform, destination and outcome DTOs plus native schema.
- **Owner / dependencies:** Domain/Core; F02-F04 results; prerequisite to implementation branches.
- **Modules / inputs:** DOMAIN_MODEL, NATIVE_MESSAGING_PROTOCOL, current v1 protocol.
- **Scope:** serialization, caps, enums, compatibility, migration, error codes and example fixtures.
- **Exclusions:** no Obsidian concepts in core DTOs; no dynamic plugin loader.
- **Research prerequisites:** R01-R02, R29-R30.
- **Tests / security / performance:** round-trip/property tests, strict unknown/duplicate handling, bounded parse baseline.
- **Acceptance:** versioned schema and examples approved by browser, host, destination, security reviewers.
- **Reviewer / evidence:** Independent Architecture Reviewer; schema, compatibility matrix and signed-off ADR.

## Product implementation

### C02 — Harden and version local configuration

- **Objective:** migrate current settings to validated, versioned JSON and profile references.
- **Owner / dependencies:** Windows Architecture + Domain/Core; C01.
- **Modules / inputs:** ConfigurationStore, WPF settings, existing config fixtures.
- **Scope:** migrations, atomic save/backup, revision conflict, destination authorization metadata, rule ordering.
- **Exclusions:** no credentials, arbitrary templates or remote config.
- **Research prerequisites:** CONFIGURATION_ARCHITECTURE, Windows filesystem guidance.
- **Tests / security / performance:** malformed/oversized config, tamper, concurrent save, migration; no secret fields.
- **Acceptance:** old config upgrades without data loss; unknown future schema fails closed; host reads immutable validated snapshot.
- **Reviewer / evidence:** independent Security; migration tests, tamper corpus and backup recovery proof.

### C03 — Implement deterministic routing

- **Objective:** resolve ordered hostname rules, default and chooser with explanation.
- **Owner / dependencies:** Domain/Core; C01 and C02.
- **Modules / inputs:** SourceIdentity, existing RoutingEngine, rule editor model.
- **Scope:** HTTP(S), IDNA host normalization, exact/subdomain label matching, visible order and route reason.
- **Exclusions:** no regex, path/query predicates, AI, page-content inference.
- **Research prerequisites:** ROUTING_SPEC, R03-R05.
- **Tests / security / performance:** FsCheck normalization and precedence; malformed URL fuzz; route latency.
- **Acceptance:** deterministic identical decision across runs and clear reason for every outcome.
- **Reviewer / evidence:** independent Core reviewer; property report and route fixture set.

### C04 — Implement safe fixed transformation

- **Objective:** render QUOTE_WITH_SOURCE without executing page content.
- **Owner / dependencies:** Domain/Core; C01 and F04 decision.
- **Modules / inputs:** transformation spec, selected URL/title/text.
- **Scope:** bounded UTF-8 Markdown, safe quoting, fixed source/timestamp layout.
- **Exclusions:** no user template engine, YAML, AI, command or path expansion.
- **Research prerequisites:** TRANSFORMATION_SPEC and Obsidian Markdown behavior.
- **Tests / security / performance:** golden/property tests for HTML, Markdown, bidi, URL and controls; microbenchmark.
- **Acceptance:** all untrusted text remains literal and output never exceeds bound silently.
- **Reviewer / evidence:** independent Security; fixtures, property seed and rendered note review.

### C05 — Close filesystem race and create-only adapter

- **Objective:** prove authorized-root containment and reliable create-new local delivery.
- **Owner / dependencies:** Filesystem Security + Obsidian/Destination; F04, C01, C02.
- **Modules / inputs:** SafeVault, new destination seam, filesystem security spec.
- **Scope:** validate path, safely create under held/verified directory identity, flush/readback, map failure states.
- **Exclusions:** OneDrive placeholder allowlist; append; deletion rollback; content-derived names.
- **Research prerequisites:** R24, FILESYSTEM_SECURITY_SPEC.
- **Tests / security / performance:** race parent/root substitution, symlink/junction/hardlink, permission loss, locked/full disk and crash injection; latency p95.
- **Acceptance:** adversarial tester cannot cause outside write; each injected boundary maps to known/partial/unknown correctly.
- **Reviewer / evidence:** independent Filesystem Security reviewer; race harness, outside sentinel hashes, test logs.

### C06 — Host protocol and vertical slice

- **Objective:** connect v2 contracts through the per-request native host to one create-only destination.
- **Owner / dependencies:** Domain/Core + Windows Architecture; C01-C05 and F02.
- **Modules / inputs:** NativeSession, host main, SafeVault/adapter, config.
- **Scope:** exact origin, framed I/O, bounded strict parse, one transaction, sanitized response, no auto retry.
- **Exclusions:** no persistent broker, service, remote adapter or automatic retries.
- **Research prerequisites:** R01-R02 and protocol spec.
- **Tests / security / performance:** binary process smoke, malformed frames, response loss, origin deny, startup/roundtrip.
- **Acceptance:** actual browser capture creates one verified note and honest status; no capture fields in logs.
- **Reviewer / evidence:** independent Browser and Security reviewers; clean-machine trace and byte-for-byte fixtures.

### C07 — Browser UX, chooser and feedback

- **Objective:** finish context menu, command, status, cancellation and unmatched-route experience.
- **Owner / dependencies:** Browser Integration + UX; F03 and C06.
- **Modules / inputs:** background.ts, popup, protocol client, UX architecture.
- **Scope:** action text, popup, pending state, success/error and expiry.
- **Exclusions:** no background content monitoring or success popup focus theft.
- **Research prerequisites:** R03-R09.
- **Tests / security / performance:** browser worker stop/restart, status/no-retry, accessibility name, privacy memory lifecycle.
- **Acceptance:** user sees an actionable result and cannot accidentally duplicate an unknown operation.
- **Reviewer / evidence:** QA/Compatibility and Accessibility; browser video/trace and lifecycle suite.

### C08 — WPF onboarding and route editor

- **Objective:** make settings, authorization, rules and diagnostics understandable to a non-programmer.
- **Owner / dependencies:** UX + Windows Architecture; C02-C03.
- **Modules / inputs:** BeamKeep.App, UX_ARCHITECTURE, ACCESSIBILITY_PLAN.
- **Scope:** first run, vault/profile setup, ordered host rules, extension readiness, local test and safe error display.
- **Exclusions:** no arbitrary templates, global shortcut or account settings.
- **Research prerequisites:** R25 and product contract.
- **Tests / security / performance:** keyboard, UIA, Narrator, high DPI/contrast, config invalidation; startup latency.
- **Acceptance:** first-run-to-test capture succeeds without admin and no ambiguous remote sync claim.
- **Reviewer / evidence:** independent UX and Accessibility; task observation, UIA tree and recorded walkthrough.

### C09 — Decide append policy

- **Objective:** either keep append deferred or approve a safe, Obsidian-compatible implementation.
- **Owner / dependencies:** Obsidian/Destination + Filesystem Security; F04-F05 and C05.
- **Modules / inputs:** SourceIdentity, ManagedNoteFormat, current experimental Append.
- **Scope:** multi-process race, edit preservation, crash recovery, identity migration and Sync conflicts.
- **Exclusions:** no enabling merely because existing same-process tests pass.
- **Research prerequisites:** R13,R15 and append audit limitations in STATUS.
- **Tests / security / performance:** cross-process concurrency, power/process kill, disk full, replay and conflict; long-run note size.
- **Acceptance:** independent reviewer approves safety, or append remains disabled and roadmap defers it.
- **Reviewer / evidence:** independent Security/Obsidian reviewers; complete matrix and decision record.

## Verification and release

### Q01 — Build test, property and fuzz harnesses

- **Objective:** make required regressions repeatable in standard scripts.
- **Owner / dependencies:** QA + Fuzz; C01 plus each module as available.
- **Modules / inputs:** tests/, scripts/, package scripts.
- **Scope:** xUnit/Node, FsCheck, SharpFuzz evaluation, Pester/installer harness and minimized corpus.
- **Exclusions:** no cloud fuzz service dependency or abandoned OneFuzz.
- **Research prerequisites:** R29-R32,R39.
- **Tests / security / performance:** harness self-tests, timeout/memory caps, no real user data.
- **Acceptance:** test.ps1-compatible provider-neutral invocation reports machine-readable results and retains crash regressions.
- **Reviewer / evidence:** independent QA reviewer; sample run and pinned tool manifest.

### Q02 — Independent threat, privacy and installer audits

- **Objective:** review shipped code with authors excluded from approval.
- **Owner / dependencies:** Security Reviewer, Filesystem Reviewer, Release Reviewer; C05-C08.
- **Modules / inputs:** threat model, data-flow, installer, complete source hashes.
- **Scope:** enumerate trust boundaries, verify controls, reproduce highest risks, inspect logs and registration ownership.
- **Exclusions:** reviewer cannot close own finding or accept product risk.
- **Research prerequisites:** THREAT_MODEL, PRIVACY_DATA_FLOW, RELEASE_GATES.
- **Tests / security / performance:** canary scan, race/failure reproduction, reparse and wrong-origin attempts; no perf duty.
- **Acceptance:** no unresolved Critical; High issues resolved or formally risk-accepted before private test.
- **Reviewer / evidence:** independent leads not authors; signed reports tied to source/package hashes.

### Q03 — Performance baseline

- **Objective:** establish cold/warm capture latency and resource behavior before setting SLO.
- **Owner / dependencies:** Performance + QA; C06-C07.
- **Modules / inputs:** benchmark scripts, test vault, release build.
- **Scope:** p50/p95/p99/max, CPU/memory/handles/threads/startup and installer size.
- **Exclusions:** no invented threshold before baseline.
- **Research prerequisites:** R33.
- **Tests / security / performance:** 1,000 repeated captures, canary output check, WPR/WPA traces.
- **Acceptance:** reproducible baseline and proposed budget reviewed with user tasks.
- **Reviewer / evidence:** independent Performance reviewer; ETL, BenchmarkDotNet results, machine details.

### G01 — Clean standard-user private release assessment

- **Objective:** decide READY or NOT READY for private testing.
- **Owner / dependencies:** Release Engineering + QA; all gates above.
- **Modules / inputs:** signed/hashed candidate package, onboarding/help, SBOM/notices.
- **Scope:** install, enable extension, test capture/recovery, uninstall, verify data preservation, assess product differentiation.
- **Exclusions:** no public release claim or broad Sync/OneDrive promise.
- **Research prerequisites:** all docs and compatibility reports.
- **Tests / security / performance:** clean user profile, standard privileges, Chrome and Edge, regression and privacy checks.
- **Acceptance:** every private gate passes with environment and artifact hashes recorded; limitations visible to tester.
- **Reviewer / evidence:** independent architecture, security and release reviewers; signed gate report.

## Dependency graph

F01-F05 run in parallel after product contract; F02/F03 and F04/F05 are separate branches. C01 waits for F02-F04. C02 can start after C01; C03 waits on C01/C02; C04 waits on C01/F04; C05 waits on C01/C02/F04; C06 waits on C01-C05/F02; C07 waits on F03/C06; C08 waits on C02/C03. C09 waits on F04/F05/C05. Q01 runs alongside implementation; Q02 requires C05-C08; Q03 requires C06/C07; G01 requires all relevant tasks and release gates.
