# BeamKeep handoff

Written 6 October 2026 under the Adaptive Agent Workflow v4.2 (modular tier: `WORKFLOW.md`, `AGENT_INTERACTION.md`, `PROJECT_TEMPLATE.md`, `PROFILES.md`, `PRACTICAL_PLAYBOOKS.md` from `C:\Users\__\.dev\GeneralWorkFlow\AdaptiveAgentWorkflow`). The author is a first-party coding agent working in this repository. Nothing in this document comes from an independent review.

This is the durable resume note: it explains the project and its current state, and says what to do next. [STATUS.md](STATUS.md) remains the historical evidence log and [production/](production/) holds the per-candidate records. This file summarises them and does not replace them. If the two disagree, the dated evidence records win, and this file should be corrected.

## 1. Objective

BeamKeep is an installed Windows application that moves a passage a person explicitly selected in the browser into a destination they have authorized, and keeps the source details with it. The first complete journey is:

> select text in Chrome/Edge → right-click **Save selection with BeamKeep** (or Ctrl+Shift+Y) → deterministic routing → a local Markdown note (for example in an Obsidian vault) → an honest local receipt in the browser.

The engineering objective is in [STATUS.md](STATUS.md): *build, independently audit, harden, package, ship and verify BeamKeep V1.* The product is currently an **unsigned private alpha**. Private beta, RC and production are not qualified.

## 2. Philosophy (the rules that explain the code)

| Principle | Where it shows |
|---|---|
| **Honest outcomes over optimistic ones.** "Saved" means a verified local write, never remote sync. Every outcome is confirmed, rejected, partial or unknown. | `LocalWriteResult`, `OperationJournal`, popup `present()` |
| **Never retry an uncertain write.** A timeout, disconnect or interrupted delivery reports *unknown* and asks the person to inspect the note. | `background.ts send()`, `NativeSession.Handle` |
| **Captured content is data, never control.** Text, URLs and titles never become paths, configuration, templates or commands. The browser cannot change destinations or rules. | `QuoteRenderer.Escape`, settings-owned destination IDs, the protocol allowlist |
| **Fail closed at every boundary.** Strict JSON (no unknown or duplicate members), bounded frames, exact extension origin, NTFS-only, no reparse points or hardlinks, pinned folder identity. | `NativeSession`, `StrictJson`, `SafeVault.OpenChain` |
| **Privacy by omission.** Diagnostics, the journal, reservations and responses contain no passage text, URL, title or absolute path. | Canary assertions in the Windows tests |
| **No speculative architecture.** One compile-time Markdown adapter, no plugin framework, no broker/service, no cloud. Extract an adapter interface only when a real second destination exists. | [DESTINATION_ADAPTER_SPEC](production-plan/DESTINATION_ADAPTER_SPEC.md) |
| **Evidence states are explicit.** Scope-limited claims; synthetic tests are not stable-browser qualification; agent audits are not external sign-off. | Every status document |

## 3. End uses

1. **Research collection.** Each selection becomes a new note (`capture-<operationId>.md`) in a chosen vault folder. This is the default and only non-experimental mode.
2. **Website routing.** Ordered host rules (exact or including subdomains) send each site to a place. The first enabled match wins, then the default destination, then a two-minute browser chooser.
3. **One research log.** *Append to an existing note* (`append-existing`, experimental) appends selections from any site to one UTF-8 `.md` note. Front matter, BOM and CRLF are preserved, and the note can be edited between captures.
4. **Group by page.** *Group by source* (`append`, experimental) appends captures from the same page to one BeamKeep-managed note with checksummed blocks.
5. **Recovery.** **Check last save** in the popup asks the host for the authenticated journal receipt of the last operation, without resending the passage.

Explicitly out of scope: AI, cloud or accounts, clipboard or history monitoring, universal Windows capture, network destinations, Firefox/ARM64/Windows 10, and automatic retries ([PRODUCT_CONTRACT](production-plan/PRODUCT_CONTRACT.md)).

## 4. Architecture

