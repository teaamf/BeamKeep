# Phased roadmap and team model

## Stage 0 — Product contract and evidence

Confirm the settled Windows desktop/browser-first/Obsidian-first direction; run Web Clipper comparison; publish the seven blocked experiments. User preference on desktop vs browser is settled and must not be asked again. Product differentiation and specific UX choices remain open.

## Stage 1 — Feasibility experiments

Prove packaged Chrome and Edge Native Messaging separately; resolve MV3 chooser lifetime; compare Obsidian direct create, URI, and CLI; observe Obsidian with app open/closed; separately test Obsidian Sync and OneDrive states; run clean standard-user setup. Keep failing outcomes visible. This stage is not implementation of all product features.

## Stage 2 — Contract freeze

Freeze versioned CaptureEnvelope, metadata provenance, RoutingDecision, transformation ID, DestinationRef, outcome model, native protocol, config schema, and create-only delivery contract. Sign off with Core, Browser, Windows, Filesystem Security, and independent reviewers. Contracts are change-controlled afterward.

## Stage 3 — Complete vertical slice

Implement browser explicit capture → Native Messaging → strict host validation → deterministic route → safe fixed transformation → create-only Obsidian write → local confirmation. No append, account, cloud, remote adapter, or AI. Build tests as the seam is implemented.

## Stage 4 — Product UX

Complete WPF first-run, vault authorization, route editor, test destination, extension onboarding/status, chooser behavior, error recovery, accessibility and help. Run the Obsidian Web Clipper task comparison before private release.

## Stage 5 — Independent hardening

Separate security reviewer audits protocol, config and filesystem; run race and failure injection; fuzz parsing/URL/formatter; verify diagnostics privacy; run browser worker suspension; complete performance and handle-growth baseline. Authors cannot approve their own gates.

## Stage 6 — Private packaging and assessment

Build verified per-user package, test clean standard-user install/uninstall, validate channel IDs, SBOM/notices, and sign private artifacts if a test environment permits. Assess only for private test readiness. Public release stays a later project.

## Parallelism and gates

After Stage 1, contract design, UI/accessibility design, fuzz harness, and installer/release prep can run in parallel. Host/extension/adaptor implementation cannot begin independently until protocol and domain contracts freeze. Sync/OneDrive tests may run parallel in isolated environments but have separate owners and reports. Path-security experiment blocks enabling any writer using the affected file-open path.

## Team roles

- Product/Plan Lead: scope, user workflow, requirements traceability.
- Windows Architecture: WPF, Win32/WinRT interop, registry, install, process model.
- Browser Integration: MV3 extension, permissions, Chrome/Edge, Native Messaging.
- Domain/Core: versioned contracts, normalization, routing, transformation and outcome mapping.
- Obsidian/Destination: URI/CLI/plugin/filesystem spike, Markdown, Sync matrix.
- Filesystem Security: NTFS handles, reparse identity, TOCTOU, OneDrive placeholder evaluation.
- Application Security: threat model, privacy, credentials, release-risk decision.
- QA/Compatibility: browser, Windows, install, Sync/provider matrices.
- Fuzz/Adversarial Verification: parser fuzzing, race/failure corpora, minimized regressions.
- Performance: WPR/WPA traces, latency, memory/handles.
- UX/Product Design: onboarding, route editor, chooser, actionable errors and differentiator study.
- Accessibility: WPF UIA, keyboard, Narrator, contrast/DPI.
- Release Engineering: pinned builds, installer, signatures, SBOM, dependency and license inventory.
- Independent Architecture Reviewer: argues for smaller/safer product; cannot approve own design.
- Independent Security Reviewer: reviews controls without authoring them.

## Agent task contract

Every delegated unit states objective, authority/source requirements, scope, explicit exclusions, dependencies, input versions, expected output paths, security and privacy implications, test and benchmark obligations, acceptance criteria, reviewer, evidence, and failure/escalation conditions. Findings include reproducible steps and logs sanitized for captured content. A task is not complete because an agent says it is; evidence and reviewer decision close it.
