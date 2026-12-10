# Engineering status

Latest entries: **9 December 2026 — Quick Capture validation, December runtime servicing, installed Brave live capture and standard-user installer lifecycle**, at the end of this log. See the [usability review](design-review/USABILITY_REVIEW_2026-12-09.md) and [Chromium walkthrough](INSTALLATION_WALKTHROUGH.md) for the public alpha walkthrough.

Previous entry: **3 December 2026 — Stage 3 sliced local commits, package/installer rebuild, SBOM, full verification, and independent review approval**, preserved below with its candidate hashes and review scope.

Previous entry (15 October 2026 — BeamKeep review and development toolkit): The review of `df61b75..16edfdd` found no actionable regressions; the existing build and full test script passed. The repository skill and two personal GitHub skills are ready. The GitHub plugin is installed and authenticated connector access to `teaamf/BeamKeep` is verified.

Latest work: [6 October handoff, refactor and gap integration](HANDOFF.md). The source was refactored without changing behavior. A1–A3 compile to IL identical to the baseline. A4–A7 restructure high-consequence code and are READY_FOR_REQUIRED_REVIEW, not accepted. Added a shared [native protocol contract corpus](../contracts/native-protocol-v1/README.md) checked by both suites, a [requirements ledger](REQUIREMENTS_LEDGER.md) enforced by `test.ps1`, a manifest-permission test for invariants I1/I6, explicit PowerShell 7 preconditions and `CLAUDE.md`. Checked under Windows PowerShell 5.1: 43 core, 157 Windows and 42 extension checks pass, and the ledger check passes. Not run: the PS 7 release-promotion smoke, packaging, the installer and release gates (PS 7 is not installed). No package, installer or browser artifact was rebuilt or executed, so the 5 October artifact hashes below describe the previous source. The repository still has no commits. Details: [plan and results](REFACTOR_PLAN_2026-10-06.md). Follow-up: committed on branch `workflow-handoff-2026-10-06`. An independent review found no regression, and the refactor is accepted for its stated scope. Under the portable PowerShell 7.5.11 in `.tools\pwsh`, the full `test.ps1` passes, including the release-promotion smoke. Packaging the new source still needs owner approval. Open finding F5: the host should return `unknown` instead of exiting on unexpected exceptions. Second session (uncommitted, READY_FOR_REQUIRED_REVIEW): [filesystem and protocol hardening](HARDENING_PLAN_2026-10-06.md), with 43, 174 and 45 checks passing.

Latest work: [5 October visual candidate](production/UI_CANDIDATE_STATUS.md). The Windows UI and popup now use symbols, concise labels, selection → place → note diagrams and expandable details. [Current illustrated guide](../output/ui/BeamKeep-Visual-Guide.html). The rebuilt unsigned installer has SHA-256 fb6d5eed139c0c09f0acdeba8f794a9a250c77be4a94444fce1e1d1385552fb6. Application regression checks, rendered popup fixtures, Windows UI observations and packaged-host smoke passed within their stated scope; beta/production qualification remains withheld. [Next milestone and journal risk](production/PRIVATE_BETA_CANDIDATE.md). The 3 October entry and older records below describe historical candidates.

Latest production work is recorded in [3 October implementation status](production/IMPLEMENTATION_STATUS.md): authenticated recovery across all write modes, operation-ID-only Check last save, independently rechecked browser/replay fixes, SDK/runtime servicing, locked restores and exact-artifact release gates. Final suite: 43 core, 146 Windows and 31 extension checks (220 total), plus promotion/verifier assertions. The 416-file matched package/installer is verified; unsigned installer SHA-256 `b6c34d26269a74ff248d5426c80939d31601d955cf3d699d8a9054071c59938e`. Alpha artifact gates pass; beta/RC/production are not qualified. Computer Use ended the new live attempt because the browser URL could not be verified confidently. Original settings were restored at revision 12, with synthetic notes retained. Details and remaining experiments are in the linked record; older entries below are historical.

## Objective

Build, independently audit, harden, package, ship and verify BeamKeep V1. Shipping and production distribution are not complete.

## Current cycle

- Bootstrap a repository-local .NET 10 SDK and reproducible build.
- Build the first Chrome/Edge -> native host -> configured Markdown destination create-new slice.
- Develop browser and core concurrently, then obtain blind audits.

## Evidence classification

FACT: workspace was empty at initial inspection. System dotnet host exists but no SDK was listed. Node 24.16.0 and npm 11.13.0 are available.

OPEN: real browser registration, Obsidian observation, append concurrency, OneDrive, Obsidian Sync, signing, store identities and public distribution.

## Release status

Not shipped. No compatibility or security audit has passed yet.

## Evidence update — 2026-09-08

- Latest automated results: 22 core, 27 Windows integration, and 4 extension protocol checks passed. Host/WPF builds completed with zero warnings/errors; extension build passed.
- Updated unsigned self-contained developer package created at artifacts/package/BeamKeep. Not a production release.
- Per-user developer Native Messaging registration executed for Chrome and Edge; real browser capture remains unverified.
- Independent filesystem auditor authored .audit-filesystem-current/Program.cs but hit a usage limit before completing review. Primary agent corrected raw-string interpolation syntax and executed it: all 16 checks passed. Coverage includes existing file/hardlink preservation, junction refusal, replaced-folder identity, configuration immutability, and malformed-message privacy. This is probe evidence, not independent audit approval.
- Chrome for Testing 152.0.7977.82 archive verified against the official HTTPS object checksum. Launch failed with repeated GPU/network child-process crashes (GPU exit -1073741790), including a software-rendering retry. Browser sandbox was not disabled. Logs: .cache/chrome-launch.log and .cache/chrome-launch-software.log.
- Next: resolve browser launch environment, exercise real settings onboarding and browser capture, complete independent audits, implement recovery/append, and continue compatibility/release work.

## Capture validation repair — 2026-09-08

Browser capture now checks the current host text/byte, title, URL, UUID, timestamp and control-character limits before sending. Removed the misleading 500 KB message. Opaque frame provenance is accepted for the host's fallback routing policy. Keyboard invocation now explains busy/pending states. Pending chooser data has a two-minute timer while the worker is alive (worker termination also discards its memory); browser lifecycle behavior still requires real-browser tests.

Validation: five extension protocol tests passed, including host-limit and opaque-frame regressions; TypeScript/bundle build passed. No new browser compatibility claim. These are current slice limits, not a permanent product scope decision.

## Browser lifecycle regression coverage — 2026-09-08

Added extension/test/lifecycle.test.mjs, executing the bundled background worker in a fresh VM with mocked Chrome events, native ports and a deterministic clock. Five behavioral cases pass: disconnect never retries; timeout ignores late confirmation; chooser expiry prevents delivery; valid choices preserve operation identity while untrusted senders cannot choose; cancellation prevents later delivery. All ten extension tests pass. These tests cover worker logic, not actual browser service-worker suspension or Native Messaging platform behavior; Chrome/Edge end-to-end verification remains required.

## Native framing hardening — 2026-09-08

NativeSession now clears the allocated message buffer when the input body is truncated or its read throws, as well as after parsing. Added regressions for truncated prefixes/bodies, invalid UTF-8, nested duplicate/unknown fields, and unchanged destination after malformed frames. Integrated test.ps1 completed successfully: 22 core checks, 37 Windows integration checks, 10 extension tests. Buffer cleanup is source-reviewed; these tests verify failure/write behavior, not a managed-memory forensic guarantee. Developer package must be refreshed before testing this host change through a browser.

## Artifact integrity repair — 2026-09-08

Required projects and extension inputs now fail explicitly when absent. Refreshed build, tests (22 core / 37 Windows / 10 extension) and self-contained developer package passed. Fixed stale checksum-manifest self-inclusion. New verifier exposed missing localized runtime subdirectories in the original inventory; recursive hashing now covers them. Verified all 411 actual package files. Synthetic altered-content detection passed before recursive expansion. Package remains unsigned; integrity checks are not production release approval.

## Configuration size consistency — 2026-09-08

ConfigurationStore.Save now serializes and checks the same 1 MiB limit enforced by Load before creating/replacing configuration files. This prevents saving settings that the next process cannot read. Regression checks prove oversized saves are refused and existing bytes/revision remain unchanged and readable. Windows integration checks: 39 passed; core checks: 22 passed. Host package requires refresh for this source change.

## Packaged native-host process smoke — 2026-09-08

Added scripts/smoke-native-host.ps1 and ran it against artifacts/package/BeamKeep/BeamKeep.Host.exe. Passed actual-process binary handshake with request correlation and clean stdout/stderr, unapproved-origin exit 2 with no output, and truncated request termination with no response. Uses redirected binary streams, a bounded 10-second process timeout, and no capture delivery or user note access. This validates packaged process startup/protocol behavior, not Chrome/Edge integration. The package predates the configuration-size source repair, which still needs inclusion in the next package refresh.

## Desktop destination check — 2026-09-08

Added a Check destination button that reopens and validates the configured folder through SafeVault.Authorize, then compares both authorized identities. It performs no note write and explicitly does not claim write permission or remote synchronization. Replacement/unavailability responses give corrective steps. Settings-save errors now distinguish oversized/invalid configuration from storage failures. WPF runtime UX/accessibility verification remains pending; this feature is not independently audited.

## Routing configuration consistency — 2026-09-08

ConfigurationStore rejects invalid hostnames and empty/duplicate rule IDs before replacing settings. The desktop editor and settings store now use the routing engine's hostname validation, removing divergent domain checks. Three regressions verify bad rules cannot replace the saved configuration. Integrated results: 22 core checks, 42 Windows checks, 10 extension tests passed. WPF build also passed. Independent review/runtime UI verification and package refresh remain required.

## Capture feedback — 2026-09-08

Successful capture no longer automatically opens the extension popup; badge/title retain confirmation. Empty destination lists and SETUP_REQUIRED now explain that the user should add a destination in BeamKeep and recapture, with no save claimed. Two added worker regressions pass; all 12 extension tests and TypeScript/bundle build passed. Real-browser focus/accessibility behavior remains unverified.

## Popup progress completion — 2026-09-08

Popup opened during saving now requests status every 250 ms only until completion, keeping controls disabled while saving. No capture resend is used. A bundled-popup VM regression verifies saving-to-confirmed display, control state, stopping refresh, and status-only requests. All 13 extension tests and TypeScript/bundle build passed. This is simulated DOM/event evidence; actual browser popup behavior remains pending.

## Developer onboarding documentation — 2026-09-08

README now documents actual build/test/package/check scripts, per-user registration, unpacked extension directory, fixed development ID, destination setup, result semantics, recovery and unregister. Browser development installation steps checked against official Chrome and Edge documentation linked in README. Desktop browser page updated to match. WPF build passed with zero warnings/errors. This repairs missing/misleading instructions; real user onboarding is still unverified and not release-ready.

## Append source identity foundation — 2026-09-08

Added destination-neutral SourceIdentity v1 using the existing HTTP(S) normalizer, fragment exclusion and a domain-separated SHA-256 key. Preserves scheme, path case, query values/order; does not strip tracking parameters or resolve redirects. Original capture URL remains provenance. Seven new regressions pass (29 core checks total). This primitive is not wired to delivery yet and does not make append available. Next append obligations: managed-file ownership, operation replay checks, exclusive handle/write verification, bounded file sizes, partial/unknown crash semantics, and independent audit. Source URL frame/page selection must be explicit at integration.

## Managed append-note format candidate — 2026-09-08

ManagedNoteFormat defines a versioned source header and length-delimited capture blocks with operation IDs, SHA-256 checksums and completion markers. Parser is bounded at 16 MiB per note and 2 MiB per block; rejects truncation, repeated IDs, altered bytes and unrelated content. Five new Windows regressions passed (47 Windows checks, 29 core checks). Not wired into delivery. Checksums are alteration detection, not authentication; authorization remains a filesystem concern. Current candidate refuses edited managed blocks, preserving files by refusing mutation; user-edit UX, recovery, concurrent writers, disk failure and independent review remain required before enabling append.

## Experimental filesystem append — 2026-09-08

SafeVault.Append now uses pinned destination handles, a digest-only managed filename, exclusive OPEN_ALWAYS file access, reparse/hardlink checks, full managed-format validation, replay refusal, bounded size and flush/readback verification. Original bytes remain unchanged on validation/replay/lock failures. Partial status is returned after a mutation begins and an error occurs. Six integration checks pass: initial creation, second append, two intact operations, unchanged replay, locked-file rejection, edited-file preservation. Integrated totals: 29 core / 53 Windows / 13 extension passed. Not connected to NativeSession or desktop mode selection yet. Multi-process racing, crash/disk-failure injection, hardlink attack against append, recovery, user-edit UX, real Obsidian interaction and blind audit remain required. No production append claim.

## Append concurrency and hardlink regressions — 2026-09-08

Added 12 competing task writers against one source note; completed file operation IDs exactly matched confirmed receipts, with other outcomes limited to busy rejection. Added a pre-existing hardlink to a synthetic outside sentinel; append refused it and preserved target bytes. Four new checks passed (57 Windows / 29 core). This is one-process task concurrency, not multi-process or crash validation. Append remains experimental and not connected to browser delivery.

## Native append integration — 2026-09-08

NativeSession now delivers mode=append configurations using SourceIdentity and SafeVault.Append. Create remains default. Identity uses frame URL when present, otherwise page URL; opaque frames are explicitly rejected for append. Four new integration regressions pass: configured delivery, second source capture, fragment grouping, and opaque-frame rejection. Windows checks: 61, core: 29. Independent append audit requested and running. Desktop mode selection, packaged/browser testing and failure/recovery gates remain unfinished; this is experimental development behavior.

## Append audit and refreshed developer package — 2026-09-23

Independent blind append review in docs/audits/append-review.md found no reproducible defect in SafeVault, managed-note format, native routing or source identity. Its linked-source probe ran 400 concurrent attempts over 20 rounds; all 52 confirmed operation IDs were present, while other requests reported busy. Replay, unrelated-edit preservation and invalid keys were checked. The report explicitly excludes crashes, power loss, disk full/device failure, malicious filesystem races and cross-process concurrency. Reviewed source hashes match current SafeVault.cs, ManagedNoteFormat.cs, NativeSession.cs and SourceIdentity.cs.

Desktop destination setup now offers create (default) and append-per-source (experimental). Current integrated run passed 29 core checks, 61 Windows checks and 13 extension tests; Debug builds passed with zero warnings/errors. Release developer package was refreshed, all 411 files verified, and packaged host passed handshake, unapproved-origin and truncated-request process smoke checks. This remains an unsigned developer build. Chrome/Edge capture, live WPF onboarding, Obsidian observation/sync compatibility, append crash/disk failure, accessibility, performance, production installer/signing/distribution and post-release smoke are unverified.

Repository and packaged README were aligned, then package.ps1 was rerun. Final package check again verified all 411 files; packaged-host handshake, origin-denial and truncated-frame smoke checks passed after the final package refresh.

## Installer lifecycle hardening — 2026-09-23

Closed the blind installer review's actionable findings: first install now refuses package-file collisions; setup checks direct and Edge-fallback host registrations across user/machine hives and registry views; ARP cleanup preserves unrelated values/subkeys; and uninstall refuses to proceed while BeamKeep is running or any installed package file cannot be opened exclusively. It deletes only inventoried package files and generated host files, verifies removal before clearing owned registrations, and removes only empty package directories. The lifecycle smoke no longer reports a skipped conflict test as success and now covers these refusal and preservation cases.

The first full lifecycle run exposed a Windows PowerShell 5.1 JSON-array shape difference in the uninstall readiness check: it treated all package filenames as one path and returned generic exit 13. The readiness script now reads the JSON as one input object and normalizes the legacy array shape. Direct PowerShell 5.1 checks returned 0 when ready and 12 with a package file locked. The rebuilt installer then passed the full lifecycle smoke, including setup collision/registration/ARP refusals, successful per-user install and host handshake, running-app and locked-file refusal without registry changes, and normal uninstall preserving an unrelated file, ARP data, and user settings.

Integrated tests passed: 29 core, 61 Windows integration, and 13 extension checks. Package integrity verified 416 listed payload files; the packaged-host handshake, unapproved-origin rejection, and truncated-input checks passed. Installer signature state: unsigned 0.1.0-alpha; it is not a production release. A fresh independent blind release review is pending. Real Chrome/Edge capture, Obsidian runtime/sync behavior, OneDrive, performance, accessibility, signing, store distribution, and post-release verification remain unverified.

The README-bearing installer recorded above was superseded by the 2026-09-24 installer-source hardening below.

## Scenario run record — 2026-09-24

The repository test.ps1 harness was rerun for the requested usage-scenario record. It passed 29 Core checks, 61 Windows integration checks, 13 extension logic tests, and both release-promotion assertions. The full case-by-case record is in [SCENARIO_RUN_LOG.md](SCENARIO_RUN_LOG.md). This is synthetic automated coverage, not a screen recording or live Chrome/Edge session. Real browser capture, live Obsidian observation, Sync, and OneDrive remain unverified; the MV3 chooser tests simulate time but do not simulate service-worker termination. The test run emitted a non-failing npm warning about the local allow-scripts config setting.

## Installer follow-up hardening — 2026-09-24