```text
Chrome/Edge MV3 extension (TypeScript)             BeamKeep.App (WPF settings, closed after setup)
  background.ts  capture → validate → port            Places / Rules / Browser / Help / Home
  popup.ts       state, chooser, Check last save      ConfigurationEditor (guarded revisions + undo)
  protocol.ts    strict response validator                       │ writes
        │ Native Messaging, 4-byte LE frame, JSON v1             ▼
        ▼                                      %LOCALAPPDATA%\BeamKeep\configuration.json (+ .previous)
BeamKeep.Host.exe (per session, origin allowlist)               ▲ reads
  NativeSession  framing → strict parse → handshake | destinations | capture | status
        │
        ├─ BeamKeep.Core   CapturePolicy, UrlNormalizer, RoutingEngine, QuoteRenderer, SourceIdentity
        ├─ OperationJournal  DPAPI key + HMAC intent/terminal records  → operations-v1\
        └─ LocalMarkdownAdapter → SafeVault (handle-pinned NTFS writes) → vault\folder\*.md
                                  OperationReservations (legacy existing-note) → append-operations\
```

| Project | Responsibility | Size |
|---|---|---|
| `src/BeamKeep.Core` (net10.0) | Pure domain: capture validation, URL normalization, ordered routing, Markdown escaping, source identity, protocol records | ~150 lines |
| `src/BeamKeep.Windows` (net10.0-windows) | Native protocol session, configuration store and editor, operation journal, DPAPI key, write modes, SafeVault filesystem writer, managed note format | ~1,000 lines |
| `src/BeamKeep.Host` | Executable entry for Native Messaging; checks `allowed-origins.json` | 23 lines |
| `src/BeamKeep.App` (WPF) | Settings UI built in code with shared `Ui` helpers and `Theme.xaml` | ~690 lines |
| `extension/` | MV3 worker, popup, protocol validator, esbuild bundle | ~320 lines |
| `tests/` | Custom `Check(...)` console harnesses: Core (43), Windows integration (146, including real child-process crash and race probes) | |
| `extension/test/` | Node VM tests of the bundled worker and popup with mocked `chrome.*` (35) | |
| `scripts/`, `installer/` | Packaging, NSIS per-user installer, release-gate verifier, smoke tests, guide builders | |

**Trust boundaries:** web page → extension (untrusted page content), extension → host (exact origin, strict schema), host → filesystem (handle-pinned identity, no aliases), settings app → configuration (revision guard and cross-process mutex). **Persisted state:** configuration JSON, `operations-v1/` journal (≤ 50,000 records, no expiry by design), `append-operations/` reservations, and notes.

## 5. Project contract (PROJECT_TEMPLATE)

| Field | Value |
|---|---|
| Mission | Modify an existing project: write this handoff, refactor without changing behavior, then close workflow-alignment gaps |
| Requested mode | Modify, review and investigate |
| Deliverables | `docs/HANDOFF.md`, `docs/REFACTOR_PLAN_2026-10-06.md`, behavior-preserving code changes, gap integrations, and updated status |
| Exclusions | No new product features, no change to wire protocol v1 or persisted formats, no installer execution, browser registration, publishing, signing or commits/pushes without the owner's request, and no rewrite of the test harness |
| Inputs and baseline | Untracked working tree (the repository has **no commits**). Baseline snapshot: `scratchpad/baseline/src.tar` |
| Security posture | Untrusted inputs (web content) plus private data (notes) plus local state changes, so the protocol and filesystem paths are **high consequence** |
| Profiles | P1 Software and systems (primary), P2 Interfaces (no UI change planned), P5 Documents |
| Assurance | High consequence for `SafeVault`, `OperationJournal`, `NativeSession`, `ConfigurationStore`. Standard for the extension and build scripts. Lightweight for documentation |
| Required evidence | The full regression suite passes unchanged (no test edited to pass), plus semantic-equivalence evidence for refactors of high-consequence code |
| Independence | **Not available in this session.** High-consequence refactors finish as READY_FOR_REQUIRED_REVIEW, not accepted |
| Environment | Windows 11 Pro x64, pinned .NET SDK 10.0.401 in `.tools`, Node 24.16.0. **Only Windows PowerShell 5.1 is installed; PowerShell 7 is absent** |
| Retry policy | At most two retries of a transient failure, then three repair attempts per hypothesis, then replan |

## 6. What has been done (summary of STATUS.md)

