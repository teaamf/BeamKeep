# Visual interface candidate status

The 5 October candidate simplifies the actual Windows and extension interfaces around selection → place → note. It is built and packaged, with existing capture/recovery authority preserved. It is **not a qualified private beta or production release**. The intended next engineering milestone is [Private Beta Candidate qualification build](PRIVATE_BETA_CANDIDATE.md).

See the [illustrated guide](../../output/ui/BeamKeep-Visual-Guide.html) and [tip-by-tip revision decisions](../design-review/VISUAL_SIMPLIFICATION.md). Home uses a causal diagram; Places uses compact destination rows and visual save modes; Rules uses website → place rows. The popup uses large state symbols and short labels. Full guidance is expandable, with uncertain-save inspection advice kept immediately visible. Experimental append labels and local-receipt/sync limits remain.

## Exact artifact

- Installer: artifacts/release/BeamKeep-Setup.exe
- Bytes: 62,073,556
- SHA-256: fb6d5eed139c0c09f0acdeba8f794a9a250c77be4a94444fce1e1d1385552fb6
- Signature: NotSigned
- Package inventory SHA-256: 5b01b396a81657f691072abdf1fbb579565eeef95b4bcc2dfff26f85e0372bdb
- Packaged payload: 416 verified files; SDK/runtime pins remain 10.0.401/10.0.12.

The earlier 3 October installer and evidence are preserved under artifacts/ui-review-2026-10-05/previous. This cycle did not execute the installer, alter browser registration, create publisher identities or publish artifacts. The release-evidence file in this candidate's directory binds the current build and process-smoke attestations to these hashes. Both records explicitly use the same executor/reviewer with independent=false.

## Executed checks

The application regression suite passed: 43 core, 146 Windows and 35 extension checks. Two existing release-promotion assertions and 30 verifier schema assertions passed separately. New popup checks exercise visible unknown/partial guidance, status-only recovery, historic-receipt caveats and transport-loss feedback. An actual browser render exposed and fixed a duplicate SVG/control ID missed by the mocked tests.

Ten browser-rendered popup fixtures passed in normal and forced colors, including duplicate-ID detection, full guidance preservation, 44-pixel buttons and 200-character destination layout. All ten images were visually reviewed. These are synthetic state responses in Chrome for Testing, not stable-browser/Native Messaging qualification. The guide verifies ten decoded images, five sections, zoom/Escape, navigation and three responsive widths.

Actual WPF observations covered five pages, first-run settings, a default change and Undo, name-dependent picker enabling, Tab/arrows/Space mode selection, and final accessible names at the minimum 840×620 window size. No note picker was committed. Tool focus/clipboard limitations and the isolated review arrangement are recorded in the design revision. This is not a representative usability study, Narrator test or full DPI/high-contrast qualification.

Packaged-host handshake/clean binary stdout, exact-origin refusal and truncated-input termination passed. User configuration bytes remained identical to the before-review hash; the synthetic default was restored and the empty fixture still has zero destinations. The review app was closed. Machine evidence, source hashes, screenshots and logs are retained under artifacts/ui-review-2026-10-05.

## Promotion remains withheld

Alpha artifact inspection passes; private beta is unqualified; RC and production fail signing and missing qualification. Stable Chrome/Edge, filesystem adversaries/faults, active-editor append, clean installer lifecycle, accessibility/privacy, performance/SBOM and provider qualification remain empirical work. The new risk entry K17 elevates journal quota, compaction and rollback. No expiry workaround or architecture expansion was implemented. No new recording or Obsidian observation is claimed.

## 6-Page UI Refresh (Nov–Dec 2026)

While the historical 5 October package hashes above are preserved untouched, the desktop UI and extension popup have been refreshed to six pages (**Home**, **Capture**, **Places**, **Rules**, **Browser**, **Help**) and seven popup fixtures (adding `rejected` and `unavailable`, auto-expanded `<details>`, and `#check` visibility rules). See the [visual simplification addendum](../design-review/VISUAL_SIMPLIFICATION.md), [UX architecture](../production-plan/UX_ARCHITECTURE.md), and rebuilt [illustrated guide](../../output/ui/BeamKeep-Visual-Guide.html) (synthetic 96 DPI captures retained under `artifacts/ui-review-2026-12-01/`). Rebuilding `package.ps1` / `BeamKeep-Setup.exe` is deferred to Stage 3 (`W-2`), and `Q1`–`Q3` remain open.