Fresh source review findings were addressed: setup rejects reparse points in the selected install-root ancestry and package directories; first-install collision checks preserve empty package and Start-menu directories; first-install host-manifest failure deletes copied package files and removes a newly created install root without dialogs in silent mode, while preserving a root that pre-existed setup. Uninstall checks install-root ancestry, package directories/files, and reparse attributes before mutation; it verifies shortcut deletion before deleting `Uninstall.exe`, so a late failure leaves the registration and retry path. Package and installer promotion now keeps both prior artifacts until the new pair is promoted and package verification succeeds; a promotion exception rolls back the new artifact and restores available backups.

The expanded final-installer lifecycle smoke passed: colliding file/directory, empty Start-menu folder, and setup junction refusal; controlled failing-manifest rollback for both new and pre-existing empty roots; unowned Chrome and Edge-fallback registration and ARP refusal; per-user install, manifest and native-host handshake; uninstall junction, running-process, locked-file, and late protected-shortcut refusals; late-failure retry; normal uninstall preserving an unrelated file, ARP values/subkeys, and user settings. The harness restored the exact four pre-existing per-user Chrome/Edge development registrations. No installed smoke tree or BeamKeep process remained after completion.

`test.ps1` passed 29 core checks, 61 Windows integration checks, and 13 extension tests. Its new release-promotion regression forced installer promotion to fail after package promotion and verified restoration of the prior matched pair, then verified a successful pair promotion. Final package verification covered 416 listed payload files. The packaged native host passed handshake, unapproved-origin rejection, and truncated-frame process smokes. The final alpha installer is 61,976,879 bytes, SHA-256 `267D52E0A7FFB289D9BC80012E4B7110A53BCBF4CA07A259191CA671E021D72B`, Authenticode `NotSigned`. A fresh independent blind release review is pending. Real Chrome/Edge capture, live Obsidian behavior and sync compatibility, OneDrive behavior, accessibility/performance, signing, store distribution, and post-release verification remain unverified; this remains an unsigned alpha and is not a public production release.


## Review and rebuild — 2026-10-02

Reviewed the product contract and the core, Windows delivery/configuration, browser worker/popup, desktop settings and packaging code. See [findings and repair details](REVIEW_REBUILD_2026-10-02.md).

Repairs: session-memory chooser recovery and wall-clock expiry; interrupted delivery restores UNKNOWN without resend; popup expiry/checking refresh without replacing focused choices; guarded settings commits prevent stale-window overwrite and offer Reload saved settings; bounded 256 KiB native responses support all valid Unicode destinations; new profiles use a destination-neutral Markdown adapter while preserving legacy obsidian IDs.

Final build.ps1 and test.ps1 passed: Host and desktop built with zero warnings/errors, extension compiled, 29 core checks, 69 Windows checks, 23 extension tests, and both release-promotion assertions passed. The optional real Chrome session probe failed at launch: GPU process exit -1073741790 and browser exit 3221225477; none of its runtime assertions ran. The browser sandbox was kept enabled. Session-recovery evidence is therefore simulated worker/popup regression evidence, not live Chrome qualification. Earlier note-taking footage remains evidence of synthetic Chrome for Testing capture with the previous extension. No new Edge, Obsidian Sync, OneDrive or production-release claim.

The reviewed source was repackaged successfully. The final package and matching installer were promoted together; all 416 payload checksums verified. Packaged native-host handshake/clean stdout, unapproved-origin refusal and truncated-request termination passed. Rebuilt installer: 61,979,724 bytes, SHA-256 4ba1e7c236f18ed80e313952bfb9d4aa3cc7b8215018924337d9ed694df5872a, Authenticode NotSigned. No installation or public publishing performed; the unchanged installer lifecycle was not rerun in this repair cycle. Restart the desktop app and reload the unpacked extension to use this source revision.

## Existing-note destination feature — 2026-10-02

Implemented the requested destination for an arbitrary existing Markdown note. Windows settings adds “Append to an existing note,” chooses a vault and a UTF-8 `.md` file inside it, shows the selected path, and checks the file without writing it. Domain rules and defaults can route multiple websites into that one note. Local Markdown remains independent of Obsidian.

The new `append-existing` mode preserves existing note bytes, frontmatter, UTF-8 BOM/Unicode and paragraph separation; new blocks follow the existing CRLF convention. Notes remain editable between captures, including editor saves that replace the file at its authorized name. Root/folder identities remain pinned and each opened file must be an ordinary local NTFS file with one link. Missing files are not recreated. Size and encoding failures, hardlinks and note locks are refused before mutation. Managed per-source append retains its prior ownership checks.

Operation reservations are flushed under the guarded local configuration directory before appending. They prevent repeat delivery across native sessions, processes, note rewrites and different existing-note destinations; interrupted reservations produce UNKNOWN rather than another write. Reservations store no capture body, URL or path and persist indefinitely. Browser feedback now explains busy, missing, changed, oversized and non-UTF-8 destinations. See [design and recovery details](EXISTING_NOTE_DESTINATIONS.md).

Tests passed: 29 core, 113 Windows integration, 23 extension, and both release-promotion assertions. New coverage includes actual separate-process writers and competing processes sharing one operation, alongside user edits/replacement, unsafe filenames, encoding, size limits and legacy configuration compatibility. Debug builds passed with zero warnings/errors; release publishing and extension compilation passed. Package promotion succeeded, all 416 payload checksums verified, and the packaged native host passed handshake, origin refusal and truncated-input process checks. An attempted external checksum check while promotion was still running encountered a file lock; the check passed after packaging completed.

Updated unsigned installer: 61,985,074 bytes, SHA-256 `b7a5cf32307723923de671d4e0fd1c61f1e7516a856db4e3ebabcb518d299c69`, Authenticode NotSigned. The rebuilt desktop app was launched for a native settings-screen check. No installer execution or new screen recording was performed in this feature change. Physical power-loss/device-failure and disk-full injection, malicious filesystem races, stable Chrome/Edge qualification and Obsidian Sync/OneDrive compatibility remain unqualified. Earlier walkthrough notes and video evidence were preserved.
## Design advice refactor and illustrated guide - 2026-10-02

Assessed all 550 numbered items from the four supplied advice documents individually. [Tip-by-tip decisions](design-review/TIP_REVIEW.md) preserve source order, advice/agentic interpretation, agreement or adaptation rationale and related files. [Refactor details](design-review/REFACTOR.md) cover the resulting changes and evidence. Counts: 228 applied/reinforced, 147 adapted with limits, 61 preserved, 20 deferred, 94 not applicable.

The desktop UI now has five workflow-oriented pages, consistent shared controls/focus/labels, conditional destination-mode instructions, inline rule editing, no-write routing previews and guarded settings undo. The monolithic UI is split into page files; ConfigurationEditor separates persistence/state and WriteModes centralizes compatible mode IDs/descriptions. New pages reset scroll position; a populated destination filter remains accessible as the list becomes shorter. The extension popup has the same restrained presentation and clearer status/instructions. Existing native and filesystem protections were retained.

Checks passed: 43 core, 121 Windows integration, 23 extension, plus both release-promotion assertions. Release publishing and extension compilation completed. Final matched package/installer promotion succeeded, all 416 package checksums verified and native-host handshake, origin refusal and truncated-input checks passed. One earlier initial host startup timed out; subsequent checks, including the final package, passed. Latest unsigned alpha installer: 62,017,573 bytes, SHA-256 `4cf3fde11b43385728d72f27a7578db1362d352746a3f97ea13613bda3089046`, Authenticode NotSigned.

The 16-page searchable illustrated guide and matching self-contained HTML are in output/pdf. It includes 12 real screenshots, an app/feature relationship map, setup/use, X/Y routing to folders or one existing note, local receipts, recovery, architecture and explicit future/qualification boundaries. Every rendered page was inspected; final pages match approved renders. Web image decoding, zoom, navigation and widths 1200/720/390 passed. Source content and rebuild/validation scripts are retained.

Five synthetic examples used real NativeSession/local delivery; a sixth used the actual Chrome for Testing extension and packaged host. Obsidian displayed the existing guide log with original content plus X/Y captures. Original app destinations/rules were restored at revision 10 and verified against the backup; guide notes remain in their dedicated vault. Earlier walkthrough video/notes were preserved. No installer execution, public release, new cloud/global-capture feature or broad accessibility/sync qualification was claimed.


## Filesystem and protocol hardening - 2026-10-06 (second session)

Plan, gap table and results: [HARDENING_PLAN_2026-10-06.md](HARDENING_PLAN_2026-10-06.md). The work is uncommitted in worktree `inspiring-moore-3f386b` on top of `94e0745`. Status: READY_FOR_REQUIRED_REVIEW.