| Date | Milestone |
|---|---|
| 7–8 Sep | First vertical slice: MV3 capture → native host → create-new Markdown. Strict framing, bounded config, routing validation, lifecycle tests, packaged-host smoke |
| 8–23 Sep | Experimental append-per-source (managed format, pinned handles, 12-writer and 400-attempt concurrency probes), independent blind append audit, per-user NSIS installer with ownership-checked uninstall and rollback |
| 24 Sep | Installer follow-up hardening and promotion rollback. 29 core, 61 Windows and 13 extension checks |
| 2 Oct | Review and rebuild: session-memory chooser recovery, stale-window settings guard, destination-neutral `markdown` adapter ID, **existing-note** destination, review of 550 design-advice items, five-page UI, 16-page illustrated guide |
| 3 Oct | Authenticated recovery across all write modes (DPAPI + HMAC journal), **Check last save**, independent browser and boundary agent audits, SDK servicing to 10.0.401 and runtime 10.0.12, exact-artifact release-gate verifier. 220 checks |
| 5 Oct | Visual simplification candidate (selection → place → note), rendered popup fixtures, unsigned installer `fb6d5eed…5fb6` (recorded, not re-verified here) |

## 7. Verified state at handoff (observed 6 October 2026)

| Check | Result |
|---|---|
| `build.ps1` (Debug host and app, extension `npm ci` + build) | **Pass**. Zero errors; npm prints an "Unknown user config allow-scripts" warning |
| Core tests | **43 pass** |
| Windows integration tests | **146 pass** |
| Extension tests (`npm test`) | **35 pass** |
| `smoke-release-promotion.ps1` from `test.ps1` | **Fails under PS 5.1** because it uses `-Encoding utf8NoBOM`, which needs PowerShell 7. This is an environment and precondition gap, not a product regression |
| Package, installer and release gates | Not re-run (they need PS 7; packaging was outside this session's scope) |

## 8. Open findings and gaps

Product qualification (owned by the project roadmap and unchanged by this session): stable Chrome/Edge end-to-end tests, the filesystem fault/adversary campaign, Obsidian active-editor append, clean-profile installer lifecycle, accessibility, privacy, performance and SBOM work, journal compaction (K17), signing, store identities, and Sync/OneDrive. See [PRIVATE_BETA_CANDIDATE](production/PRIVATE_BETA_CANDIDATE.md).

Engineering and workflow gaps found in this session:

| ID | Gap | Impact |
|---|---|---|
| H1 | The repository has no commits | No version checkpoints or reviewable diffs, and test changes cannot be audited (workflow §9, §10, §13) |
| H2 | PowerShell 7 is required but not declared or checked | `test.ps1` fails late and obscurely on PS 5.1 |
| H3 | Protocol constants and limits are duplicated across C# and TypeScript without a shared contract check | Silent drift risk at the trust boundary |
| H4 | No requirement-to-evidence ledger maps the contract invariants to the checks that cover them | Workflow §13 ledger missing; coverage is spread across prose |
| H5 | No agent instruction file in the repository | Each session has to rediscover the rules and the workflow |
| H6 | `.gitignore` omits `extension/.npm-cache/` (31 MB) and `tmp/` | A first commit would capture caches |

Status after this session: H2–H6 are closed (plan Part B). H1 is open and needs the owner's decision.

## 9. Session outcome and next ready work

This session's refactor (Part A) and gap integration (Part B) are recorded in [REFACTOR_PLAN_2026-10-06.md](REFACTOR_PLAN_2026-10-06.md#results). After the session, **242 checks pass** (43 core, 157 Windows, 42 extension), plus the [requirements ledger](REQUIREMENTS_LEDGER.md) check. H2–H6 are closed. H1 (no commits) needs the owner's decision.

Follow-up the same day: the work is committed on branch `workflow-handoff-2026-10-06` (`df61b75` baseline, `e872fa5` refactor, `bc78598` records). An independent review found **no regression**, so the refactor is ACCEPTED_FOR_STATED_SCOPE. PowerShell 7.5.11 is in `.tools\pwsh`, and the full `test.ps1` passes under it, including the release-promotion smoke. Details: [plan follow-up](REFACTOR_PLAN_2026-10-06.md#follow-up-commits-independent-review-and-powershell-7-6-october-2026).

**Second session, same day:** [HARDENING_PLAN_2026-10-06.md](HARDENING_PLAN_2026-10-06.md). Changes:
- Long-path writes work.
- F5 is fixed.
- A pre-existing junction TOCTOU in note opening is closed with handle-relative `NtCreateFile`.
- Non-canonical data directories are rejected.
- Static no-egress checks and a namespace-replacement campaign were added.

Results: 43 core, 174 Windows and 45 extension checks pass. The changes are uncommitted, in worktree `inspiring-moore-3f386b`, with status READY_FOR_REQUIRED_REVIEW.

Next ready work, in order:

**9 October cloud session** (see STATUS):
- The journal indexed reader is designed in [compaction design §5a](production/JOURNAL_COMPACTION_DESIGN.md). It needs the owner's approval of the new `.idx` file and of the narrower fail-closed scope before any code is written.
- Installer option A was added (exit code 14), with smoke assertions. It ran under Wine, not yet on Windows.
- Third-party notices are ready for review.
- One extension guidance fix landed (46 extension checks).
- 10 October continuation: C# now cross-compiles in the cloud (Ubuntu SDK 10.0.112). Core passes 43 of 43. The Windows suite passes 205 of 207 under Wine; the 2 failures are NTFS folder-swap checks Wine cannot model. Ten new compaction kill and race checks were added. A ceiling benchmark under Wine extrapolates to about 6 s and 1 GB per process at 250,000 records.
- To verify on Windows, run `build.ps1` and `test.ps1` (expect 43 core, 207 Windows and 46 extension checks), then `package.ps1`, the installer smoke and `scripts\measure-journal-ceiling.ps1`.

**7 October groundwork (no approval-gated steps):**
- UIA audit script with an accessibility fix.
- [Journal compaction design](production/JOURNAL_COMPACTION_DESIGN.md), which needs your decision on the downgrade control.
- [Third-party notices draft](production/THIRD_PARTY_NOTICES.md).

0. ~~Merge~~ Done: `workflow-handoff-2026-10-06` was fast-forwarded on 7 October. **Owner action:** run `register-dev-host.ps1`, then `scriptssmoke-installer-preserving-dev-registration.ps1` (PowerShell 7). Then load `artifactspackageBeamKeepxtension` unpacked in stable Chrome and Edge and save a selection. This session's permission policy blocked the registry writes these need.
1. ~~Package the refactored source.~~ Done on 7 October from `749b71a`: alpha gate passes, unsigned installer `f96d1b3c…f431`. See STATUS. Remaining release work needs real browsers, an installer lifecycle run, signing and reviewed evidence. **Original step:** Run `.tools\pwsh\pwsh.exe -File package.ps1`, then `scripts\verify-package.ps1`, `scripts\smoke-native-host.ps1` and `scripts\verify-release.ps1 -Stage alpha`. This needs the owner's approval: the session's permission policy refused it. The previous candidate is archived under `artifacts/ui-review-2026-10-05/candidate/`.
2. ~~Fix review finding F5.~~ Done in the second session. Still open: journal and reservation files are opened by path inside `%LOCALAPPDATA%\BeamKeep`, which is outside the same-user threat model. A runtime egress observation and a machine with `LongPathsEnabled=0` are also unchecked.
3. **Product milestone (unchanged):** [Private Beta Candidate qualification](production/PRIVATE_BETA_CANDIDATE.md). Ledger rows marked Partial or Open name the evidence still missing.

## 10. Resume procedure

1. Read this file, then the latest dated entry in [STATUS.md](STATUS.md) and the plan's results section.
2. Check reality: `git status`, and confirm `.tools\dotnet\dotnet.exe --version` reports 10.0.401 and `node --version` reports v24.16.0.
3. Fastest smoke: `.\build.ps1`, then `.tools\pwsh\pwsh.exe -File test.ps1` (or `.\test.ps1` under any PowerShell 7). Under Windows PowerShell 5.1 every application suite and the ledger check run, and only the final PS 7 release smoke stops. Expect 43, 174 and 45 checks with the second-session changes. Expect 43, 157 and 42 at `94e0745`. Restore with `-r win-x64 --locked-mode` only: a plain `dotnet build` rewrites the lock files and breaks `build.ps1`.
4. Do not delete `%LOCALAPPDATA%\BeamKeep\operations-v1` or `append-operations`. They hold replay protection.
5. Start new work only after the smoke run matches the recorded counts.
