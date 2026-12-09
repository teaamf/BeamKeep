# BeamKeep handoff

Written 6 October 2026 (updated 27 November 2026) under AgentWorkflow v4.3 (Tier 1 Modular: `WORKFLOW.md`, `AGENT_INTERACTION.md`, `PROJECT_TEMPLATE.md`; on-demand modules: `PROFILES.md` P1/P2/P5, `UI_DESIGN_PROTOCOL.md`, `UI_REVIEW_PLAYBOOK.md`, `PRACTICAL_PLAYBOOKS.md`, `WORKFLOW_CONFIGURATION.md`, `CONTINUOUS_IMPROVEMENT.md`). The author is a first-party coding agent working in this repository. Nothing in this document comes from an independent review.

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
  background.ts  capture → validate → port            Home / Capture / Places / Rules / Browser / Help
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
| `src/BeamKeep.Core` (net10.0) | Pure domain: capture validation, URL normalization, ordered routing (`WouldDuplicatePredicate`), Markdown escaping, source identity, protocol records | 343 lines (`8 .cs`) |
| `src/BeamKeep.Windows` (net10.0-windows) | Native protocol session, configuration store/editor/commands, operation journal, DPAPI key, write modes, SafeVault filesystem writer, managed note format, `QuickCaptureService`, `BrowserSetupChecker`, `DestinationCheckStore`, `DiagnosticLog` | 2,452 lines (`23 .cs`) |
| `src/BeamKeep.Host` | Executable entry for Native Messaging; checks `allowed-origins.json`; optional `--data-dir=` / `BEAMKEEP_DATA_DIR` | 45 lines (`1 .cs`) |
| `src/BeamKeep.App` (WPF) | 6-page settings UI (Home, Capture, Places, Rules, Browser, Help) built in code with shared `Ui` helpers, keyboard shortcuts, focus preservation, `.previous` restore / quarantine, and `Theme.xaml` | 1,342 lines (`8 .cs`) |
| `extension/` | MV3 worker, popup (auto-expanded error details), protocol validator, guidance table, pure outcome/session/selection core, esbuild bundle | 374 lines (`8 .ts` in `src/`) |
| `tests/` | Custom `Check(...)` console harnesses: Core, Windows integration (crash, race, Quick Capture, BrowserSetupChecker, SettingsMessages, ConfigurationStore/DiagnosticLog probes), and UIA E2E (`BeamKeep.E2E.UiaTests`) | |
| `extension/test/` | Node VM tests of the bundled worker, outcomes, session, and popup with mocked `chrome.*` | |
| `scripts/`, `installer/` | Packaging, NSIS per-user installer, release-gate verifier, smoke tests, guide builders | |

**Trust boundaries:** web page → extension (untrusted page content), extension → host (exact origin, strict schema), host → filesystem (handle-pinned identity, no aliases), settings app → configuration (revision guard and cross-process mutex). **Persisted state:** configuration JSON, `operations-v1/` journal (≤ 50,000 records, no expiry by design), `append-operations/` reservations, and notes.

## 5. Project contract (PROJECT_TEMPLATE)