Findings and fixes. Each has a check that failed before its fix.
- **Long paths (product limitation, not only test layout).** `BeamKeep.Host.exe`, `BeamKeep.App.exe` and the test executable embed the default apphost manifest without `longPathAware`. So `SafeVault`'s own `CreateFileW` calls fail at MAX_PATH whatever `LongPathsEnabled` says, and the failure is reported as `DESTINATION_UNAVAILABLE`. A folder path of about 182 characters is enough to break group-by-source notes. The fix is a canonical-path wrapper that adds the `\?\` prefix.
- **Review finding F5.** An unexpected adapter exception now returns a journaled `unknown/DELIVERY_INTERRUPTED` instead of ending the host. An unlisted journal exception returns `unknown/JOURNAL_UNAVAILABLE`. No wire value changed.
- **Pre-existing junction TOCTOU (found by the independent review).** Replacing the pinned destination folder with a junction after `OpenChain` redirected create-new and group-by-source writes outside the vault. Notes are now opened relative to the pinned folder handle with `NtCreateFile`.
- **Non-canonical data directory.** Rejected before the `\?\` prefix could reinterpret it.
- **Gap integration.**
  - Static no-egress checks for the extension and the native assemblies (I6).
  - A namespace-replacement race campaign (F1).
  - Ledger rows F6, I6, I8, D3 and F1 updated.

Checked: 43 core, 174 Windows (157 + 17) and 45 extension (42 + 3) checks pass. The ledger check passes (132 cited checks). The PowerShell 7 release-promotion smoke passes 2/2. Host and app builds have zero warnings. The Windows suite passed in 3 consecutive runs. A fresh-context review found no regression; its findings were fixed, or accepted where noted in the plan.

Not run: a machine with LongPathsEnabled=0, the settings app on long paths, packaging, the installer and release gates (owner approval), stable browsers, runtime egress observation, physical fault injection. Journal and reservation files are still opened by path under `%LOCALAPPDATA%\BeamKeep`.

Packaging follow-up (2026-10-07, owner-approved; commit `749b71a`):
- `package.ps1` under PowerShell 7.5.11 built the self-contained package (416 files, checksums verified) and the unsigned installer `artifacts\release\BeamKeep-Setup.exe`: 62,079,640 bytes, SHA-256 `f96d1b3cff16aac2d4cdc35fafae35080e3ab82d3f2aefb72078abfc689df431`, Authenticode NotSigned.
- `verify-package.ps1` passed.
- `smoke-native-host.ps1` passed: handshake with clean stdout, unapproved-origin refusal, and clean exit on a truncated request.
- `verify-release.ps1 -Stage alpha`: **alpha pass**. private-beta is unqualified; rc and production fail on missing reviewed evidence and signing.
- The packaged `BeamKeep.Host.exe` also lacks `longPathAware`, as expected. Long-path writes depend on the `\?\` change, which the suite checks in a non-aware process.

Not run: installer execution, browser registration, signing and publishing.

SBOM (2026-10-07): new `scripts/write-sbom.ps1` (PowerShell 7) re-verifies the package and writes CycloneDX 1.5 `artifacts\production\sbom.cdx.json` from the built files. Contents:
- the shipped .NET and Windows Desktop runtimes 10.0.12 (MIT)
- the NSIS 3.12 installer stub (Zlib, mixed-license note)
- 3 build-only npm packages (the extension bundle imports no npm code)
- all 416 package files with SHA-256
- the installer hash

This is inventory only. The `sbom-and-dependencies` cases `third-party-notices`, `license-review` and `vulnerability-review` still need a human reviewer, and transitive build-tool packages are not listed.

## Release-evidence groundwork - 2026-10-07

No approval-gated step was taken: no installer run, no browser registration, no journal code change, no merge. Added:
- **Accessibility (automated part of `uia-names-and-states`):** new `scripts/check-uia-names.ps1` opens the real settings UI through `tools/BeamKeep.UiReview` against its synthetic store and visits all 5 pages. It fails on unnamed interactive controls or enabled controls without keyboard reach.
  - Finding, fixed in `SettingsWindow.Render`: the page scroll area was an unnamed tab stop, announced only as "pane". It is now named after the current page.
  - The first oracle draft flagged the standard WPF scrollbar parts. They are now excluded with a stated reason.
  - Result: 62 (configured) and 56 (empty) interactive controls pass, with no warnings. Narrator wording, focus order, contrast and DPI remain manual.
- **Journal compaction design (K17):** [JOURNAL_COMPACTION_DESIGN.md](production/JOURNAL_COMPACTION_DESIGN.md) proposes sealed, HMAC-pinned segments that keep every operation ID, gives a crash-point table, flags a downgrade hazard that needs an owner decision, and includes a qualification plan. No code changed.
- **Third-party notices draft:** [THIRD_PARTY_NOTICES.md](production/THIRD_PARTY_NOTICES.md) is generated from the SBOM. License review is still human. The repository has no license of its own yet.

Checked: build with zero warnings; 43 core, 174 Windows and 45 extension checks; ledger; release smoke; UIA audit in both modes. The 7 October package and installer (`f96d1b3c…`) predate the scroll-area naming fix. Repackaging was not repeated.

## Journal compaction stage 1 - 2026-10-07 (owner-approved)

Implemented [JOURNAL_COMPACTION_DESIGN.md](production/JOURNAL_COMPACTION_DESIGN.md) stage 1:
- `OperationJournal.Begin` and `Status` read HMAC-pinned sealed segments.
- An internal `Compact()` exists, and no shipped code calls it. This is the downgrade control: this release reads segments, and a later release can enable compaction.
- Error codes, the v1 live-record format and protocol v1 are unchanged. With no `segments` folder, behavior is identical to before.

Independent review (fresh-context agent, two passes) found and verified fixes for:
- a missing manifest re-opening replay (High against D5)
- cleanup deleting listed or unexplained segments
- case-sensitive name matching
- non-durable renames, now `MoveFileEx` write-through with the `\?\` form
- an unrealistic ceiling, now 250,000, with an indexed reader required before enabling
- weak oracles, now mutation-tested: M6–M12 are all caught

Checked: 43 core, 197 Windows (+23 compaction checks, ledger row D7) and 45 extension checks; ledger 152 cited checks; release smoke; build with zero warnings.

Not run: real process-kill or power-loss compaction, cross-process `Compact` vs `Begin` races, performance at the ceiling, and installer downgrade refusal (option A).

Merge and packaging (2026-10-07, owner-approved):
- `workflow-handoff-2026-10-06` was fast-forwarded to `22953c4` (local, not pushed).
- In the main checkout, `build.ps1`, `test.ps1` and `package.ps1` passed under PowerShell 7.5.11:
  - 0 warnings
  - 43 core, 197 Windows and 45 extension checks
  - ledger: 152 cited checks
  - release smoke: 2/2
  - package: 416 checksums verified
- Unsigned installer: 62,097,654 bytes, SHA-256 `2145c81ec98130d8668141e95364e000ed4a85676e6765428bc342b356622ab5`.

Owner-approved but blocked by this session's permission policy ("unauthorized persistence" on HKCU registry writes):
- `register-dev-host.ps1`
- the installer lifecycle smoke
- stable Chrome/Edge testing

None ran, and the registry is unchanged. Commands for the owner are in HANDOFF §9.

## BeamKeep review and development toolkit - 2026-10-15

Scope approved by the owner: read-only review of `df61b759e15057a1a3c442ff7ab0ae9c990e6614..16edfdd069098ba0bdaaed07c4b8993b2f71bf3c`, GitHub toolkit setup, and an instruction-only repository skill. HEAD remained `16edfdd`; the checkout was clean before this session. The review completed before the setup changed tracked documentation or added skill files.

**Review: No findings.** Inspected the complete 43-file diff, surrounding implementation, callers, test additions, contract corpus, scripts, and documentation. Coverage included protocol bounds/validation, filesystem containment and long paths, configuration mutex/revision behavior, journal authentication/replay protection and staged compaction, extension lifecycle behavior, and tooling. No discrete introduced regression met the actionable-findings criteria. This was a direct agent review with prior project records available, not a blind fresh-context evaluation or external security sign-off.

**Done and checked:**

- `build.ps1` under bundled PowerShell 7.5.11: host and WPF builds passed with 0 warnings/errors; TypeScript and extension bundling passed. npm emitted the existing unknown `allow-scripts` configuration warning. [Build log](../artifacts/review-toolkit-build-unrestricted-2026-10-15.log).
- Full `test.ps1`: **43 core, 197 Windows integration, and 45 extension checks passed**; ledger verified **34 requirements and 152 cited checks**; both synthetic release-promotion assertions passed. The namespace campaign exercised 381 writes (82 confirmed), 3 junction swaps and 3 folder swaps. [Test log](../artifacts/review-toolkit-tests-2026-10-15.log).
- Actual toolchain: .NET SDK 10.0.401, PowerShell 7.5.11, Node v24.16.0. Locked restores were retained. An initial sandboxed build and its diagnostic rerun failed with `Build FAILED`, 0 compiler errors; the unchanged build passed with normal process access. Both failed logs remain in `artifacts/`.
- Created [beamkeep-development](../.agents/skills/beamkeep-development/SKILL.md), with UI metadata, automatic discovery enabled, and no scripts or runtime dependencies. It routes engineering tasks through existing project sources, keeps reviews read-only, documents locked build/test commands, preserves compatibility/replay/privacy invariants, and retains high-consequence evidence requirements and existing approval boundaries.
- The bundled skill validator passed for the new repository skill and both curated skills. All 7 repository skill links resolve. Manual routing walkthroughs covered development, explicit-range review, a clean checkout without a target, an unrelated Windows project, and product-use capture. [Routing check record](../artifacts/review-toolkit-skill-routing-2026-10-15.md). These were author checks, not independent model evaluations.
- Installed `gh-address-comments` and `gh-fix-ci` from `openai/skills` into the default personal Codex skills folder, preserving existing installations. They are available on the next turn. The custom BeamKeep skill stays in this repository.
- GitHub CLI authentication and read-only access to `teaamf/BeamKeep` were verified. The default branch is `main`; the repository currently has no Actions workflows. No PR, issue, comment, or remote repository state was changed.

**GitHub plugin installed and verified:** the plugin changed to installed during this session, and its local manifest confirms version `0.1.12-5f7cd798dc99`. Connector tools became available before delivery. Authenticated-profile lookup confirmed account `teaamf`, and repository metadata lookup through the connector succeeded for private repository `teaamf/BeamKeep`, with default branch `main` and read access. Both connector and CLI repository access are now verified; no connection blocker remains. No permission settings or remote repository state were changed.

**Not run or claimed:** no new physical power-loss or process-kill compaction campaign, cross-process compaction races, ceiling benchmark, stable Chrome/Edge qualification, installer lifecycle, UIA rerun, runtime egress observation, packaging, signing, publishing, or release promotion. The promotion assertions above used synthetic workspace fixtures. No product qualification or independent-acceptance status was advanced. Application source, protocol values, persisted formats, acceptance checks, and lockfiles are unchanged; no application fixes, commits, pushes, or host registration were performed.

Next ready action: invoke `$beamkeep-development` for the next engineering task. The installed GitHub connector and the two personal GitHub skills can support separately scoped PR/CI work; no follow-up installation or connection is required for this setup.

## BeamKeep hands-on app scenarios - 2026-10-16

The owner requested broad use of the app through computer-use, then approved registration of the existing development host and a disposable browser profile. Work spanned 15-16 October on source `16edfdd069098ba0bdaaed07c4b8993b2f71bf3c`; the original checkout and its uncommitted toolkit work were preserved. [Scenario report](audits/APP_SCENARIOS_2026-10-16.md).

**Checked:** 42 grouped exploratory desktop scenarios: **41 passed and one exposed a crash**. Coverage included configured and empty first-run UI, successful authorization of all three destination modes, Unicode drafts, both picker cancellations, routing validation and preview, default/rule changes and Undo, ordering, stale-window save and Undo refusal, restart persistence, compact layout, locked/missing/replaced destinations, invalid note encoding, the 16 MiB limit, and malformed-settings startup/reload recovery. These are scoped manual observations, not acceptance-test counts. The UI fixture and existing guarded restoration tool rebuilt with locked restores and zero warnings/errors; SDK 10.0.401, PowerShell 7.5.11 and Node v24.16.0 were observed. The apphost-launched UI fixture used installed .NET 10.0.11, as identified by its crash event.

**Confirmed defect [P2]:** if a settings file becomes malformed after a valid window is open, clicking Use as default terminates the settings process with an uncaught `JsonReaderException`. The stack reaches `ConfigurationStore.Save`'s revision reload and the exception filter in `SettingsWindow.cs:124`. Startup and Reload fail gracefully; this commit path does not. The same filter and revision-load path exist at `df61b75`, so this is a pre-existing defect, not a regression introduced by either previously reviewed range or PR #1. [Recorded event and stack](../artifacts/hands-on-2026-10-15/settings-corruption-crash-events.json). No application fix or acceptance-test change was made.

**Browser/native setup checked:** the real extension loaded with its expected ID in a disposable Chrome for Testing 152.0.7977.82 profile, and its Connect UI reported Windows companion is connected. The existing packaged-host smoke separately passed handshake/clean stdout, unapproved-origin refusal and truncated-input handling. [Host log](../artifacts/hands-on-2026-10-15/packaged-host-smoke.log). Chrome for Testing is not stable Chrome/Edge qualification. The installed Playwright runtime supported page inspection after the CLI download failed on npm DNS; normal process access resolved restricted-process loopback access.

**Blocked/unrun:** Computer Use stopped browser interaction because it could not confidently determine the current browser URL to enforce policy. That safeguard was not bypassed. No browser capture command or browser-to-note save was completed. Shortcut/context-menu delivery, chooser delivery/cancel/expiry, iframe and editable/password selection, worker/browser restarts, disconnect recovery and Check last save after a real capture remain unverified here. Obsidian/sync, OneDrive, Narrator, wider DPI/contrast checks, installers, ceiling benchmarks and physical fault qualification were not run. The full regression suite was not repeated in this hands-on phase; prior review/CI evidence remains separate.

**Restored and retained:** the original empty live settings (revision 12) were restored with the existing revision guard at **revision 17**, then verified in the reopened actual app. The isolated fixture retains its original settings semantics at revision 15; temporary malformed files were restored byte-for-byte. Its synthetic vault file inventory/hashes match the pre-fault snapshot, and its original folder identity was restored. The browser vault's only Markdown fixture retains its initial hash. No notes or replay-protection records were deleted or rolled back. [Restoration assertions](../artifacts/hands-on-2026-10-15/restoration-verification.json), [desktop observations](../artifacts/hands-on-2026-10-15/desktop-observations.txt), [artifact hashes](../artifacts/hands-on-2026-10-15/tested-artifact-hashes.json).

The disposable browser and loopback server are closed; profiles remain under ignored session artifacts. Small browser harnesses/evidence remain uncommitted under `output/playwright/beamkeep-2026-10-15`. The approved Chrome/Edge development-host registration remains, pointing to the existing packaged host; it was not removed because the real registry's pre-registration state was not authoritatively snapshotted. No installer, application source edit, protocol/format change, commit, push, PR change or posted review comment occurred during this phase. No qualification status was advanced. Remaining work is a separately scoped crash fix and browser capture testing on a surface whose URL Computer Use can verify.

## MolliKey composition redesign research - 2026-11-16

Research only; no product code, tests, config or contracts changed.

- **Checked:** read MolliKey (read-only), its 18 Jul 2026 naming transcript, and BeamKeep's code, contracts, ledger and tests. Produced `reports/MolliKey composition redesign for BeamKeep.md` (target architecture, pattern mapping, frozen-contract table, eight-phase plan) with supporting notes in `research_notes/MolliKey composition redesign for BeamKeep/`.
- **Found (unfixed):** P2 — `SettingsWindow.cs:124` catch filter misses the `JsonException` raised by the revision reload in `ConfigurationStore.Save`, so "Use as default" can crash when the settings file turns malformed while the window is open. Proposed as Phase 0.
- **Unchecked:** DOMAIN_MODEL, WINDOWS_ARCHITECTURE, UX_ARCHITECTURE, REFACTOR_PLAN and HARDENING_PLAN not reconciled with the plan; no full wire error-code inventory; `File.Replace` power-loss durability unestablished.
- **Not run:** build.ps1, test.ps1, packaging.

## Redesign Phase 0: settings crash fix and proposed decisions - 2026-11-16

Owner asked to start Phase 0 of the [redesign plan](../reports/MolliKey%20composition%20redesign%20for%20BeamKeep.md). Configuration code is high consequence, so this finishes as **READY_FOR_REQUIRED_REVIEW**, not accepted. Nothing committed.

**Changed:**
- `ConfigurationEditor` (BeamKeep.Windows, used only by the settings app and tests): `Commit` and `Undo` now turn a `JsonException` from the store's revision reload into `BeamKeepException("CONFIGURATION_UNREADABLE")`. The store still refuses before writing; no store, host, protocol, journal or persisted-format code changed. The new code is app-local and never reaches the wire.
- `SettingsWindow.Commit`: message for `CONFIGURATION_UNREADABLE` ("Saved settings changed and can no longer be read. Nothing was overwritten…") and `JsonException` added to the fallback filter as defence in depth.
- Two new checks: `settings that become unreadable after opening refuse a commit without replacement` and `… refuse an undo without replacement`, cited under ledger row C3.
- DECISION_LOG D17–D20 added as **proposed, awaiting owner acceptance**: vocabulary, closed-world data-driven design, fail-closed configuration, test-runner spike.

**Checked:** core 43/43, Windows 199/199 (197 previous + 2 new), extension `npm test` pass, ledger check (34 requirements, 154 cited checks), release-promotion smoke pass, WPF app build 0 warnings/0 errors. SDK 10.0.401, PowerShell 7.5.11.

**Deviation:** `test.ps1` as written failed because Windows Application Control blocked the freshly built unsigned test apphost (`BeamKeep.Core.Tests.exe`). The same assemblies were run through the pinned `.tools\dotnet\dotnet.exe <dll>` and the remaining `test.ps1` steps were run individually. No check was skipped or changed.

**Unchecked / not run:** the new UI message was not observed in the running app; no independent review yet; installer, packaging and browser capture not run.

**Retry of `test.ps1` as written (same day):** core 43/43 passed this time, then Windows Smart App Control (Code Integrity events 3077/3118) blocked loading the freshly built `tests\BeamKeep.Windows.Tests\bin\Debug\net10.0-windows\BeamKeep.Windows.Tests.dll`. A direct retry of that file was blocked again. Smart App Control is a system security setting and was not changed or bypassed. The 199/199 Windows result above comes from the same source built for `win-x64`, which was allowed to load. So `test.ps1` has still not completed end to end on this machine for this change.

**Third run of `test.ps1` (after a restart):** the registry still reported Smart App Control on (`VerifiedAndReputablePolicyState = 1`). Core 43/43 passed, then the same Windows test assembly was blocked again. `test.ps1` has still not completed end to end; the 199/199 `win-x64` result above remains the Windows evidence.

**Fourth run of `test.ps1`, complete:** after the owner switched Smart App Control off (`VerifiedAndReputablePolicyState = 0`), `test.ps1` ran unmodified end to end under PowerShell 7.5.11, exit 0. Results: core 43/43, Windows 199/199, extension 45 pass / 0 fail, ledger (34 requirements, 154 cited checks), release-promotion smoke pass. This supersedes the earlier partial runs. Phase 0 remains **READY_FOR_REQUIRED_REVIEW**, uncommitted; D17–D20 await owner acceptance.

## Redesign Phase 1 (characterize), first slice - 2026-11-16

Additive only: no product source changed in this slice. Nothing committed.

**Added:**
- [ERROR_CODE_INVENTORY.md](production-plan/ERROR_CODE_INVENTORY.md): every error code literal in product source (51), grouped by area, with reach (wire, app, shared, extension, internal), origin and outcome. It describes current behaviour and is not part of the protocol contract.
- `scripts/check-error-inventory.ps1`, run by `test.ps1` after the ledger check: fails when a source code is missing from the inventory or an inventory row names a code no longer in source.
- Golden checks: `golden quote rendering is byte-stable`, `golden quote rendering with host fallback and frame is byte-stable` (core, ledger I2); `golden configuration serialization is byte-stable`, `golden configuration bytes load back unchanged` (Windows, ledger C1). Any future mismatch is a persisted-format change and needs owner review, not a re-baseline.

**Checked:** full `test.ps1` exit 0 with Smart App Control off: core 45/45, Windows 201/201, extension 45/0, ledger 34 requirements / 158 cited checks, error inventory pass, release smoke pass.

**Not done in this slice (rest of Phase 1):** golden fixtures for journal records and the routing corpus, an independent disk oracle, and registry "every X has Y" checks. The per-call-site outcome of `SafeVault` codes is summarised, not enumerated.

## Redesign Phase 1 (characterize), completed - 2026-11-16

Additive only: tests, one check script and docs. No product source changed. Nothing committed.

**Added since the first slice:**
- `golden routing corpus outcomes are stable` (core, ledger R1): 15 cases covering exact, upper-case, subdomain, exact-before-broad, exact-only boundary, internationalized host, suffix spoof, disabled rule, frame routing, opaque frame, explicit choice, explicit unknown, default fallback, invalid capture and invalid configuration.
- `golden journal record members and order are stable` (ledger I7 row): pins intent and terminal member names and order, the MAC shape and journal version 1 without depending on the per-user key.
- Registry characterization (ledger C1): `every stored write mode ID is frozen and has complete presentation`, `every write mode is accepted by configuration validation`, `unknown write mode is refused by validation and the adapter`, `adapter registry accepts exactly the stored markdown ID and its alias`.
- Independent disk oracle (ledger D1): `independent read-back: a confirmed new note holds exactly the rendered entry` and `independent read-back: a grouped note holds exactly its header and verified capture blocks`. The grouped check uses a test-owned reader of the v1 managed-note format, not `ManagedNoteFormat.Inspect`.

**Checked:** full `test.ps1` exit 0: core 46/46, Windows 208/208, extension 45/0, ledger 34 requirements / 166 cited checks, error inventory pass, release smoke pass.

**Phase 1 exit criteria:** new checks pass and are cited in the ledger; every pre-existing check still passes unchanged (the original 43 core and 197 Windows checks are all present). Met.

**Unchecked:** append-to-existing-note bytes have no independent read-back oracle yet; per-call-site `SafeVault` outcomes remain summarised. No independent review of Phases 0–1. D17–D20 still await owner acceptance. Phase 2 (catalogs) should not start until they are accepted, since it introduces the registries D17/D18 define.

## Phase 0–1 self-review and fixes - 2026-11-16

A same-session code review (high effort, not independent) of the uncommitted Phase 0–1 diff found 7 issues; 6 fixed, 1 left for review. Nothing committed.

**Fixed:**
- Settings that are valid JSON but fail validation after the window opened (or are oversized, or a reparse point) were reported as "Check names and domains". `ConfigurationEditor` now validates the edit itself first, so `INVALID_CONFIGURATION` still means a bad edit, and maps a store refusal on the reload to `CONFIGURATION_UNREADABLE`. New check: `settings that become invalid after opening refuse a commit as unreadable without replacement` (ledger C3).
- Undo now shows the unreadable-settings message instead of the generic one.
- The now-unreachable `JsonException` branch in `SettingsWindow.Commit` was removed.
- `check-error-inventory.ps1` matches codes case-sensitively.
- The write-mode registry check compares the ID set, not UI order.
- The journal-shape check fails by name instead of aborting the harness when a record shape changes.
- Added `independent read-back: an existing note holds its prior bytes, one separator and the entry in its newline style` (ledger D1), covering empty, no-newline, one-newline, blank-line and CRLF notes.

**Left for review:** `ConfigurationStore.Load` still lets raw `JsonException` escape, so each caller needs its own catch. Normalizing it in the store would close the class but changes high-consequence code that the host also uses.

**Checked:** full `test.ps1` exit 0: core 46/46, Windows 210/210, extension 45/0, ledger 34 requirements / 168 cited checks, error inventory pass, release smoke pass; WPF app build 0 warnings / 0 errors. The new UI messages were not observed in the running app.

## Independent review of Phases 0–1 - 2026-11-16

A separate, read-only reviewer with no session context reviewed the uncommitted diff. **Verdict: ACCEPT_WITH_NOTES** — crash fix correct, no frozen contract changed (nothing under `contracts/` or the extension; `CONFIGURATION_UNREADABLE` has one caller, the settings window, and cannot reach the wire), no check removed or renamed (`git diff -U0` shows only additions in test files), all new checks cited, full `test.ps1` passed in its run. It did not run the WPF app.

**Notes acted on:**
- P2: `check-error-inventory.ps1` could pass when a code's row was deleted but the code appeared elsewhere, when an upper-case Core form was renamed, or when a row's first cell had no backticked code. Rewritten to parse table rows; each of those cases plus a plain stale row was shown to fail on a scratch copy, and the real inventory passes.
- P3: single-word codes passed to `BeamKeepException` or a write result are now collected too.
- P3: new check `an invalid edit is reported as invalid even when saved settings are unreadable` (ledger C3) pins the validate-first order.
- P3: the grouped-note read-back now also checks the second block's ID and content.
- P3: `golden journal record members and order are stable` moved from ledger I7 to D5.
- P3: D17's evidence no longer links to the untracked `reports/` folder.
- P3 accepted and documented in the inventory's Gaps: two rare store write-step refusals also surface as `CONFIGURATION_UNREADABLE`; both refuse before any write.

**Checked:** full `test.ps1` exit 0: core 46/46, Windows 211/211, extension 45/0, ledger 34 requirements / 169 cited checks, error inventory pass (51 source codes, 49 rows), release smoke pass.

**Status:** Phases 0–1 reviewed; still uncommitted pending owner approval. D17–D20 still proposed.

## Redesign Phase 2, first item: extension limits from the contract - 2026-11-16

The one Phase 2 item that does not depend on decisions D17/D18. No wire value changed; `contracts/` untouched. Extension protocol code is high consequence, so this finishes as **READY_FOR_REQUIRED_REVIEW**. Nothing committed.

**Changed:** `extension/src/protocol.ts` imports `contracts/native-protocol-v1/limits.json` (bundled by esbuild; `resolveJsonModule` added to `extension/tsconfig.json`) and uses it for the label, error-code, destination-count, destination-ID, text, UTF-8 byte, title and URL limits. `STATUSES` keeps its literal type; the existing contract test still pins it to the corpus. The `500000` whole-capture margin is not a corpus value and stays as is.

**Added:** extension test `extension protocol limits come from the shared contract, not hand-mirrored literals` (ledger P1). Shown to flag a reintroduced `8192`.

**Checked:** `npm run build` (tsc type check and esbuild bundle) passes; full `test.ps1` exit 0 with extension 46/0 and all other suites unchanged. Existing boundary checks (`extension capture limits hold at each contract boundary`) pass, so behaviour at each limit is unchanged.

**Not run:** the built extension in a browser.

**Independent review of the extension limits change (same day): ACCEPT_WITH_NOTES**, no P0–P2. Verified: all 10 replacements keep the same value and `<=`; the error-code RegExp is equivalent (same anchors, no flags); esbuild inlines `limits.json` into `dist/background.js` with no fetch or file access, and packaging copies only `extension/dist`; nothing under `contracts/`, Core or Host changed; no existing test removed. P3 notes acted on: the guard now also rejects exponent, hex/octal/binary and `**` forms in `protocol.ts` (each shown to be caught), and its message says where unrelated constants belong. The `500000` margin remains, as before. Full `test.ps1` exit 0 (core 46, Windows 211, extension 46/0, 170 cited checks). Still uncommitted.

## Decisions accepted; plan reconciled; Phase 2 error-code catalog - 2026-11-16

**Owner decision:** D17–D20 accepted ("Accept all four"); the decision log now marks them accepted.

**Reconciliation:** [REDESIGN_RECONCILIATION_2026-11-16.md](production-plan/REDESIGN_RECONCILIATION_2026-11-16.md) checks the plan against DOMAIN_MODEL, WINDOWS_ARCHITECTURE, UX_ARCHITECTURE and the 6 October refactor and hardening plans. Changes to the plan: Phase 3 keeps **both** validation points (REFACTOR_PLAN keeps them separate as defense in depth); `WriteModes` already is the write-mode registry, so Phase 2 adds nothing parallel; Phase 5 must re-run the UIA audit and hands-on scenarios; Phase 4 must keep the hardening test seams and handle-relative opens.

**Phase 2 change:** new `BeamKeep.Core.ErrorCodes` — 41 upper-case code constants plus `All`, following the existing `ProtocolStatus`/`Limits` pattern. 145 string literals in 9 files (Windows, App) now use the constants. Values are unchanged; Core lower-case validation codes are untouched.

**Oracle — compiled IL equivalence** (refactor-plan O-A2 style). Release builds before and after were compared method by method with a scratch comparer (`System.Reflection.Metadata`) that resolves every IL token and signature to names: `BeamKeep.Windows.dll` 349/349, `BeamKeep.Host.dll` 5/5, `BeamKeep.App.dll` 154/154 and `BeamKeep.Core.dll` 217/217 existing methods are identical; the only additions are `ErrorCodes.get_All` and its static constructor. **Oracle challenged:** planting `JOURNAL_BUSY` → `JOURNAL_BUSX` flagged exactly `OperationJournal.Begin` and `Compact`; restored and re-compared clean.

**Added checks** (ledger P1): `error code catalog lists every constant once and each is wire-safe`, `core validation codes that the host also raises map onto the catalog`.

**Checked:** full `test.ps1` exit 0: core 48/48, Windows 211/211, extension 46/0, ledger 34 requirements / 172 cited checks, error inventory pass, release smoke pass.

**Assurance:** behaviour-preserving by IL evidence, but it touches high-consequence files, so **READY_FOR_REQUIRED_REVIEW**. Nothing committed.

**Rest of Phase 2:** settings-app and extension messages are still per-site `switch` tables keyed by these codes; moving them into one message table is next. Extension guidance keys stay TypeScript strings until a generated cross-language source is designed.

**Phase 2, settings message table (same day):** new `BeamKeep.Windows.SettingsMessages` holds the settings app's error text for save, undo, destination check and destination authorization, keyed by `ErrorCodes`. `SettingsWindow.cs` and `SettingsWindow.Destinations.cs` now call it instead of four inline `switch` tables and three literal fallbacks. **Verbatim evidence:** a scratch literal comparison shows the 20 distinct strings removed from the two window files equal exactly the 20 strings in the table, with nothing added to the window files. Undo behaviour is unchanged (changed → its own text, unreadable → its own text, any other failure → the general text). New checks: `settings message table keeps the exact wording for each code` (ledger C3) and `every catalog code has fixed settings text that names no code, path or URL` (ledger I7). Full `test.ps1` exit 0: core 48/48, Windows 213/213, extension 46/0, 174 cited checks, inventory and release smoke pass; Release app build 0 warnings / 0 errors. **Not done:** the app was not run, so the messages were not observed on screen; `check-uia-names.ps1` and the UIA audit were not run. READY_FOR_REQUIRED_REVIEW; nothing committed.

**Phase 2 status:** error-code catalog and settings message table done; extension limits from the contract done. Remaining: extension guidance keyed by error codes (TypeScript) still mirrors codes by hand; a generated cross-language source needs its own design.

**Independent review of the error-code catalog and message table (same day): ACCEPT_WITH_NOTES**, no P0/P1. Verified by substituting each `ErrorCodes.X` back to its literal: all Windows files are byte-identical to HEAD apart from the reviewed Phase 0–1 change; constants unique and correctly named; nothing under `contracts/`, Host or Core changed beyond the new file; settings wording verbatim on every branch including fallbacks; undo behaviour unchanged; no test lines removed; full `test.ps1` passed; no lock file changed. Acted on:
- **P2:** the catalog was called "closed" but lacked six Core codes the host upper-cases onto the wire (`INVALID_TEXT`, `INVALID_TITLE`, `INVALID_PAGE_URL`, `INVALID_FRAME_URL`, `INVALID_TIMESTAMP`, `UNKNOWN_DESTINATION`). Added (47 constants; values already on the wire, no wire change). The new check that hard-coded two codes was replaced before commit by `every core validation and routing code maps onto the catalog when upper-cased`, which drives all eight Core refusals and requires each upper-cased code in the catalog (ledger P1).
- **P3:** the settings-text check now rejects any catalog code, `/`, `\`, `://` and drive-letter forms in every message.
- **P3:** removed the unused `using BeamKeep.Core;` added to `SettingsWindow.cs`.

Full `test.ps1` exit 0: core 48/48, Windows 213/213, extension 46/0, 174 cited checks, inventory (57 source codes) and release smoke pass; Release app build 0/0. Nothing committed.

## Redesign Phase 3, first slice: validators pinned, Capture.cs split - 2026-11-16

Per the reconciliation, both validation points stay. Nothing committed.

**Characterization:** `both configuration validators agree on shared rules and the store is stricter on adapter, mode and limits` (ledger C1) runs 14 configurations through `ConfigurationStore.Validate` and `RoutingEngine.Resolve` and pins today's outcomes: both refuse schema version, revision, duplicate or empty IDs and labels, invalid rule hosts, dangling rule or default destinations; only the store refuses unsupported adapters or modes, over-long labels and too many destinations, where routing still resolves. Any later sharing of rule primitives must keep this table identical.

**Move-only split:** `src/BeamKeep.Core/Capture.cs` is now `UrlNormalizer.cs`, `CapturePolicy.cs`, `RoutingEngine.cs` and `QuoteRenderer.cs`, one type each; the split script asserted no content was lost. **IL evidence:** Release builds before and after, compared with the token-resolving comparer: Core 219/219, Windows 353/353, Host 5/5, App 154/154 methods identical, none added or removed. `scripts/build-tip-review.py` now cites `RoutingEngine.cs`; dated audit reports (`BOUNDARY_AUDIT`, `BROWSER_AUDIT`, `TIP_REVIEW`) keep their historical `Capture.cs` links.

**Checked:** full `test.ps1` exit 0: core 48/48, Windows 214/214, extension 46/0, 175 cited checks, inventory and release smoke pass.

**Not done in Phase 3:** sharing rule primitives between the validators and `CompiledConfiguration`. Both change code paths on the configuration boundary and would need owner approval if any code or order changed; the corpus above is the oracle for them.

**Commit and Phase 3 review (same day):** the owner approved committing; Phases 0–3 are in `622fb9d` on `workflow-handoff-2026-10-06` (not pushed). Untracked `.agents/`, `output/`, `reports/`, `research_notes/` and `docs/audits/APP_SCENARIOS_2026-10-16.md` were left out. Independent review of the Phase 3 slice: **ACCEPT_WITH_NOTES**, no P0–P2; it confirmed the split is move-only (type bodies identical to `16edfdd:Capture.cs`), the validator corpus attributes each refusal to one rule and cannot pass vacuously, mismatch output carries no captured data, and no test line was removed. P3 notes acted on: a comment requires each corpus case to change exactly one rule's input; added `too many rules` and `destination id too long` cases (both store-only refusals, 21 cases now); stale `Capture.cs` links repointed in `TIP_REVIEW.md`/`tip-review.json` (path-only edit; regenerating would have dropped a hand-written paragraph) and annotated in the dated `BROWSER_AUDIT` and `BOUNDARY_AUDIT`; the reconciliation note now says shared primitives are a common-mode risk and must stay covered by the per-validator corpus. Full `test.ps1` exit 0 (core 48, Windows 214, extension 46/0, 175 cited checks).

## Phase 3 closed with deferrals; Phase 4 first slice: SafeVault and OperationJournal split - 2026-11-16

**Phase 3 deferred items (deliberate):** sharing rule primitives between the two configuration validators, and a `CompiledConfiguration` for the router. With both validation points kept for defense in depth, shared primitives mainly add common-mode risk; and `NativeSession` already validates with the stricter store check before routing, so a compiled copy would only re-route that same check. Either can be revisited if a measured need appears; the 21-case validator corpus is the oracle.

**Phase 4 slice (move-only, partial classes):**
- `SafeVault.cs` → `SafeVault.cs` (constants, test seam, authorization, data files), `SafeVault.Writers.cs` (create, append, existing-note append, outcome mapping), `SafeVault.Folders.cs` (pinned folder chain and identity helpers), `SafeVault.Native.cs` (handle-relative opens and P/Invoke).
- `OperationJournal.cs` → `OperationJournal.cs` (records, `Delivery`, `Begin`, `Status`), `OperationJournal.Records.cs` (record reading), `OperationJournal.Segments.cs` (compaction, segments, manifest), `OperationJournal.Shared.cs` (parsing, MACs, key).
- A split script asserted member text identical and in order. For `OperationJournal`, file names keep MSBuild's compile order equal to the original member order (static field initializers and compiler-generated lambda names depend on it); a first attempt with a `Primitives` part reordered lambdas and was renamed after the IL comparison caught it. For `SafeVault`, compile order is main, `Folders`, `Native`, `Writers`: the main file (the only one with static fields) compiles first, but member definition order differs from the original. That has no behavioural effect (no static initializers, no lambda-name changes); the independent review found only a TypeDef row swap.
- Public API, test seams (`BeforeChildOpen`, `CompactionStep`), handle-relative opens, mutex names and journal formats are untouched.

**IL evidence:** Release builds compared with the token-resolving comparer against the pre-split baseline: Core 219/219, Windows 353/353, Host 5/5, App 154/154 methods identical, none added or removed.

**Checked:** full `test.ps1` exit 0: core 48/48, Windows 214/214 (crash, race, junction and compaction probes included), extension 46/0, 175 cited checks, inventory and release smoke pass. Uncommitted; independent review pending.

**Independent review of the Phase 4 slice (same day): ACCEPT_WITH_NOTES**, no P0–P2. Verified move-only by comparing HEAD's member text with the joined parts (381 and 406 lines, identical bytes), one primary constructor declaration, static initializer order kept for `OperationJournal`, seams, P/Invoke and layouts intact; it independently rebuilt HEAD in a scratch worktree and dumped full IL, fields and layout: identical apart from a TypeDef row swap. Its P3 note (the STATUS claim about file order did not hold for `SafeVault`) was acted on: `SafeVault.Chain.cs` renamed `SafeVault.Folders.cs` so the main file compiles first (MSBuild order now main, Folders, Native, Writers), and the wording above was corrected. Re-checked: Windows IL 353/353 methods identical; full `test.ps1` exit 0. Uncommitted.

**Phase 2 last item / Phase 6 start (same day):** the extension's guidance table and code comparisons in `background.ts` named host error codes by hand. Rather than generate TypeScript from C#, the new extension test `extension guidance and code comparisons use only codes in the host error catalog` (ledger P1) parses `src/BeamKeep.Core/ErrorCodes.cs` and requires every code `background.ts` names to be in it (`CONNECTION_LOST` is extension-local). Shown to flag a renamed key (`JOURNAL_FULX`). The worker already has 23 lifecycle tests covering never-retry, restarts, chooser expiry and receipt lookup, so no further characterization was added before any Phase 6 restructuring. Full `test.ps1` exit 0: core 48, Windows 214, extension 47/0, 176 cited checks. Uncommitted, together with the Phase 4 slice.

**Phase 6, first slice (same day):** the worker's rejection-guidance table moved from inside `background.ts`'s response handler to `extension/src/guidance.ts` (`rejectionGuidance(code)`), the same pattern as `SettingsMessages`. A scratch literal comparison against HEAD shows the 9 strings (8 messages plus the fallback) moved verbatim; lookup and fallback behaviour are unchanged. The catalog drift test now reads `guidance.ts`. The 23 lifecycle tests, which bundle the real worker, pass unchanged. Full `test.ps1` exit 0: core 48, Windows 214, extension 47/0, 176 cited checks. Uncommitted, with the Phase 4 slice and the drift check; not independently reviewed yet.

**Where the redesign stands:** Phases 0–2 complete; Phase 3 first slice complete with two items deliberately deferred; Phase 4 and Phase 6 first slices done. Remaining work changes behaviour-bearing structure rather than moving it: Phase 4 (pass the journal into `NativeSession`, an operation table), Phase 5 (settings app view models; must re-run the UIA audit and hands-on scenarios on the running app), Phase 6 (pure core and thin shell for `background.ts`), Phase 7 (configuration schema v2 — needs explicit owner approval).

**Commit and guidance review (same day):** the owner approved committing; the Phase 4 split, the drift check and the guidance module are in `0fed2c5` (not pushed). Independent review of the guidance slice: **ACCEPT_WITH_NOTES**, no P0–P2. It verified the 9 strings byte-identical to HEAD's inline table, unchanged lookup semantics (protocol.ts admits only `^[A-Z0-9_]` codes, so no prototype key can match), egress tests passing, and no test lines removed. Its three P3 notes all concerned the drift test parsing source text (a double-quoted key or a backtick-quoted comparison would be missed; reformatting would false-fail). Fixed: `guidance.ts` now exports the table (`Readonly<Record<string,string>>`) and the test imports the bundled module and checks `Object.keys(guidance)` directly; the comparison scan in `background.ts` also accepts backticks. Full `test.ps1` exit 0: core 48, Windows 214, extension 47/0, 176 cited checks. This fix is uncommitted.

## Redesign Phase 6: worker pure core - 2026-11-16

`extension/src/background.ts` keeps every browser call and all state (pending selection, chooser, timers, storage, native port). Its pure decisions moved out:
- `extension/src/outcomes.ts`: `captureOutcome(response)` (every capture response except needs-destination with choices, which keeps the pending selection in the worker) and `statusOutcome(response)` (receipt lookup); it absorbs the guidance lookup.
- `extension/src/session.ts`: `validOperationId` and `validSavedState` for state restored from `chrome.storage.session`.

**Evidence:** a scratch comparison against HEAD shows the 8 message strings moved verbatim into `outcomes.ts` (the 9th string, the all-zero operation ID, moved with the validator into `session.ts`); branch order and conditions are unchanged. The 23 lifecycle tests, which bundle and drive the real worker (never-retry, restarts, chooser expiry, receipt lookup, storage failure), pass unchanged. New direct tests in `extension/test/outcomes.test.mjs`: `only a confirmed capture response is shown as saved; uncertain responses are unknown, never saved` (D3), `setup guidance applies to a missing destination and to SETUP_REQUIRED only` (D4), `a receipt lookup proves the earlier write only with local-filesystem evidence` (B2), `restored session state is accepted only in its exact validated shape` (B1). The catalog drift test now scans every extension source file. Also includes the uncommitted drift-test fix from the guidance review.

**Checked:** `npm run build` (tsc and esbuild) passes; full `test.ps1` exit 0: core 48, Windows 214, extension 51/0, ledger 180 cited checks, inventory and release smoke pass. Not run in a browser. Extension protocol-boundary code is high consequence: READY_FOR_REQUIRED_REVIEW. Uncommitted.