| Field | Value |
|---|---|
| Mission | Historical 6 Oct baseline handoff and refactor; updated 27 Nov 2026 for resilience/UX redesign, privacy-safe diagnostics, UIA/smoke coverage, and AgentWorkflow v4.3 alignment |
| Requested mode | Modify, review and investigate |
| Deliverables | `docs/HANDOFF.md`, `docs/REFACTOR_PLAN_2026-10-06.md`, `docs/audits/REDESIGN_AND_WORKFLOW_ASSESSMENT_2026-11-27.md`, invariant-preserving Core/Windows/App/Host/Extension changes, expanded automated checks, and updated `docs/STATUS.md` |
| Exclusions | No protocol v1 wire or persisted format changes, no installer execution, browser registration, publishing, signing or commits/pushes without explicit owner approval, and no test oracle weakening |
| Inputs and baseline | Historical 6 Oct baseline (`df61b75`); current branch `workflow-handoff-2026-10-06` (`b3807e3`, 7 commits ahead of `origin/main` `16edfdd`) + uncommitted working tree |
| Security posture | Untrusted inputs (web content) plus private data (notes) plus local state changes, so the protocol and filesystem paths are **high consequence** |
| Profiles | P1 Software and systems (primary), P2 Interfaces, P5 Documents |
| Assurance | High consequence for `SafeVault`, `OperationJournal`, `NativeSession`, `ConfigurationStore`, [installer/BeamKeep.nsi](../installer/BeamKeep.nsi), [QuickCaptureService](../src/BeamKeep.Windows/QuickCaptureService.cs), and [DiagnosticLog](../src/BeamKeep.Windows/DiagnosticLog.cs). Standard (requiring Standard-tier fresh-context review per `WORKFLOW.md` §3) for `src/BeamKeep.App`, the extension, and build scripts. Lightweight for documentation |
| Constraints (hard / soft / inferred) | **Hard:** protocol v1, schema v1 (`D21`), `Local\BeamKeep.*` mutexes, `operations-v1`/`append-operations` replay protection, oracle integrity, and [CLAUDE.md](../CLAUDE.md) approval gates (`register-dev-host.ps1`, installer, real browsers, publish, sign, commit). **Soft:** unsigned private-alpha UI polish, non-blocking rule-overlap warnings, documentation formatting. **Inferred:** local `.tools\` layout (`.tools\dotnet`, `.tools\pwsh`, `.tools\nsis`, `.tools\chrome`) and `os.homedir()` / env-var Playwright discovery |
| Gate applicability (`WORKFLOW.md` §2) | `REQUIRED`: full suite (`test.ps1` + ledger/error-inventory), UIA/host/installer-helper/release-selftest gates, fresh-context independent review (`READY_FOR_REQUIRED_REVIEW`), owner approvals (`CLAUDE.md`). `NOT_APPLICABLE`: regulated certification (`WORKFLOW.md` §3 — unsigned private alpha, no regulated standard claimed; owner: project contract), AI-feature rules (`UI_DESIGN_PROTOCOL.md` §U9 — no AI/autonomous behavior in product scope per §3; owner: `PRODUCT_CONTRACT.md`), Firefox/ARM64/Windows 10/network-sync gates (explicitly out of scope in §3; owner: `PRODUCT_CONTRACT.md`). `Open`: `Q1`–`Q3`, manual Narrator/DPI/contrast/visual review, physical fault injection, runtime egress, signing |
| Consequential rules (`§F2`) | Consolidated in the [§F2 Enforcement summary](#f2-enforcement-summary) table below (blocking repo scripts, lean PR CI, and advisory host `soft_deny`) |
| UI direction & capture readiness | 6-page WPF UI (`Home`, `Capture`, `Places`, `Rules`, `Browser`, `Help`; `selection → place → note`, startup corrupt banners, window-level D85 async/epoch fencing) + MV3 popup (7 states, auto-expanded `<details>`). Automated Semantic (`check-uia-names.ps1`: 90 configured / 71 empty), Outcome (`BeamKeep.E2E.UiaTests`, `check-visual-interface.cjs`, `smoke-browser-session.mjs`), and Rendered (`§U5` in `artifacts/ui-review-2026-12-01/` and [BeamKeep-Visual-Guide.html](../output/ui/BeamKeep-Visual-Guide.html); see [VISUAL_SIMPLIFICATION.md](design-review/VISUAL_SIMPLIFICATION.md)) checks pass; manual `Q2` (Narrator, real contrast theme, 100–200% DPI) remains `Open` |
| Required evidence | The full regression suite passes unchanged (no test edited to pass), plus semantic-equivalence evidence for refactors of high-consequence code |
| Independence | **Not available in first-party sessions.** High-consequence changes finish as READY_FOR_REQUIRED_REVIEW, not accepted |
| Environment | Windows 11 Pro x64, SDK from `global.json` in `.tools`, Node 24.16.0, bundled PowerShell 7.5.11 in `.tools\pwsh` (system `powershell.exe` is 5.1) |
| Resource limits, retry policy and stopping boundary | **Retry:** at most two retries of a transient failure, then three repair attempts per hypothesis, then replan (never auto-retry an uncertain capture). **Limits:** `50,000` live journal records (`OperationJournal.MaximumOperations`; `>= 80%` / `40,000` summary warning), `1 MiB` config cap, `512 KiB` / `64 KiB` native frames, `512 KiB` / `1,500`-entry diagnostic ring, `20`-step undo, `20`-min CI job timeout. **Stop/escalate:** on unknown/corrupt state, exhausted retries, oracle failures, or approval-gated actions (`CLAUDE.md`) |
| Provisional-work bound | `1` unaccepted material increment per dependency chain (`WORKFLOW.md` §4); stacked uncommitted working tree closed via Stage 3 sliced local commits on `workflow-handoff-2026-10-06` |

### §F2 Enforcement summary

| Mechanism | Scope | Exclusions | Invocation | Status & owner | `§O4` / validation status |
|---|---|---|---|---|---|
| [check-ledger.ps1](../scripts/check-ledger.ps1) | [REQUIREMENTS_LEDGER.md](REQUIREMENTS_LEDGER.md) vs `tests/**/*.cs` & `extension/test/*.mjs` (34 reqs / 208 cited checks) | Trailing `*` prefix citations; ignores `smoke-browser-session.mjs` | `test.ps1` | **Blocking** (`throw` → exit 1); `@teaamf` | Verified (removed/renamed check names fail) |
| [check-error-inventory.ps1](../scripts/check-error-inventory.ps1) | [ERROR_CODE_INVENTORY.md](production-plan/ERROR_CODE_INVENTORY.md) vs `src/**/*.cs` & `extension/src/**/*.ts` (64 codes / 57 rows) | `$notCodes` at `:9` (`CSWINRT_USE_WINDOWS_UI_XAML_PROJECTIONS`, `TRUSTED_CONTEXTS`, `BEAMKEEP_DATA_DIR`); ignores `bin`/`obj`/`node_modules`/`dist` | `test.ps1` | **Blocking** (`throw` → exit 1); `@teaamf` | Verified 2026-12-02 in disposable `%TEMP%\beamkeep-o4-<guid>` (temp dir deleted): valid baseline `exit 0` (`64` source codes / `57` rows / `64` listed codes); unlisted code `O4_SYNTHETIC_UNLISTED_CODE` `exit 1` (`:52`); stale row `O4_SYNTHETIC_STALE_CODE` `exit 1` (`:56`) |
| [test-installer-helpers.ps1](../scripts/test-installer-helpers.ps1) | `check-install-path.ps1` & `check-uninstall-ready.ps1` under Windows PowerShell 5.1 (8 checks) | Isolated temp dirs/junctions only (does not execute `BeamKeep-Setup.exe` or mutate HKCU) | Manual & `ci.yml` | **Blocking** in CI (`exit != 0`); `@teaamf` | Valid/invalid exit codes (`0`/`10`/`12`/`13`) exercised directly |
| [ci.yml](../.github/workflows/ci.yml) | `bootstrap.ps1`, `build.ps1`, `test.ps1`, `test-installer-helpers.ps1`, `verify-release.ps1 -SelfTest`, `smoke-native-host.ps1`, fast markdown-link & portability checks | `write-sbom.ps1`, UIA E2E, `smoke-browser-session.mjs`, CodeQL (deferred to `P-F4`) | `pull_request` / `push` (`main`, `workflow-handoff-*`), `workflow_dispatch` | **Blocking** PR/push gate; `@teaamf` | Equivalent local gates verified (`git diff --exit-code` self-check) |
| `~/.claude/settings.json` (`autoMode.soft_deny`) | Advisory blocks on `Remove-Item:%LOCALAPPDATA%\BeamKeep\operations-v1*`, `*append-operations*`, plus `$defaults` | Prefix rule only; not an OS sandbox covering `rm`, `del`, or `[IO.File]::Delete` | Host policy | **Advisory** (paired with `CLAUDE.md`); local owner | JSON schema & `§F2` valid/invalid syntax controls verified (`L1`) |

## 6. What has been done (summary of STATUS.md)

| Date | Milestone |
|---|---|
| 7–8 Sep | First vertical slice: MV3 capture → native host → create-new Markdown. Strict framing, bounded config, routing validation, lifecycle tests, packaged-host smoke |
| 8–23 Sep | Experimental append-per-source (managed format, pinned handles, 12-writer and 400-attempt concurrency probes), independent blind append audit, per-user NSIS installer with ownership-checked uninstall and rollback |
| 24 Sep | Installer follow-up hardening and promotion rollback. 29 core, 61 Windows and 13 extension checks |
| 2 Oct | Review and rebuild: session-memory chooser recovery, stale-window settings guard, destination-neutral `markdown` adapter ID, **existing-note** destination, review of 550 design-advice items, five-page UI, 16-page illustrated guide |
| 3 Oct | Authenticated recovery across all write modes (DPAPI + HMAC journal), **Check last save**, independent browser and boundary agent audits, SDK servicing to 10.0.401 and runtime 10.0.12, exact-artifact release-gate verifier. 220 checks |
| 5 Oct | Visual simplification candidate (selection → place → note), rendered popup fixtures, unsigned installer `fb6d5eed…5fb6` (recorded, not re-verified here) |

## 7. Historical baseline snapshot (observed 6 October 2026; superseded)

> Historical point-in-time snapshot before `b3807e3`, bundled PowerShell 7.5.11, and the 2026-11-26/27 changes. For current verified toolchain versions and test counts, see the latest dated entry in [STATUS.md](STATUS.md).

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
| H1 | (Historical 6 Oct) The repository initially had no commits | No version checkpoints or reviewable diffs, and test changes could not be audited (workflow §9, §10, §13) |
| H2 | PowerShell 7 is required but not declared or checked | `test.ps1` fails late and obscurely on PS 5.1 |
| H3 | Protocol constants and limits are duplicated across C# and TypeScript without a shared contract check | Silent drift risk at the trust boundary |
| H4 | No requirement-to-evidence ledger maps the contract invariants to the checks that cover them | Workflow §13 ledger missing; coverage is spread across prose |
| H5 | No agent instruction file in the repository | Each session has to rediscover the rules and the workflow |
| H6 | `.gitignore` omits `extension/.npm-cache/` (31 MB) and `tmp/` | A first commit would capture caches |

Status: H1–H6 from 6 October 2026 are closed (H1 closed with 7 commits on `workflow-handoff-2026-10-06` through `b3807e3`, and bundled PowerShell 7.5.11 in `.tools\pwsh`; the subsequent 2026-11-26/27 working-tree diff remains uncommitted awaiting fresh-context review and owner approval).

## 9. Session outcome and next ready work

This session's 6 October refactor (Part A) and gap integration (Part B) are recorded in [REFACTOR_PLAN_2026-10-06.md](REFACTOR_PLAN_2026-10-06.md#results). At that snapshot, **242 checks passed** (43 core, 157 Windows, 42 extension), plus the [requirements ledger](REQUIREMENTS_LEDGER.md) check (H2–H6 closed; H1 closed later that day as recorded below).

Follow-up the same day: the work is committed on branch `workflow-handoff-2026-10-06` (`df61b75` baseline, `e872fa5` refactor, `bc78598` records). An independent review found **no regression**, so the refactor is ACCEPTED_FOR_STATED_SCOPE. PowerShell 7.5.11 is in `.tools\pwsh`, and the full `test.ps1` passes under it, including the release-promotion smoke. Details: [plan follow-up](REFACTOR_PLAN_2026-10-06.md#follow-up-commits-independent-review-and-powershell-7-6-october-2026).

**Second session, same day:** [HARDENING_PLAN_2026-10-06.md](HARDENING_PLAN_2026-10-06.md). Changes:
- Long-path writes work.
- F5 is fixed.
- A pre-existing junction TOCTOU in note opening is closed with handle-relative `NtCreateFile`.
- Non-canonical data directories are rejected.
- Static no-egress checks and a namespace-replacement campaign were added.

Results: 43 core, 174 Windows and 45 extension checks pass. The changes are uncommitted, in worktree `inspiring-moore-3f386b`, with status READY_FOR_REQUIRED_REVIEW.

Next ready work, in order:

**7 October groundwork (no approval-gated steps):**
- UIA audit script with an accessibility fix.
- [Journal compaction design](production/JOURNAL_COMPACTION_DESIGN.md), which needs your decision on the downgrade control.
- [Third-party notices draft](production/THIRD_PARTY_NOTICES.md).

0. ~~Merge~~ Done: `workflow-handoff-2026-10-06` was fast-forwarded on 7 October. **Owner action:** run `register-dev-host.ps1`, then `scripts\smoke-installer-preserving-dev-registration.ps1` (PowerShell 7). Then load `artifacts\package\BeamKeep\Extension` unpacked in stable Chrome and Edge and save a selection. This session's permission policy blocked the registry writes these need.
1. ~~Package the refactored source.~~ Done on 7 October (`22953c4`, unsigned installer `2145c81e...` in `artifacts\release\BeamKeep-Setup.exe`; `749b71a` earlier produced `f96d1b3c...f431`). **Note (2026-11-27):** That 7 Oct package predates commits `622fb9d..b3807e3` and the current uncommitted working tree; re-run `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\package.ps1` (followed by `verify-package.ps1`, `smoke-native-host.ps1`, and `verify-release.ps1 -Stage alpha`) before installing or registering dev host changes. Remaining release work needs real browsers, an installer lifecycle run, signing and reviewed evidence. The previous candidate is archived under `artifacts/ui-review-2026-10-05/candidate/`.
2. ~~Fix review finding F5.~~ Done in the second session. Still open: journal and reservation files are opened by path inside `%LOCALAPPDATA%\BeamKeep`, which is outside the same-user threat model. A runtime egress observation and a machine with `LongPathsEnabled=0` are also unchecked.
3. **Product milestone (unchanged):** [Private Beta Candidate qualification](production/PRIVATE_BETA_CANDIDATE.md). Ledger rows marked Partial or Open name the evidence still missing.

### Workflow provenance (`AgentWorkflow` v4.2 → v4.3, `§C5`)

- **Transition:** Upgraded standing rules from `AgentWorkflow` v4.2 (machine-local path) to `AgentWorkflow` v4.3 Tier 1 Modular (`CLAUDE.md:7`, with fallback to `CLAUDE.md` + `.agents/skills/beamkeep-development/SKILL.md` when no local `AgentWorkflow` v4.3 copy is present).
- **Customization assets (`L1`–`L4`) & rollback:**
  - `L1` (user-local, outside Git — `~/.claude/settings.json`): updated 4 `autoMode.environment` entries (lines 13, 16, 20, 32) for `origin` (`teaamf/BeamKeep.git`), `main` vs unset `refs/remotes/origin/HEAD`, and worktrees, preserving `soft_deny` (`operations-v1*`, `*append-operations*`). Rollback: restore the 4 prior strings (retain/revert subject to owner `§A3` sign-off).
  - `L2` (repo skill — `.agents/skills/beamkeep-development/SKILL.md`): synced exact verification flags, clone/`.tools` notes, `docs/USER_GUIDE.md:116` MSIX trap, `ERROR_CODE_INVENTORY.md` sync, and excluded frozen `749b71a` `docs/production/THIRD_PARTY_NOTICES.md` from routine sync (`agents/openai.yaml` untouched). Rollback: `git checkout` / remove `.agents/`.
  - `L3` (repo standing rules — `CLAUDE.md`, `AGENTS.md`): removed machine-local path, added `ERROR_CODE_INVENTORY.md` rule and `SKILL.md` + fallback pointer (`CLAUDE.md:7`, `< 3,500` B), added 3-line `AGENTS.md`. Rollback: `git checkout -- CLAUDE.md` and remove `AGENTS.md`.
  - `L4` (user-local, outside Git — `~/.gemini/config/skills/learn-from-session/SKILL.md`): created global `/learn-from-session` skill. Rollback: delete `~/.gemini/config/skills/learn-from-session/SKILL.md` (retain/revert subject to owner `§A3` sign-off).

## 10. Resume procedure

1. Read this file, then the latest dated entry in [STATUS.md](STATUS.md) and the plan's results section.
2. Check `git status`, compare `.tools\dotnet\dotnet.exe --version` with the pin in [global.json](../global.json), and confirm `node --version` reports v24.16.0.
3. Fastest smoke: `.\build.ps1`, then `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\test.ps1` (or `.\test.ps1` under any PowerShell 7). Under Windows PowerShell 5.1 every application suite and the ledger/inventory checks run, and only the final PS 7 release smoke stops. See the latest dated entry in [STATUS.md](STATUS.md) for current verified check counts across Core, Windows, Extension, UIA E2E, PS 5.1 installer helpers, Native Host smoke, and Brave session checks. Restore with `-r win-x64 --locked-mode` only: a plain `dotnet build` rewrites the lock files and breaks `build.ps1`.
4. Do not delete `%LOCALAPPDATA%\BeamKeep\operations-v1` or `append-operations`. They hold replay protection.
5. Start new work only after the smoke run matches the recorded counts.