**Independent review of the worker pure core (same day): ACCEPT_WITH_NOTES**, no P0–P2. Verified line by line that every capture and receipt-lookup response yields the same (status, message) in the same branch order as HEAD, that `validSavedState` keeps HEAD's truthiness for its only caller, that nothing else in `background.ts` changed (timers, storage writes, await order), that the pure modules use no browser API or state, and that the egress tests cover them; six scratch mutations each failed exactly one test; the only removed test lines are inside the strengthened drift test. P3 notes acted on: the guidance table is now `Object.freeze`d at runtime, and new test `every outcome keeps its exact wording, and the guidance table is frozen` (ledger D3) pins the exact text of all 12 outcome branches, including confirmed without a label. Full `test.ps1` exit 0: core 48, Windows 214, extension 52/0, 181 cited checks. Not run in a browser. Uncommitted.

**Phase 4 item deferred (same day): passing the journal into `NativeSession`.** Today `NativeSession` creates `OperationJournal` from the same `ConfigurationStore.DataDirectory` it already holds (`NativeSession.cs:91,127`), so replay protection always sits beside the settings it guards. An injected journal would let a caller pair a store with a journal in another directory, silently splitting replay protection from configuration; the gain (test injection) is small because tests already reach the journal directly and through the existing deliver seam. Not done unless a concrete need appears; if it is, the constructor must derive or verify the directory rather than accept an arbitrary journal. The "operation table" item is likewise deferred: `NativeSession.Handle`'s four operations sit in a frozen check order (`NativeSession.cs:64-65`), so a table would change structure without changing variability.

**Redesign position at end of session:** Phases 0, 1, 2 complete; Phase 3 and 4 first slices complete with remaining items deliberately deferred (reasons above and in the Phase 3 entry); Phase 6 complete for the pure core (browser run not done). Not started: Phase 5 (settings-app view models — requires running the app for the UIA audit and hands-on scenarios), Phase 7 (configuration schema v2 — needs explicit owner approval). Uncommitted: the guidance drift-test fix and the worker pure core with its review fixes.

**Settings app run against synthetic data (same day):** `scripts/check-uia-names.ps1` opens the real settings UI through `tools/BeamKeep.UiReview` against its synthetic store under `artifacts\` (never the user's settings), visits every page and checks UI Automation names and keyboard reach. Results on the current code (Phases 0–2 settings changes included): **configured — PASS, 62 interactive controls across 5 pages; empty (first run) — PASS, 56 controls across 5 pages.** This is the Phase 5 automated baseline. Not covered: Narrator wording, contrast, DPI, focus order, and the new unreadable-settings message on screen (it needs a settings file corrupted while the window is open, a manual scenario).

## Redesign Phase 5, first slice: settings edits as commands - 2026-11-16

The eight configuration edits the settings window built as inline lambdas (set or clear the default, add or remove a destination, enable or pause, remove, move and save a rule) are now pure functions in `src/BeamKeep.Windows/ConfigurationCommands.cs`. The window only picks a command; saving, revision checks and validation stay in `ConfigurationEditor`/`ConfigurationStore`. Each command body is the former lambda body with the captured values made parameters; every argument is still evaluated inside the lambda passed to `Commit`, so timing is unchanged (e.g. the checkbox state is read when the edit runs). No UI text changed.

**New checks (ledger C3):** `removing a destination removes its rules, location and default only`, `moving a rule swaps it with its neighbour and leaves out-of-range moves unchanged`, `saving a rule appends a new one and edits an existing one in place, keeping its enabled state`, `settings commands change only their target and never mutate the input configuration`.

**Checked:** Release app build 0 warnings / 0 errors; full `test.ps1` exit 0: core 48, Windows 218, extension 52/0, 185 cited checks, inventory and release smoke pass; `check-uia-names.ps1` on the synthetic store: configured PASS (62 controls, 5 pages), empty PASS (56 controls, 5 pages) — unchanged from the baseline. **Not run:** hands-on scenarios (adding a destination through the folder pickers, removing one, editing rules by hand). View models and DataTemplates (the rest of Phase 5) not started. Uncommitted; independent review pending.

**Independent review of the settings-commands slice (same day): ACCEPT_WITH_NOTES**, no behavioural difference. It verified all eight commands reproduce HEAD's lambdas token for token (including missing IDs, default cleared only when it pointed at the removed destination, first/last/absent moves returning the same object, edited rules keeping `Enabled`, the checkbox read at commit time), that the window diff is only call-site replacements plus one `using`, no test lines removed, and the full suite green. Its two P3 notes (the "never mutate the input" check only re-checked a count, and "change only their target" was partly asserted) were fixed: the check now snapshots the input's rules, destinations and locations before any command runs and compares them element by element afterwards, and asserts that `SetRuleEnabled`, `SetDefault`, `ClearDefault` and `RemoveRule` leave every non-target element unchanged. Full `test.ps1` exit 0 (core 48, Windows 218, extension 52/0, 185 cited checks). Uncommitted.

**Phase 5, page registry (same day):** the settings window built its sidebar from one inline tuple list and rendered pages from a separate `switch`. Both now come from one `SettingsPageEntry` registry (id, title, icon, accessible name, renderer) in `SettingsWindow.cs`, so a page's button and its content cannot drift apart. Titles, icons and names are unchanged. Presentation-only and outside the high-consequence areas in CLAUDE.md, so no independent review was run; the oracle is `check-uia-names.ps1`, which visits every page through its sidebar button: configured PASS (62 controls, 5 pages) and empty PASS (56 controls, 5 pages), identical to the baseline. Full `test.ps1` exit 0. Uncommitted. Remaining Phase 5: view models and DataTemplates for the page bodies, which would rewrite the UI tree and needs the hands-on scenarios re-run.

**Phase 7 proposal written (same day), not implemented:** [CONFIGURATION_SCHEMA_V2_PROPOSAL.md](production-plan/CONFIGURATION_SCHEMA_V2_PROPOSAL.md) sets out the planned v2 members (`destinations[].enabled`, `routing.transformationId`, `routing.sourceUrlPolicy`) as closed-set optional members whose defaults equal v1 behaviour; the `Disallow` compatibility consequence (a v1 host refuses v2 files, so host and app upgrade and roll back together); a rule that default-only configurations keep writing `schemaVersion: 1` so v1 goldens and older hosts stay valid; a forward-only migration with fixtures; STRIDE notes per member, including that `sourceUrlPolicy` must not change `SourceIdentity`; and three options for the owner (A all, B privacy setting only, C defer — recommended for the alpha). No code or format changed. Awaiting owner decision.

## Owner decision: configuration schema v2 deferred - 2026-11-17

The owner chose **option C** of the v2 proposal: keep schema v1 for the alpha. Recorded as DECISION_LOG **D21**; the proposal is marked decided. As option C requires, the settings app's Home page "How it works" text now adds: "Each saved passage records the page's full web address, including any search terms or IDs after a "?"." No format, code path or control changed. Checked: Release app build 0 warnings; full `test.ps1` exit 0 (core 48, Windows 218, extension 52/0, 185 cited checks); `check-uia-names.ps1` configured PASS (62) and empty PASS (56). The new sentence was not viewed on screen. Earlier "changed on disk" notices for the ledger and error inventory were checked: the inventory is identical to HEAD and the ledger diff contains only this session's citations.

**Redesign position:** Phases 0–2 complete; 3 and 4 first slices complete with remaining items deliberately deferred; 5 has the commands and page-registry slices (view models not started); 6 pure core complete; 7 decided (deferred, D21). Uncommitted: drift-test fix, worker pure core, settings commands, page registry, v2 proposal and D21, Home-page sentence.

## Real-browser run attempted, blocked by the environment - 2026-11-17

The owner approved the browser run. The extension was rebuilt from current source (`extension/dist`, bundle contains the Phase 6 pure core) and the repository's `scripts/smoke-browser-session.mjs` was run with the local Chrome for Testing 152.0.7977.82 (`.tools\chrome`, unsigned as expected) and the already-installed Playwright 1.62.1, in throwaway profiles under `.cache\` — never a real browser profile. **No browser session started:**
- default settings: Chrome's GPU child process exits with `0xC0000022` (access denied) repeatedly and `launchPersistentContext` times out after 30 s;
- the same in the agent sandbox, with the sandbox disabled, and in the owner's own Terminal panel (Windows PowerShell 5.1);
- scratch variants (not committed) adding `--disable-gpu`, then with Chromium's sandbox off, then `--in-process-gpu --disable-gpu-sandbox`: still a timeout, the last one with the browser process crashing `0xC0000005`.

Smart App Control is off (`VerifiedAndReputablePolicyState = 0`) and Code Integrity logged no blocks during the attempts. The cause is outside BeamKeep's code (likely the graphics stack or a security product on this machine versus this Chrome for Testing build). The existing developer native-host registration was not changed and no host was re-registered; native note delivery from a browser was therefore not reached. Temporary wrapper scripts, logs and the eight throwaway profiles created today were deleted; terminal tabs closed.

**Still unverified in a browser:** the Phase 6 worker pure core and guidance module (covered by 23 bundled-worker lifecycle tests and direct tests). Next options: run the same smoke on another machine or after a graphics-driver update, or load `extension/dist` by hand in stable Chrome/Edge (needs an owner decision about using a real browser profile).

## Stable Chrome check, owner-run - 2026-11-17

Claude in Chrome was not connected, so the owner ran the check by hand in stable Chrome (their own profile, owner approved). `extension/dist` built from current source (Phase 6 pure core included) was loaded unpacked (ID `iciolpmonfkjkfafodibpelfhcjfphdg`, fixed by the manifest key) against the existing developer native-host registration, whose manifest allows exactly that origin and points at `artifacts/package/BeamKeep/BeamKeep.Host.exe` (packaged 7 Oct; the host code since then is IL-identical apart from settings-app-only changes, per the Phase 2 and Phase 4 comparisons). This account had no BeamKeep settings (`%LOCALAPPDATA%\BeamKeep` absent), so no capture could write.

**Owner-reported result: both as expected.**
- Popup **Connect** → "Windows companion is connected." (real native-messaging handshake through the registered host).
- Right-click **Save selection with BeamKeep** on a normal page → "Open BeamKeep for Windows and add a destination, then select the text again. Nothing was saved." (host refused with `SETUP_REQUIRED` before any note or journal write; the worker's `captureOutcome` showed the setup guidance).

**Not covered:** a confirmed note write from the browser (needs a configured destination), Edge, chooser and receipt-lookup flows in a real browser, and the current host source packaged (the 7 Oct package was used; packaging needs owner approval). No registry entry was changed by this session.

## Brave automated browser run - 2026-11-17

Owner approved using Brave. Brave 149.1.91.180 (Scoop install, Authenticode `Valid`) was driven by Playwright 1.62.1 from the owner's own terminal with a throwaway profile under `.cache\` — never the owner's Brave profile; no native host involved. Unlike Chrome for Testing on this machine, Brave started normally, and `--load-extension` loaded `extension/dist` built from current source (worker `chrome-extension://iciolpmonfkjkfafodibpelfhcjfphdg/background.js` running; popup HTTP 200).

**Finding (pre-existing, not fixed):** `scripts/smoke-browser-session.mjs` is out of date with the popup. It waits for `getByRole('status')` containing "Select text" and clicks a "Discard selection" button, but the popup (same baseline commit `df61b75`) shows the message in `#status` inside a collapsed **Details** element and labels the button **Cancel**. The repository smoke therefore times out on any browser. Per oracle integrity it was not edited; fixing it is a separate, owner-visible change.

**Result with a scratch adaptation** (not committed; only those two locators changed — `#status` read when attached, and the Cancel label; every scenario and assertion unchanged): **5/5 PASS in real Brave** —
- worker stop preserves chooser and operation ID;
- cancellation removes session capture across worker restart;
- interrupted delivery restores UNKNOWN without native resend;
- wake discards an expired chooser;
- open popup updates expiry and removes stale choices.

These exercise the Phase 6 pure core (`validSavedState`, restore decisions) in a real Chromium service worker. Together with the owner's stable-Chrome check (handshake and setup-guidance capture through the real host), the extension built from current source is verified in two browsers. Temporary wrapper, diagnostic and adapted scripts, logs and the throwaway profiles were deleted; terminal tabs closed. **Still not covered:** a confirmed note write from a browser (needs a configured destination) and Edge.

**Smoke fixed (same day, owner approved "Yes, fix it"):** `scripts/smoke-browser-session.mjs` now reads the popup message from `#status` once attached (5 locators; it sits in the collapsed Details element) and clicks the chooser's **Cancel** button (1 label). Scenarios, seeded states and assertions are unchanged, and a comment explains the locators. Re-run against Brave 149 with a throwaway profile from the owner's terminal: **5/5 PASS** with the committed-path script (no scratch copy). The script is not part of `test.ps1` and no ledger row cites its check names. Temporary wrapper, logs and profiles deleted; terminal tab closed. Uncommitted.

## User guide - 2026-11-17

New [USER_GUIDE.md](USER_GUIDE.md), linked from the README: installation (alpha installer or developer scripts), loading the extension, the five settings pages, the three save modes with their limits and exact UI labels, rules and preview, connection check, capture and every popup result, **Check last save** recovery, everyday use cases, troubleshooting, update and removal, and what has been verified in browsers. Facts were taken from the code and existing docs (UI strings in `SettingsWindow*.cs`, `presentation.ts`, `popup.html`, `manifest.json`, `installer/BeamKeep.nsi`, `package.ps1`, `ConfigurationStore`, `SafeVault`) and spot-checked (Extension folder name, `.previous` snapshot, `capture-<id>.md`). Brave saving is marked unverified because no script registers the host for Brave. Not illustrated with screenshots. Uncommitted.

**Brave native connection (same day):** in a throwaway Brave 149 profile driven from the owner's terminal, the extension's **Connect** returned **Connected** / "Windows companion is connected." through the existing Chrome registration (no Brave-specific registration exists or was added; settings absent, so the host only answered the handshake). The user guide now says so. Temporary script and profile deleted. A confirmed note save from Brave remains untested.

## Real browser save, end to end - 2026-11-17

Owner approved ("A real browser save … set up a test place in your settings folder"; Edge skipped).

**Setup:** test vault `%USERPROFILE%\BeamKeepTestVault\Inbox`; real per-user settings written with one **New note** place "Test vault" (ID `test-vault`, default) through `SafeVault.Authorize` and `ConfigurationStore.Save` (a scratch program, run from the owner's terminal).

**Finding (environment):** the first attempt wrote settings from the agent's own process, which Windows MSIX file-system virtualization redirected to `%LOCALAPPDATA%\Packages\Claude_…\LocalCache\Local\BeamKeep`. The native host, launched by the browser from the owner's terminal, sees the real `%LOCALAPPDATA%` and correctly answered `SETUP_REQUIRED` ("add a destination… Nothing was saved"; Check last save then stayed uncertain). That stray copy held only the new settings file and was removed. The user guide gained a troubleshooting row for this.

**Result (Brave 149, throwaway profile, current `extension/dist`, registered 7 Oct host):** a synthetic pending capture was placed in the extension's session state and the real popup place button clicked, so the real worker, native host and adapter performed the save.
- Popup: **Saved locally** — "Saved locally to Test vault. Cloud sync is separate."
- Disk: `capture-7e5a1c3b2d4f4a6b9c8d0e1f2a3b4c5d.md`, 171 bytes: escaped quote line, `Source:` link and UTC `Captured:` line, as `QuoteRenderer` renders.
- **Check last save:** "The last save was verified locally. This receipt describes the original write; later edits and cloud sync are separate." (second run, operation `8f6b2d4c…`, second identical synthetic note).
- `%LOCALAPPDATA%\BeamKeep\operations-v1`: 2 records. **Must be kept** (replay protection).

**Left in place for the owner:** the test vault, the real settings (one test place) and the journal. The place can be removed in **Places → Remove destination** (notes stay); the journal must not be deleted. Temporary scripts, logs and throwaway profiles deleted; terminal tabs closed. Not covered: a selection via the right-click menu (the seeded pending capture replaced the selection step), append modes from a browser, Edge.

## PR #1 integration, UX completions, Quick Capture, UIA E2E, and R4 verification - 2026-11-26

Scope: integrate PR #1 (`teaamf/BeamKeep#1`) and its `[P2]` review fixes, complete the UX architecture items (Quick Capture, persistent destination checks, removable test captures, in-app Chrome/Edge readiness check, duplicate rule blocking + overlap warnings, `longPathAware` manifests), harden extension/host/UIA/browser test coverage, reconcile documentation, and execute the R4 end-to-end regression suite. High-consequence protocol, filesystem, journal, and configuration changes finish as **READY_FOR_REQUIRED_REVIEW**, uncommitted.

**Changed (uncommitted working tree):**
- **Host, Core, Windows, and Installer (PR #1 + hardening + Phase 2):**
  - `src/BeamKeep.Host/Program.cs`, `app.manifest`, `src/BeamKeep.App/app.manifest`: added `longPathAware` application manifests; host supports `--data-dir=` and `BEAMKEEP_DATA_DIR` (validated through `SafeVault.ValidateDataDirectory` before session start).
  - `src/BeamKeep.Core/Models.cs`, `RoutingEngine.cs`, `QuoteRenderer.cs`: added `RoutingDecision.ReasonCode` (`RULE_MATCH`, `DEFAULT`, `NEEDS_CHOICE`, `INVALID_URL`, `UNKNOWN_PROFILE`, `CONFIG_INVALID`, `INVALID_CAPTURE`, `EXPLICIT_CHOICE`), canonical duplicate rule predicate rejection (`HasDuplicatePredicate`), and `QuoteRenderer.RenderDesktop`.
  - `src/BeamKeep.Windows/ConfigurationStore.cs`, `ConfigurationEditor.cs`, `NamedLock.cs`, `OperationJournal.cs`, `OperationReservations.cs`, `SafeVault*.cs`: duplicate canonical predicate validation, `ReloadOrSetup()`, configurable journal lock timeout + `BeginDesktop`, hardened `EnsureSubdirectory`/`OpenDataFile` for `OperationReservations`, and `SafeVault.DeleteTestNote` (restricted to synthetic `BeamKeep test capture` notes via handle-relative `NtCreateFile` + `SetFileInformationByHandle` and bounded `(int)Math.Min(512L, stream.Length)` prefix read).
  - New Windows services: `DestinationCheckStore.cs` (`destination-checks.json` persisted beside `configuration.json`), `BrowserSetupChecker.cs` (read-only HKCU manifest + host handshake check), `QuickCaptureService.cs` (explicit desktop capture + removable test capture).
  - `installer/BeamKeep.nsi` and `scripts/smoke-installer.ps1`: journal v2 downgrade refusal (`BeamKeepCheckJournalReadable`, exit 14) and PR #1 `[P2]` digest-before-lock fix.
  - `docs/audits/append-probe/Probe.csproj` & `Program.cs`: switched to `ProjectReference` against `BeamKeep.Core` and `BeamKeep.Windows` with locked restore.
- **WPF Settings App (`src/BeamKeep.App`) & `SettingsMessages`:**
  - Added 6th page `SettingsPage.QuickCapture` (`SettingsWindow.QuickCapture.cs`) with explicit `Paste from clipboard` (no clipboard monitoring), optional title/URL, place selector, and local desktop provenance.
  - Added `SettingsMessages.CaptureOutcomeMessage` so Quick Capture and `Send test capture` preserve uncertainty on `Unknown`/`Partial` outcomes (never reporting them as `"Not saved"` or `"destination unavailable"`, invariant D3) and give specific pre-write guidance on `Rejected`.
  - Updated `SettingsWindow.Destinations.cs` (persisted `Last checked` timestamps, `ExistingNote` wording, `Send test capture` + `Remove test note`), `SettingsWindow.Routing.cs` (duplicate rule blocking, non-blocking overlap/shadow warnings, stale preview reset on URL edit), `SettingsWindow.Help.cs` (singular/plural Home grammar, in-app `Check browser setup` readiness panel, Stage-1 compaction disclosure), and `SettingsWindow.cs` (`ReloadOrSetup` on first run).
- **Browser Extension & Tests (`extension/`):**
  - `guidance.ts`: added `JOURNAL_BUSY`, `DISK_FULL`, `PERMISSION_DENIED` user guidance.
  - `popup.ts`: kept `#check` (Connect) visible on `ready`, `confirmed`, `rejected` (even with `lastOperationId`) while hidden on `needsDestination`, `unknown`, `partial`, `saving`, `checking`.
  - `selection.ts` & `background.ts`: extracted `extractDocumentSelection` into `selection.ts` and fixed shortcut capture to send `frameUrl: null` matching main-frame snapshot contract (asserted in `lifecycle.test.mjs`).
- **Tests, Tooling & Docs:**
  - Added `tests/BeamKeep.E2E.UiaTests/` (24 behavioral UIA checks), `scripts/test-installer-helpers.ps1` (8 PS 5.1 direct + ancestor junction checks), `scripts/measure-journal-ceiling.ps1` + culture-independent JSON serialization, `.github/workflows/ci.yml`, `docs/audits/PR1_REVIEW_2026-10-15.md`.
  - Fixed `tests/BeamKeep.Windows.Tests/Program.cs` and `tests/BeamKeep.E2E.UiaTests/Program.cs` to locate repository root via `global.json` and find `BeamKeep.Host.exe` whether built with or without `-r win-x64`.
  - Fixed `scripts/smoke-browser-session.mjs` (Brave/Chrome auto-discovery, Playwright loopback HTTP E2E running the compiled `extension/src/selection.ts` extractor across multi-page/iframe/textarea/password + `chrome.commands.getAll()` verification, Connect visibility across states, and deterministic CDP/descendant-process teardown without `fs.rm` exponential `maxRetries` stalls so `.cache/browser-session-*` cleans up reliably).
  - Updated `scripts/check-error-inventory.ps1` + `ERROR_CODE_INVENTORY.md` (added `DEFAULT` under `ReasonCode`), `FILESYSTEM_SECURITY_SPEC.md`, `REQUIREMENTS_LEDGER.md`, `HANDOFF.md`, and `STATUS.md`.

**Checked (R4 end-to-end verification on 2026-11-26; SDK 10.0.401, PowerShell 7.5.11, Node v24.16.0):**
- `.\build.ps1`: Host, App (0 warnings/errors), and Extension (`tsc --noEmit` + esbuild) passed.
- `.\test.ps1` (2 consecutive runs, exit 0): **61 core**, **252 Windows integration**, **54 extension** checks passed; **requirements ledger** 34 requirements / 202 cited checks; **error code inventory** 64 source codes / 57 rows / 64 listed codes; **release-promotion smoke** 2/2 passed.
- `scripts\smoke-native-host.ps1`: 11 checks passed (handshake, unapproved origin exit 2, truncated input, unsafe `--data-dir`/`BEAMKEEP_DATA_DIR` exit 2, `destinations`, `create`, `append`, `needsDestination`, `append-existing`, replay, `status`).
- `scripts\test-installer-helpers.ps1` (Windows PowerShell 5.1): 8/8 checks passed (clean, direct junction, ancestor junction, subdir junction, locked file).
- `scripts\check-uia-names.ps1` (2 consecutive runs in both modes): `configured` 90 interactive controls across 6 pages PASS; `empty` 71 interactive controls across 6 pages PASS.
- `tests\BeamKeep.E2E.UiaTests` (`restore -r win-x64 --locked-mode`, `build/run -r win-x64 --no-restore`): 24/24 behavioral UIA checks passed (0 warnings/errors).
- `node .\scripts\smoke-browser-session.mjs` (2 consecutive runs on Brave 149): 7/7 checks passed with zero leftover `.cache/browser-session-*` directories.
- `docs\audits\append-probe\Probe.csproj` (`-r win-x64 --locked-mode` / `--no-restore`): passed (400 concurrent attempts across 20 rounds; 85 retained receipts; replay, edit preservation, invalid keys).
- `scripts\measure-journal-ceiling.ps1 -Records 50`: Release build (0 warnings/errors) + 13 valid JSON lines; separate `de-DE` `CurrentCulture` probe verified invariant `.` JSON formatting.
- `scripts\verify-release.ps1 -SelfTest`: 30/30 assertions passed. `scripts\verify-package.ps1`: verified all 416 checksums on the existing 7 Oct `artifacts\package\BeamKeep` (not rebuilt from current source).

**Not run / unchanged:**
- Did not re-run `package.ps1` or `smoke-installer.ps1`, did not execute `BeamKeep-Setup.exe`, did not mutate `%LOCALAPPDATA%\BeamKeep`, HKCU `NativeMessagingHosts`, or real user browser profiles, did not run Edge or a real browser context-menu capture to disk in this session, and made no `git commit`.
- Open gates unchanged: independent review of the current uncommitted diff, clean-profile installer lifecycle on current source, stable Chrome/Edge qualification, physical fault injection, runtime network egress observation, OneDrive/Obsidian Sync qualification, and signing.

## MolliKey-inspired resilience/UX redesign, AgentWorkflow v4.3 sync, and docs alignment - 2026-11-27

**State classification:** `READY_FOR_REQUIRED_REVIEW` (high-consequence uncommitted changes across Core/Windows/App/Host/Extension; awaiting fresh-context independent review and owner approval before committing or repackaging).

- **Architecture, Storage & Privacy-Safe Diagnostics (`src/BeamKeep.Core`, `src/BeamKeep.Windows`, `src/BeamKeep.Host`):**
  - `RoutingEngine.WouldDuplicatePredicate`: extracted canonical duplicate-predicate check reused by `SettingsWindow.Routing.cs` (eliminating duplicated inline normalization).
  - `ConfigurationStore` & `ConfigurationEditor`: switched `Load()` to `SafeVault.OpenDataFile` wrapping `JsonException` as `BeamKeepException(ErrorCodes.InvalidConfiguration)`, updated `SaveBytes()` to use `SafeVault.ValidateDataDirectory`, `\\?\` extended-length paths, and post-replace read-back length/deserialization verification, and added `InspectPrevious()`, `ArchiveUnreadableToCorrupt()`, and `RestorePrevious()`.
  - `DiagnosticLog` (`diagnostics-v1.jsonl`) & call sites (`Host/Program.cs:43`, `DestinationCheckStore.cs:32, 73`, `SettingsWindow.cs:214, 223, 228, 237, 243`, `SettingsWindow.Destinations.cs:137`, `SettingsWindow.Help.cs:88, 192, 199, 216, 223`): added bounded privacy-safe allowlist telemetry (`AllowedComponents`, `AllowedEvents` including `settings.save-failed`, `settings.undo-failed`, and `checks.remove-failed`, `ErrorCodes.All`, GUID-validated `correlationId`) that strictly omits capture text, URLs, titles, and local paths, plus `BuildSanitizedSummary` for clipboard export and updated `SafeVault.Native.cs:11-14` (`longPathAware` comment).
- **WPF UI & Extension Popup (`src/BeamKeep.App`, `extension/`):**
  - `SettingsWindow.cs` & partial pages: added `Tag`-based keyboard focus preservation across `Render()` (including `FocusManager.SetFocusedElement` and `DispatcherPriority.Loaded` re-focus), window shortcuts (`F5` Reload, `Ctrl+Z` Undo outside `TextBoxBase`, `Ctrl+1`–`Ctrl+6` navigation), explicit layout flow in `SettingsWindow.Destinations.cs:65`, corrupt-settings recovery banners on `Home` & `QuickCapture`, context-aware `Browser` extension layout detection (`Extension\` vs `extension\dist` with `Copy extension path`), and `Help` `Recovery files` actions (`Restore previous settings`, `Archive unreadable settings & reset`, `Copy diagnostic summary`).
  - `extension/src/popup.ts` & `extension/test/popup.test.mjs`: auto-expanded `<details>` (`details.open`) when capture status is `rejected`, `unknown`, `partial`, or extension host is unavailable.
- **Docs, CI & Workflow Compliance:**
  - Updated `README.md`, `docs/USER_GUIDE.md`, and `docs/PACKAGING.md` for the 6-page UI (`Capture`), Quick Capture, test capture/removal, `Last checked`, `Check browser setup`, keyboard shortcuts, `.previous` restore/quarantine, `.tools\pwsh\pwsh.exe`, Node `v24.16.0`, installer exit `14`, and explicit 7 Oct `22953c4` package staleness caveat.
  - Updated `CLAUDE.md`, `AGENTS.md`, `.agents/skills/beamkeep-development/SKILL.md`, and `docs/HANDOFF.md` for `AgentWorkflow` v4.3 (Tier 1 modular vs on-demand modules, portable paths, reconciled 6 Oct contradictions and `NOT_APPLICABLE` gate rationales in `HANDOFF.md`, `Extension` casing, and updated project line counts); synced `docs/production-plan/ERROR_CODE_INVENTORY.md` to `2026-11-26/27` (`64` source codes / `57` rows); fixed `docs/THIRD_PARTY_NOTICES.md` (`TypeScript` license `MIT` -> `Apache-2.0`), updated `docs/REQUIREMENTS_LEDGER.md`, added `.github/CODEOWNERS`, `.github/pull_request_template.md`, expanded `.github/workflows/ci.yml` (`test-installer-helpers.ps1`, `verify-release.ps1 -SelfTest`, `smoke-native-host.ps1`), and updated `docs/audits/REDESIGN_AND_WORKFLOW_ASSESSMENT_2026-11-27.md` (verified refs, v4.3 mode mapping, §4 provisional-work bound, §F2 scope, `U5`–`U6` rendered-view gap, and §A3 6-field checkpoints).
- **Checked after final Cycle-1 code edit on 2026-11-27 (SDK `10.0.401`, PowerShell `7.5.11`, Node `v24.16.0`):**
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\build.ps1`: Host, App (0 warnings/errors), Extension (`tsc --noEmit && node build.mjs`) passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\test.ps1`: **64 core**, **258 Windows integration**, **54 extension** (`fail 0`, `skipped 0`) checks passed; **requirements ledger** 34 requirements / 208 cited checks; **error code inventory** 64 source codes / 57 rows / 64 listed codes; **release-promotion smoke** 2/2 passed; `git diff -- '*packages.lock.json'` empty.
  - `powershell.exe -NoLogo -NoProfile -File .\scripts\test-installer-helpers.ps1` (PS 5.1): 8/8 checks passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\smoke-native-host.ps1`: 11/11 checks passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-release.ps1 -SelfTest`: 30/30 synthetic schema assertions passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\check-uia-names.ps1`: `-Mode configured` 90 interactive controls across 6 pages PASS; `-Mode empty` 71 interactive controls across 6 pages PASS.
  - `.\.tools\dotnet\dotnet.exe restore .\tests\BeamKeep.E2E.UiaTests\BeamKeep.E2E.UiaTests.csproj -r win-x64 --locked-mode` & `run ... --no-restore`: **29/29** UIA E2E behavioral checks passed.
  - `node .\scripts\smoke-browser-session.mjs` (Brave): **7/7** checks passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-package.ps1`: verified 416 checksums on the existing 7 Oct `artifacts\package\BeamKeep` (which predates recent commits and working-tree edits).
- **Not run / Approval-gated:**
  - Did not re-run `append-probe` or `measure-journal-ceiling.ps1` after the 27 Nov `DiagnosticLog` edit (last run 26 Nov), did not run `package.ps1`, `smoke-installer.ps1`, `BeamKeep-Setup.exe`, `register-dev-host.ps1`, or `git commit`, and did not mutate `%LOCALAPPDATA%\BeamKeep`, HKCU `NativeMessagingHosts`, or user browser profiles (all approval-gated per `CLAUDE.md:29` / `SKILL.md`).
  - Independent fresh-context review of the uncommitted diff (`READY_FOR_REQUIRED_REVIEW`), `UI_DESIGN_PROTOCOL.md` §U5 rendered view + manual `Q2` Narrator/contrast/100–200% DPI review, Edge live browser capture (`Q1`), clean-profile installer lifecycle (`Q3`), and user sign-off on `learning_proposal.md` / `implementation_plan.md` remain open.

## Install/usage guide verification, R1 doc alignment, and R5-safe suite check - 2026-12-01

**State classification:** `READY_FOR_REQUIRED_REVIEW` (high-consequence uncommitted working tree remains uncommitted awaiting fresh-context independent review and owner approval).

- **Docs & Guide Verification:**
  - Verified `README.md`, `docs/USER_GUIDE.md`, and `docs/PACKAGING.md` against live source/scripts (`installer/BeamKeep.nsi`, `bootstrap.ps1`, `package.ps1`, `register-dev-host.ps1`, `scripts/get-nsis.ps1`, `scripts/promote-release.ps1`, `extension/manifest.json`, `extension/popup.html`, `extension/DEV_EXTENSION_ID.txt`, `extension/src/`, `src/BeamKeep.App/SettingsWindow*.cs`, `Ui*.cs`, `src/BeamKeep.Core/`, `src/BeamKeep.Windows/`).
  - Verified all **17** relative Markdown links across `README.md`, `docs/USER_GUIDE.md`, and `docs/PACKAGING.md` (**0** broken), confirmed `README.md` retains `'unsigned alpha per-user installer is available'`, and verified the existing `artifacts\release\BeamKeep-Setup.exe` (`2026-10-07`, `62,097,654` bytes, SHA-256 `2145C81EC98130D8668141E95364E000ED4A85676E6765428BC342B356622AB5`).
  - Finalized the verified standalone installation and usage guide artifact (`beamkeep_install_and_usage_guide.md`) covering exact 6-page headings, all 5 **Help** disclosures (**Check last save**, **Save modes**, **Places and settings**, **Supported folders**, **Recovery files**) + **Save results** cards, write-mode file patterns, limits, and installer/uninstaller exit codes (`10`/`11`/`12`/`13`/`14`); Cycle-2 proposal artifacts (`molliKey_agentworkflow_proposals.md` and `learning_proposal.md`) were also verified and approved in the session workspace.
- **Checked (R5-safe sequential verification on 2026-12-01; SDK `10.0.401`, PowerShell `7.5.11`, Node `v24.16.0`):**
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\build.ps1`: Host and App (`0` warnings, `0` errors) and Extension (`tsc --noEmit && node build.mjs`) passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\test.ps1` (also re-run after this `docs/STATUS.md` edit): **64 core**, **258 Windows integration**, **54 extension** (`fail 0`, `skipped 0`) checks passed; **requirements ledger** 34 requirements / 208 cited checks; **error code inventory** 64 source codes / 57 rows / 64 listed codes; **release-promotion smoke** 2/2 passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\smoke-native-host.ps1`: **11/11** checks passed.
  - `powershell.exe -NoLogo -NoProfile -File .\scripts\test-installer-helpers.ps1` (PS 5.1): **8/8** checks passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-release.ps1 -SelfTest`: **30/30** synthetic schema assertions passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-package.ps1`: verified **416** checksums on the existing 7 Oct `artifacts\package\BeamKeep`.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\check-uia-names.ps1`: `-Mode configured` (**90** interactive controls across 6 pages) PASS; `-Mode empty` (**71** interactive controls across 6 pages) PASS.
  - `.\.tools\dotnet\dotnet.exe restore .\tests\BeamKeep.E2E.UiaTests\BeamKeep.E2E.UiaTests.csproj -r win-x64 --locked-mode --nologo` & `run ... --no-restore` (after `dotnet build-server shutdown` cleared a transient `ComInterfaceGenerator` `OutOfMemoryException` on the first run): **29/29** UIA E2E behavioral checks passed.
  - `git diff -- '*packages.lock.json'` empty; zero modifications made to `src/`, `extension/`, `installer/`, `tests/`, `contracts/`, or `scripts/`.
- **Not run / Approval-gated:**
  - `smoke-browser-session.mjs`, `append-probe`, `measure-journal-ceiling.ps1`, `package.ps1`, `register-dev-host.ps1`, `smoke-installer.ps1`, `BeamKeep-Setup.exe`, and `git commit` were not run on `2026-12-01` (preserving R5 invariants; `%LOCALAPPDATA%\BeamKeep`, HKCU, and browser profiles untouched). Open gates from `2026-11-27` remain unchanged.

## Stage 2 workflow, hygiene, portability, contract/matrices, `§O4` negative control, and 6-page visual guide refresh (`W-1`–`W-8`, `P-A6`) - 2026-12-02

**State classification:** `READY_FOR_REQUIRED_REVIEW` (uncommitted Stage 1 + Stage 2 working tree awaiting Stage 3 sliced commits, package rebuild, fresh-context independent review, and owner approval).

- **Hygiene, Portability & `README.md` (`W-1` & `W-6`):**
  - Updated `.gitignore` to ignore `reports/`, `research_notes/`, and `output/playwright/` while keeping `output/ui/` and `output/pdf/` tracked.
  - Scrubbed all machine-local user-profile paths across the 9 target files (`docs/audits/REDESIGN_AND_WORKFLOW_ASSESSMENT_2026-11-27.md`, `docs/STATUS.md`, `scripts/extract-design-advice.py`, `scripts/smoke-browser-session.mjs`, and the 5 `scripts/*.cjs` files using `loadPlaywright()` with `BEAMKEEP_PLAYWRIGHT_MODULE` + `os.homedir()`), yielding `0` portability hits across `git ls-files -co --exclude-standard`.
  - Updated `README.md` (`:5`, `:7`, `:55`) to lead with the 6-page UI and updated visual guide while keeping `:85` (`unsigned alpha per-user installer is available`) intact.
- **Standing Rules, Skill Sync & `§C5` Provenance (`W-4a`, `W-4b`, `W-8`):**
  - Verified `L1` (`~/.claude/settings.json`: `25` string entries, `soft_deny` rules intact) and `L4` (`~/.gemini/config/skills/learn-from-session/SKILL.md`: `2,533` bytes, `machinePathHit=False`) read-only without modification; left `agents/openai.yaml` and frozen `749b71a` `docs/production/THIRD_PARTY_NOTICES.md` untouched.
  - Updated `CLAUDE.md:7` with the `.agents/skills/beamkeep-development/SKILL.md` + AgentWorkflow-fallback pointer (`3,154` bytes `< 3,500` B); removed frozen `docs/production/THIRD_PARTY_NOTICES.md` from `SKILL.md:54`; recorded `§C5` workflow provenance (`AgentWorkflow v4.2 -> v4.3`, `L1`–`L4` summary & rollback) in `docs/HANDOFF.md §9` and here.
- **Contract, Matrices & `§O4` Negative Control (`W-5` & `§O4`):**
  - Updated `docs/HANDOFF.md §5` (`Assurance`, `#11`, `#19` + `### §F2 Enforcement summary`, `#20`, `#25`, `#27`) without creating `docs/WORKFLOW_CONTRACT.md`; synced `docs/production-plan/SOURCE_VERSION_MATRIX.md` (`:8`, `:12`, `:14`) and `docs/production-plan/OPEN_QUESTIONS.md` (`OQ03`, `OQ05`, `OQ07`).
  - **`§O4` negative control (`scripts/check-error-inventory.ps1`):** executed in a disposable `%TEMP%\beamkeep-o4-<guid>` copy (zero repo mutations; temp directory deleted afterward): valid baseline `exit 0` (`64` source codes / `57` rows / `64` listed codes), unlisted source code `O4_SYNTHETIC_UNLISTED_CODE` `exit 1` (`Error codes without their own ERROR_CODE_INVENTORY.md row: O4_SYNTHETIC_UNLISTED_CODE` at `:52`), stale inventory row `O4_SYNTHETIC_STALE_CODE` `exit 1` (`Inventory lists codes no longer in source: O4_SYNTHETIC_STALE_CODE` at `:56`).
- **PR Template, Lean CI & 6-Page UI / Visual Guide Refresh (`W-7`, `W-3`, `P-A6`):**
  - Aligned `.github/pull_request_template.md:11` on `powershell.exe` and expanded `.github/workflows/ci.yml` with `workflow-handoff-*` triggers (`pull_request` + `push`) and fast portability, `CLAUDE.md < 3,500` B, and URL-decoding / gitignored-prefix-skipping Markdown relative-link gates (keeping `write-sbom.ps1`, UIA E2E, and CodeQL excluded).
  - Added the 6-page `§U1`/`§U3`/`§U4:47`/`§V1` addendum and cross-links across `docs/design-review/VISUAL_SIMPLIFICATION.md`, `docs/production-plan/UX_ARCHITECTURE.md`, and `docs/production/UI_CANDIDATE_STATUS.md`.
  - Added `<InternalsVisibleTo Include="BeamKeep.UiReview" />` in `src/BeamKeep.App/BeamKeep.App.csproj` (zero lockfile changes) and `--capture <dir>` mode in `tools/BeamKeep.UiReview/Program.cs` (preserving interactive `configured`/`empty`/`compact` behavior for `check-uia-names.ps1`).
  - Updated `scripts/check-visual-interface.cjs` (7 popup states including `rejected` and `unavailable` × normal/forced colors, `<details>` auto-expand + `#check` visibility assertions), `scripts/build-visual-guide.py`, and `scripts/check-visual-guide.cjs`; captured 18 WPF + 14 popup screenshots in `artifacts/ui-review-2026-12-01/screenshots/`, rebuilt `output/ui/BeamKeep-Visual-Guide.html` (7 sections, 21 decoded images), and visually inspected rendered PNGs (`§U5`/`§V2`) with no clipping, overlap, or contrast defects.
- **Checked (post-final-edit M2 verification on 2026-12-02):**
  - Portability scan (`git ls-files -co --exclude-standard`): `0` hits; Markdown relative-link integrity + `CLAUDE.md < 3,500` B + `L1`/`L4` intact: `0` broken; `git diff -- '*packages.lock.json'` empty.
  - `build.ps1` (`0` warnings/errors), `test.ps1` (**64 core, 264 Windows integration, 54 extension** checks, ledger 34/208, inventory 64/57/64, release-promotion 2/2), `check-uia-names.ps1` (`90` configured / `71` empty), `BeamKeep.E2E.UiaTests` (**54** behavioral checks), PS 5.1 `test-installer-helpers.ps1` (**8** checks), `smoke-native-host.ps1` (**11** checks), `verify-release.ps1 -SelfTest` (**30** assertions), `smoke-browser-session.mjs` (**7** checks), `BeamKeep.UiReview --capture artifacts\ui-review-2026-12-01` (**18** captures), `check-visual-interface.cjs` (**14** popup fixtures), `build-visual-guide.py` + `check-visual-guide.cjs` (**7** sections / **21** images), `py_compile` on `scripts/extract-design-advice.py`.
- **Not run / Approval-gated:**
  - Did not run `git commit`, `git push`, `package.ps1`, `.\register-dev-host.ps1`, `BeamKeep-Setup.exe`, `scripts/smoke-installer.ps1`, or `tools/BeamKeep.GuideFixture`; HKCU, `%LOCALAPPDATA%\BeamKeep`, and real browser profiles remain untouched. Stage 3 sliced commits, package/installer rebuild, fresh-context independent review, and `Q1`–`Q3` remain open.

## Stage 3 sliced local commits, package/installer rebuild, SBOM, full verification, and independent review approval - 2026-12-03

**State classification:** Local commits and fresh-context independent product review complete (`[review-approved]` for `b3807e3..004d424` with zero `[P0]`/`[P1]` defects); alpha artifact gates pass; private-beta/production release gates (`Q1`–`Q3`) remain open.

- **Local Commits on `workflow-handoff-2026-10-06` (`b3807e3..004d424`):**
  - `d71e153` — Core, Windows, Host, tests, and append-probe updates (`src/BeamKeep.Core/`, `src/BeamKeep.Windows/`, `src/BeamKeep.Host/`, `tests/BeamKeep.Core.Tests/`, `tests/BeamKeep.Windows.Tests/`, `docs/audits/append-probe/`)
  - `37ae428` — WPF settings app, UiReview tool, and UIA E2E test updates (`src/BeamKeep.App/`, `tools/BeamKeep.UiReview/`, `tests/BeamKeep.E2E.UiaTests/`)
  - `6271e93` — Browser extension and NSIS installer updates (`extension/`, `installer/`)
  - `004d424` — Docs, scripts, agent workflow config, and visual guide updates (`.gitignore`, `AGENTS.md`, `CLAUDE.md`, `.agents/`, `.github/`, `scripts/`, `README.md`, `docs/`, `output/ui/BeamKeep-Visual-Guide.html`)
  - `git diff -- '*packages.lock.json'` remained empty across all slices.
- **Rebuilt Package, Installer & SBOM (`package.ps1` + `scripts/write-sbom.ps1` on `004d424`):**
  - `artifacts\package\BeamKeep`: `416` verified files, `packageInventorySha256` `767eb58467d63be93b33e9d833f3a3e2e12873fd0b80b28fcf4ff853f717e7c9`, `extensionManifestSha256` `969050a15b4699ad4c05d12c2b8ce6b831dd02caec34ee88dbf1486807faa357`.
  - `artifacts\release\BeamKeep-Setup.exe`: `62,148,931` bytes, SHA-256 `52CF7135D51D627DB4EAD8799B31C19AD295876E9D456D569BFA878DF255E6B5`.
  - `artifacts\production\sbom.cdx.json`: `135,745` bytes, SHA-256 `25285169D4D89155597CDFA2DDA15CB851799CE636F0AC97D3555C282A0EBE0A` (`2` frameworks, `1` installer runtime, `3` build-only packages, `416` files; inventory only).
- **Independent Product Review (`@independent-reviewer`):**
  - `[review-approved]` for `b3807e3..004d424` with zero unresolved `[P0]` or `[P1]` defects.
  - Non-blocking `[P2]`/`[P3]` notes recorded for follow-up:
    - `[P2]` `scripts/smoke-browser-session.mjs:214-245`: intermittent first-run cleanup exit `1` when a lingering `brave.exe` process outlasted the 5 s PowerShell `Get-CimInstance` cleanup window (standalone re-run exited `0` cleanly).
    - `[P3]` `src/BeamKeep.Windows/QuickCaptureService.cs:20,40`: direct callers passing an unpaired UTF-16 surrogate hit `EncoderFallbackException` rather than `Rejected/INVALID_TEXT`, and `DestinationId=""` with a `PageUrl` hits `UNKNOWN_DESTINATION` instead of `IsNullOrWhiteSpace` fallback.
    - `[P3]` `src/BeamKeep.Windows/DestinationCheckStore.cs:104-105` & `src/BeamKeep.Windows/DiagnosticLog.cs:230`: `WriteAtomic`/`TrimExisting` do not re-check `ReparsePoint` immediately before `File.Replace` (same-user `%LOCALAPPDATA%` scope).
- **Checked Post-Package Verification Suite (on `004d424`; SDK `10.0.401`, PowerShell `7.5.11`, Node `v24.16.0`):**
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\build.ps1`: Host & App (`0` warnings, `0` errors) and Extension (`tsc --noEmit && node build.mjs`) passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-package.ps1`: verified `416` package file checksums.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\smoke-native-host.ps1 -PackageDirectory .\artifacts\package\BeamKeep -IncludeProtocolE2E`: **11/11** checks passed.
  - `powershell.exe -NoLogo -NoProfile -File .\scripts\test-installer-helpers.ps1` (PS 5.1): **8/8** checks passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-release.ps1 -SelfTest`: **30/30** synthetic schema assertions passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-release.ps1 -Stage alpha -NoReport`: `status: pass`, `qualified: true`, `exitCode: 0`.
  - `.\.tools\dotnet\dotnet.exe` `docs/audits/append-probe/Probe.csproj`: **400** concurrent attempts across **20** rounds, **57** retained receipts passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\measure-journal-ceiling.ps1 -Records 50`: `fillSeconds: 5`, `sealedMiB: 0`, `5` status + `5` begin + `1` `OPERATION_NOT_FOUND` + `1` new intent confirmed (temporary `artifacts\journal-ceiling\<guid>` directory deleted afterward).
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\check-uia-names.ps1`: `-Mode configured` (**90** interactive controls across 6 pages) PASS; `-Mode empty` (**71** interactive controls across 6 pages) PASS.
  - `.\.tools\dotnet\dotnet.exe` `tests/BeamKeep.E2E.UiaTests/BeamKeep.E2E.UiaTests.csproj`: **54/54** UIA E2E behavioral checks passed.
  - `node .\scripts\smoke-browser-session.mjs` (Brave): **7/7** checks passed.
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\test.ps1`: **64 core**, **264 Windows integration**, **54/54 extension** checks passed; **requirements ledger** `34` requirements / `208` cited checks; **error code inventory** `64` source codes / `57` rows / `64` listed codes; **release-promotion smoke** `2/2` passed.
- **Not run / Open gates:**
  - `git push`, `.\register-dev-host.ps1`, `BeamKeep-Setup.exe`, and `scripts/smoke-installer.ps1` were not run; HKCU, real browser profiles, and `%LOCALAPPDATA%\BeamKeep` remain untouched.
  - Manual `Q1` (live Chrome/Edge browser capture), `Q2` (Narrator/contrast/100–200% DPI), and `Q3` (clean-profile installer lifecycle) remain open before private-beta or production release.

## Chooser usability, rebuilt alpha, and reviewer hand-off - 2026-12-09

**Baseline** `9cf4671` on `workflow-handoff-2026-10-06`, 12 commits ahead of the observed GitHub `main` at `16edfdd`. GitHub verified the `teaamf` account has admin access to `teaamf/BeamKeep`.

- **Explored and changed.** Traced the Windows-to-browser setup and browser chooser across keyboard, focus, disclosure and layout. The popup exposes the chooser deadline in its live summary, keeps a user's Details disclosure open during status polling, and updates live text only when it changes. Extended the existing chooser regression and browser-rendered assertions. Added a usability review with task prompts, success criteria and remaining participant checks. Authored a written companion to the installation and use video.
- **Checked.** Full `test.ps1` passed (64 Core, 264 Windows integration, 54 extension, ledger 34 requirements / 208 cited checks, 64 error codes, 2 promotion checks). UIA E2E 54/54, UIA names 90 configured and 71 empty controls, 18 rendered WPF views, 14 popup fixture renders, 8 installer helper checks, 11 packaged native-process checks, 30 release verifier assertions and 7 disposable Brave browser session checks passed. The Brave check exercises loopback and synthetic worker state. It does not record a real native write.
- **Build and environment.** Windows sandbox initially blocked MSBuild child processes and the hardlink/junction fixtures. Locked single-node builds and approved host runs recovered those checks. NuGet's audit endpoint was unreachable, so offline builds used cached locked dependencies with NuGet audit disabled. License and vulnerability qualification remains open. Browser smoke failed to start under sandbox restrictions and independently failed in Chrome for Testing on a GPU subprocess error. The approved Brave run passed.
- **Exact rebuilt artifacts.** Verified 416 package checksums and alpha artifact gates. Unsigned installer SHA-256 `e28b8d5a106614ac914efd7e8f5a48a498d22fbdc58a5d87c61695735502babe`; package inventory `4cb5abac7aff3813d4e1dec5dc4bec5ee3aa3d29bd150d2085098d47d851f392`; extension manifest `969050a15b4699ad4c05d12c2b8ce6b831dd02caec34ee88dbf1486807faa357`; refreshed SBOM `a3df1ee10774c0db23ef403879552126d7246fb380d29f8b7d70b77c1bf8a33c`. Earlier candidate evidence reports a binding mismatch when applied to these bytes.
- **Reviewer material.** The 2:34 H.264 video combines illustrated setup, current rendered UI, and clearly identified excerpts of earlier real local captures with synthetic content. Nine preview frames and a full decode were checked. The archive groups the usability report, walkthrough, screenshots, selected test results and artifact fingerprints.
- **Git and publication.** Fast-forwarded GitHub `main` to `50d107f` from `16edfdd`, changed `teaamf/BeamKeep` to public, and verified the published [alpha walkthrough](https://github.com/teaamf/BeamKeep/releases/tag/alpha-review-2026-12-09) points to `50d107f`. GitHub reported the expected video SHA-256 `9616e4cde9f73685e39d4840c17b79cd9106239d790a9f60dc97bb4c608b2892`. The public prerelease carries the walkthrough video and GitHub's generated source archives.
- **Still open.** Stable Chrome and Edge qualification, moderated first-use and touch/pen trials, actual Narrator/contrast/DPI, clean standard-user installer lifecycle, independent candidate evidence, code signing, store approval and post-distribution smoke. No live installer, host registration or production browser profile was exercised for this candidate.

## Quick Capture validation and December runtime servicing - 2026-12-09

**Baseline** `aa6a46e` on public `teaamf/BeamKeep` `main`. GitHub Actions reported success for that commit. The walkthrough remains paired with `50d107f`.

- **Explored and changed.** Reproduced the previously reviewed Quick Capture Unicode case before the fix. Strict UTF-8 conversion threw while validating the passage. Quick Capture now rejects malformed passage and title text before it reserves a journal operation or opens a destination. Blank places consistently use automatic routing with or without a source URL. An unknown explicit place remains a rejection. Added two Windows integration assertions and linked them in the ledger.
- **Packaging and dependency evidence.** Staged the two upstream .NET licenses, the .NET runtime third-party notices, the NSIS copying terms and the project’s third-party inventory before package hashing. The first build exposed that the NSIS restore changes the process’s NuGet package directory. The corrected staging sequence copies the .NET notices first. npm's live audit returned zero advisories for the extension lock. The NuGet application package query reported no package dependencies with advisories in its scope. The bundled framework is covered by the separate SDK/runtime servicing check.
- **SDK and regression checks.** Updated the bootstrap, explicit SDK pin and shipped-runtime gate to .NET SDK `10.0.405` and self-contained runtime `10.0.16` after Microsoft's December security servicing. The initial local extraction encountered idle MSBuild workers holding the existing executable. After stopping those repository-local workers, the SDK archive and all 5,578 installed files verified. The exact older package was rejected by the new runtime policy. Full build and regressions passed with 64 Core, 266 Windows integration, 54 extension, ledger 34 requirements / 210 checks, 64 error codes and two promotion checks. UIA E2E 54/54, installer helpers 8/8 and release-verifier self-test 30/30 passed. Lockfiles remained unchanged. [Microsoft December 2026 servicing notes](https://devblogs.microsoft.com/dotnet/dotnet-and-dotnet-framework-december-2026-servicing-updates/)
- **Serviced alpha artifacts.** Verified 421 payload hashes, the five staged notice file hashes against their upstream bytes, and all 11 native-host process smoke checks. Alpha inspection passed with the self-contained runtime pin. Installer SHA-256 `b0704c2947eaa6fdfa5dd6ef1c83888476b43ae366ceabef93f5035c74218d2f`, inventory `7a4599d52b5d0be16a363d851f8ee507d8c2a5b4e5aafe5d2ad79f1db61ce2b8`, extension manifest `969050a15b4699ad4c05d12c2b8ce6b831dd02caec34ee88dbf1486807faa357`. The follow-up reviewer archive records the proof files separately from the earlier visual review archive.
- **Open qualification.** Stable Chrome and Edge and a Windows VM launcher were not found in the accessible host installation and registration locations. A clean Windows 11 standard-user environment and an independent reviewer are still needed for browser delivery, installer lifecycle and manual accessibility. No installer was run and no native-host registration or real profile was changed. The new candidate remains unsigned and requires independent review before promotion.

## Installed Brave live capture follow-up - 2026-12-09

- **Environment.** Windows 11 on the existing PC, Brave `149.1.91.180`, the already registered developer host from the serviced package on `8e65796`, and the unpacked extension from that package. Each attempt used a newly created browser profile, synthetic loopback page, local vault and host state directory.
- **Checked.** Actual Windows `Ctrl+Shift+Y` and the real browser context-menu command independently reached **Where to?**. The host listed the exact synthetic destinations before capture. Each choice wrote exactly one Markdown note with the escaped quotation, source URL, title and UTC timestamp. **Check last save** verified each original receipt and left the files byte-identical.
- **Test setup corrections.** Created the directory and existing-note fixture the shared host seeder requires. Changed the keyboard probe to read the current popup state after the browser command and expect the Markdown escaping specified by the renderer. The passing keyboard and context-menu tests used distinct synthetic selections and isolated state.
- **Cleanup and limits.** Closed and removed each disposable browser profile and its vault and host state. The existing native-host registration and the regular Brave profile were left in place. The archive retains two synthetic notes, popup screenshots, raw test results and checksums. The existing development registration precludes a clean-account installer test on this Windows profile. The Brave results substantiate the workflows on this PC. Installer lifecycle, manual accessibility, stable Chrome and Edge, independent qualification, signing and store distribution remain open.

## Standard-user installer lifecycle and obsolete runtime cleanup - 2026-12-09

- **Explored.** On the same Windows 11 PC (build `26300`), a temporary standard account launched the unsigned installer in a fresh BeamKeep profile. The background Windows logon did not resolve its default Local AppData shell folder. The direct installer path check passed and the supported silent `/D=` option pinned the install to an explicit folder inside the disposable profile. The first October-to-current upgrade completed, but uninstall left the obsolete .NET 10.0.12 DAC outside the current payload inventory.
- **Changed.** Successful upgrade cleanup retires that historical DLL only when the exact filename and both SHA-256 checks match the known earlier package and the new inventory excludes it. The helper moves the file into the existing checked upgrade backup and verifies it before cleanup. Added a Windows PowerShell 5.1 regression that preserves unrelated bytes at the same filename. The ledger now cites that installer helper.
- **Checked.** All nine installer helper checks passed. Separate fixtures retired the exact obsolete file, preserved it when the incoming package still listed it, and restored earlier payload bytes while preserving it during rollback. The rebuilt installer passed alpha artifact verification and all 421 payload hashes. Its SHA-256 is `4c76dbed2e6564f71e738c6752dfc990aede8c74fb6790e42b65e5e24c2d8aa3`. Package inventory SHA-256 is `bc2537daff66525a514b01b4a2ad0011653de1bb4d8f54ee6a6bbd5bf818f654`.
- **Live retest.** The exact rebuilt installer completed fresh install, fresh uninstall, refusal of an upgrade while the payload was locked, upgrade from the verified 5 October installer, and uninstall after the upgrade. The upgrade removed the obsolete DLL and uninstall preserved the settings file, synthetic Markdown note and unrelated install-directory file. The installed host manifest, registrations, shortcut, uninstall entry and all 421 payload hashes verified. One earlier attempt reported the documented busy uninstall preflight, and the final run completed without that refusal.
- **Cleanup and review boundary.** Removed the temporary account, profile and staged installer files after each attempt. Verified the original user's host registration remained in place, and removed the 303,609,984-byte SDK download after verification. Retained the installed SDK for builds. The explicit-path standard-user results and scripted rollback fixture are first-party evidence. Default interactive setup, actual post-extraction installer rollback, live Narrator/contrast/DPI, stable Chrome/Edge, independent qualification, signing and browser-store distribution remain open.

### Post-extraction rollback and final-browser retest - 2026-12-09

- **Rollback.** Compiled a test-only installer from the current installer source and packaged payload with one controlled manifest-writer failure after extraction. In a separate temporary standard account on this PC, it returned exit `10`, restored byte hashes for all 420 original installed files, removed the newly added license directory and backup, and preserved the original product and browser registrations. The test binary SHA-256 was `d34fa44a931ef5b37e1a439af22289565438038f8558ba685a2b6af460ffe8ca`. The real installer and its release binding were unchanged.
- **Final browser check.** Repeated both real Brave capture gestures and receipt readback against the final rebuilt package. Each wrote one synthetic Markdown note and the status lookup preserved the note bytes. Removed the disposable browser profiles, the rollback fixture and the temporary account, profile and staged files. [GitHub Actions passed for the installer fix](https://github.com/teaamf/BeamKeep/actions/runs/48380951081).
- **Qualification remaining.** The fault variant supplies first-party rollback evidence. The default interactive path, manual accessibility, stable Chrome/Edge, independent review, code signing and browser-store distribution are still open.

## Popup shortcut and keyboard focus - 2026-12-09

- **Explored and changed.** The popup and initial help text advertised the manifest’s suggested shortcut even after reassignment. The popup now reads the browser’s actual capture binding and gives guidance when it is unassigned. The context-menu instructions stay available when the browser cannot report a shortcut. When a focused action disappears or becomes unavailable, focus moves to the result heading and Tab advances from there. Unchanged polling leaves focus in place.
- **Checked.** Extension TypeScript build and 55 tests passed. The rendered suite passed all 14 popup views and exercised a reassigned shortcut, keyboard traversal, stable focus during polling, and expiry followed by Tab to **Details**, in standard and emulated forced colors. Ledger verification found all 212 cited checks. On installed Brave 149.1.91.180, a disposable browser profile loaded the rebuilt extension and displayed the browser’s actual binding. The physical shortcut wrote one synthetic Markdown note through the already packaged native host. **Check last save** verified the same note bytes, and the disposable browser profile and vault were removed. [Chromium Commands API](https://developer.chrome.com/docs/extensions/reference/api/commands#method-getAll)
- **Live remapping follow-up.** In a separate disposable Brave profile, changed the binding through the real keyboard-shortcuts settings to Ctrl+Shift+U. The reopened popup displayed that binding. Clearing the binding displayed the unassigned guidance and hid the keys. Retained screenshots of both states and removed the disposable profile.
- **Scope.** The developer extension was rebuilt. The earlier, independently identifiable installer package was retained for lifecycle review. Actual Windows contrast and Narrator, the complete manual focus and DPI review, and independent accessibility qualification remain open.

## Packaged popup and current installer qualification - 2026-12-10

- **Rebuilt.** Packaged source `885500b5a42420fb3a7da4a0a34f2c8af635f59d` to include the shortcut display and focus changes in the Windows installer. Alpha verification passed. Installer SHA-256 `12cd20909a02d80b63afdb60c0c1e886621f0d723f93c3084213fbde41cb43a6`. Payload inventory SHA-256 `c994ec020bcb060cc8b790e89f6a8fb9a5a4e047d1aca09fb7d803de392baf50`.
- **Package checks.** Verified all 421 payload hashes, the five upstream notice files, and byte equality of the five packaged extension files with the rebuilt extension. Generated the candidate CycloneDX SBOM. All 11 packaged native-host process checks passed, including create, both append paths, replay and receipt lookup.
- **Installer lifecycle.** In a temporary standard account on this Windows 11 PC, the exact installer passed fresh setup and uninstall, refused upgrade while a payload file was locked, and successfully upgraded from the verified October build. Verified all 421 installed payload hashes, browser host registrations, Start menu shortcut and uninstall entry. Upgrade retired the obsolete runtime file. Final uninstall preserved settings, a synthetic note and an unrelated file. The background user's shell did not resolve the expected Local AppData path, so setup used the supported silent `/D=` path. Removed the temporary account, profile and installer copies, and verified the original user's host registration was unchanged.
- **Brave 149.1.91.180.** With the exact packaged extension and packaged host, the actual context-menu item opened **Where to?**, wrote one synthetic Markdown note, and verified the original receipt through **Check last save** without changing the note. Separate checks used Brave settings to reassign the command to Ctrl+Shift+U and clear it. The popup displayed the reassigned binding and the unassigned guidance. Two attempts to rerun the physical default shortcut stopped at the foreground guard before sending keys. The prior successful shortcut test used the developer build from this same source. Closed and removed all disposable profiles and synthetic vaults.
- **Rendered UI checks.** All 14 popup views passed with the byte-matched extension in standard and emulated forced colors. Checked action target size, long destination labels, keyboard traversal, focus during polling, and focus recovery after the chooser expired.
- **Review scope.** The ZIP carries the package inventory, installer and browser results, cleanup checks and the earlier visual review with its own candidate hashes. Default interactive setup, live Narrator and Windows display settings, stable Chrome and Edge, independent qualification, signing and store distribution remain open. The fault-injected rollback evidence applies to the earlier test-only installer.

## Browser destination chooser keyboard controls - 2026-12-10

- **Explored and changed.** The rendered fixture reproduced the missing Down Arrow behavior on `8def3b1`. The chooser now supports Up and Down to move focus, Enter to activate the focused destination, and Escape to discard the pending selection. The popup explains the keys beside the deadline. The existing buttons, Tab order, save confirmation, polling and expiry continue to use their existing paths. Updated the user guide and reviewer tasks.
- **Checked.** All 55 extension tests passed. All 14 rendered fixtures passed in standard and emulated forced colors. Verified visible focus after arrow navigation, no capture request while moving focus, one choice request on Enter, one cancellation on Escape, and result focus after expiry or discard. Retained normal and forced-color focus screenshots.
- **Live Brave.** Brave 149.1.91.180 used its real selection context menu and the packaged native host with the current unpacked extension. In separate disposable profiles, the extension document loaded as a tab verified keyboard save and receipt readback, and cancellation followed by reload. Separate checks targeted the actual toolbar popup through Chromium's keyboard input API. Tab and arrow navigation left the vault empty, Enter saved exactly one synthetic note to the focused destination, and Escape discarded a separate selection without touching any destination. Earlier toolbar attempts exposed the need to focus the specific disposable window and send Enter with its text event. Removed every disposable profile and synthetic vault. [Chromium Escape handling test](https://chromium.googlesource.com/chromium/src/%2B/HEAD/chrome/browser/ui/views/extensions/extension_popup_interactive_uitest.cc)
- **Qualification limits.** This evidence covers keyboard behavior in the current popup code and simulated forced colors. Live Narrator, native Windows contrast themes and DPI, and stable Chrome and Edge qualification remain open.

### Keyboard chooser installer retest - 2026-12-10

- **Package.** Built the unsigned alpha from the application and extension source in `d479034dd2a477b2da33a534f6df475fda7187d9`. Alpha verification, all 421 payload hashes, the five forwarded notices and all 11 native-host process checks passed. The five bundled extension files matched the built files byte-for-byte. Installer SHA-256 `023dd78e442693107138401a3cf9dc70d613a48b57b0484a901c5bfbec0b0627`. Inventory SHA-256 `23e892e023bcdc1c6f59aaf69dc051a6689357af8e49ca3060e63a2f4042b6fa`. Retained the preceding exact installer for comparison.
- **Lifecycle and cleanup.** The exact new installer passed fresh setup, uninstall, locked-file upgrade refusal, upgrade from October and final uninstall in a temporary standard account on this Windows 11 PC. Verified the installed bytes and registrations. Settings, a synthetic note and an unrelated file survived the upgrade and uninstall. Setup used the supported silent explicit path. Removed the test account, profile and staged tool files. The original host registration was unchanged.
- **Review proof.** Reran all 14 rendered UI fixtures after matching the focused chooser screenshot copy to the real deadline. The reviewer ZIP includes that comparison, separate Brave toolbar and extension-document results, and the previous candidate's review. [GitHub CI for the keyboard change](https://github.com/teaamf/BeamKeep/actions/runs/48439482411)

## Desktop status announcements - 2026-12-10

- **Explored and changed.** The isolated WPF Reload probe on `f7935f7` read the new footer text and received zero live-region events. The desktop now raises a polite UI Automation event after a visible status or validation change. Destination checks announce the result with the place name, including when a result arrives after navigation. Footer and inline displays share one announcement for the same result. Repeated inline validation text stays quiet until it changes or is dismissed. [Microsoft WPF live-region guidance](https://learn.microsoft.com/en-us/accessibility-tools-docs/items/wpf/text_livesetting)
- **Checked.** All 59 Windows UI Automation behavioral checks passed. Five new cross-process checks received events for Reload, a destination check, a routing preview, an inline validation error and a confirmed local save. Repeating an unchanged error emitted no second event. The save wrote exactly one synthetic note. The separate Reload probe observed one matching event, and both probe fixtures were removed. The six-page control audit passed with 90 interactive controls in configured mode and 71 in empty mode. Updated the moderated reviewer tasks to capture Narrator wording, timing and duplicate announcements.
- **Scope.** The checks observed Windows UI Automation events and the note on disk. Live Narrator audio, native contrast and DPI, and independent accessibility qualification remain open.

### Desktop feedback installer retest - 2026-12-10

- **Package.** Built the unsigned alpha from the desktop source in `ed80e749cda22ecd6294199317e9eaaf6252ddd9`. Alpha verification, all 421 payload hashes, the five notice checks and all 11 native-host process checks passed. The five browser extension files matched the preceding reviewed extension byte for byte. Installer SHA-256 `8c26efa38fae6c1249648785456550d3e9d9b07257d767a668e7475a81135d73`. Inventory SHA-256 `33273c5848492be2259db19aa04a41dd8a75b6f15533965477cebc95e40438f7`.
- **Lifecycle and cleanup.** The exact installer passed fresh setup, uninstall, locked-file upgrade refusal, upgrade from October and final uninstall in a temporary standard account on this Windows 11 PC. Setup used the supported silent explicit path. The upgrade and uninstall preserved the test settings, note and unrelated file. Removed the test account, profile and staged files and verified the original host registration. The synthetic review produced 18 desktop images at 96 DPI, then the three render fixtures were removed.
- **CI history.** The source commit built successfully. Its first hosted run stopped in an existing Windows filesystem test. Neither that test nor its product code changed in the desktop accessibility commit. Requested a rerun of the failed job and retained the first outcome. [GitHub CI attempts](https://github.com/teaamf/BeamKeep/actions/runs/48441329019)
