# Filesystem and protocol hardening — 6 October 2026 (second session)

Adaptive Agent Workflow v4.2, modular tier, profile P1. This session followed the first one: [HANDOFF.md](HANDOFF.md) and [REFACTOR_PLAN_2026-10-06.md](REFACTOR_PLAN_2026-10-06.md). It started from committed HEAD `94e0745` in the worktree `.claude/worktrees/inspiring-moore-3f386b` (branch `claude/inspiring-moore-3f386b`). Everything here touches high-consequence code (SafeVault, NativeSession, the journal's file opening). First-party checks therefore finish as **READY_FOR_REQUIRED_REVIEW**. A same-model, fresh-context reviewer has looked at the work, and that is recorded below. It is not external sign-off.

## 1. Understanding carried forward

The objective, philosophy, end uses, architecture and trust boundaries are in [HANDOFF.md](HANDOFF.md) §1–4 and are unchanged. Four principles drove this session:

- **Honest outcomes.** After a journal intent may be durable, every failure is `unknown`, never a known rejection, and is never retried.
- **Fail closed at the filesystem boundary.** Writes land only in the identity-pinned folder. Paths are never reinterpreted.
- **Captured content is data.** No change lets the browser influence a path.
- **Oracle integrity.** Each fix is preceded by a check that fails at the old behavior.

## 2. Gap search

| ID | Gap | Source | Evidence that it is real | Decision |
|---|---|---|---|---|
| G1 | Notes in folders whose path reaches MAX_PATH fail with `DESTINATION_UNAVAILABLE` | Test failure in deep worktrees | Host, App and test executables lack `longPathAware`. The same build passes under `dotnet.exe`, which has it. The new check fails at HEAD | Fix |
| G2 | An unlisted exception after delivery starts ends the host (review finding F5) | First-session review | Injected `InvalidOperationException` escapes `NativeSession.Handle` | Fix |
| G3 | **A folder replaced by a junction after `OpenChain` redirects the write outside the vault** (pre-existing) | Independent review of G1 | A deterministic swap at the end of `OpenChain` put `capture-*.md` and `source-v1-*.md` into the outside folder | Fix |
| G4 | The `\\?\` prefix would open a literal non-canonical data directory (for example `state.`) that the guard never checked | Independent review of G1 | The new check fails without the canonical guard | Fix |
| G5 | Invariant I6 (no egress) cites only the manifest | Ledger row I6 Partial | No check of source, bundle or native references | Add static checks |
| G6 | Ledger F1 parent-swap campaign missing | Ledger row F1 Partial | No campaign existed | Add local campaign |
| — | Journal compaction (K17), stable browsers, Obsidian editor, installer lifecycle, signing, providers | [PRIVATE_BETA_CANDIDATE](production/PRIVATE_BETA_CANDIDATE.md) | — | Out of scope: needs a persisted-format decision, real environments, or owner approval |

## 3. Plan and implementation

Each item: characterization check first, observe failure, minimal fix, full suite.

1. **G1 — `SafeVault.CreateFile` wrapper.** Requires a canonical `X:\` path (no `/`, and `Path.GetFullPath(p) == p`, which also closes G4), then adds `\\?\`. Persisted `RootPath`, identities and error codes are unchanged. Test fixture `CreateHardLinkW` got the same prefix (setup only). Checks: `folder beyond MAX_PATH authorizes`, `new note beyond MAX_PATH confirmed with exact bytes`, `managed source note beyond MAX_PATH confirmed`, `existing note beyond MAX_PATH appended`, `journal never writes through a non-canonical data directory`.
2. **G2 — `NativeSession.Deliver`.** Any adapter exception becomes `unknown/DELIVERY_INTERRUPTED` and is journaled. An unlisted journal exception becomes `unknown/JOURNAL_UNAVAILABLE`. The listed IO, crypto and `BeamKeepException` clauses still run first, so known rejections such as `JOURNAL_FULL` or `JOURNAL_BUSY` are unchanged. Both error codes already existed, so there is no wire change. Test seam: an internal constructor taking the delivery function (`InternalsVisibleTo BeamKeep.Windows.Tests`). Checks: `unexpected adapter exception reports unknown instead of ending the host`, `… is journaled as unknown`, `… is never retried`, `native session answers an unexpected adapter exception with a framed unknown response`.
3. **G3 — handle-relative note opens.** New `SafeVault.OpenChild` calls `NtCreateFile` with `RootDirectory` set to the pinned destination handle, `FILE_OPEN_REPARSE_POINT`, `FILE_NON_DIRECTORY_FILE` and synchronous I/O. Create, Append, AppendExisting and AuthorizeExisting use it. A folder that moves after pinning still receives the write under its authorized identity, and a junction placed at the old name is never traversed. Test seam: `SafeVault.BeforeChildOpen` (internal, invoked once the chain is pinned). Checks: `folder swapped for a junction after pinning never redirects a write outside`, `write after a pinned-folder swap lands only in the authorized folder`, `every write mode follows the pinned folder identity after a swap`. Semantics: a folder moved in that window still receives the confirmed note at its new location.
4. **G5 — egress checks.** `extension/test/egress.test.mjs` covers network or cross-extension APIs in the source and bundle, remote URLs, and the single native host name. The Windows check `native assemblies reference no network client (…)` covers the Core and Windows assemblies.
5. **G6 — namespace-replacement campaign.** A writer loops `Create` while the authorized folder is moved and replaced by a junction or a new folder. It runs until there have been at least 3 swaps of each kind, within a 30 s budget. Checks: nothing outside, the confirmed set equals the files present, and only confirmed or rejected outcomes.

## Results

| Check | Result |
|---|---|
| Core | 43 pass |
| Windows integration (apphost, deep worktree path) | **174 pass**: 157 before, plus 17 new; 3 of 3 consecutive runs, about 5 s each |
| Extension (`npm test`) | **45 pass**: 42 before, plus 3 new |
| `scripts/check-ledger.ps1` | Pass, 33 requirements, 132 cited checks |
| `smoke-release-promotion.ps1` (PowerShell 7.5.11) | 2/2 pass |
| Host and WPF app Debug builds | 0 warnings, 0 errors |
| Failure-first evidence | G1, G2, G3 and G4 checks each failed before their fix |

**Independent review (fresh-context subagent, same model family).** First pass: no regression in the protocol, filesystem or journal semantics. It made six findings:

- Lock files were rewritten by a restore without `-r`. Reverted.
- Non-canonical data directory (G4). Fixed.
- The campaign oracle was flaky. Now driven by a time budget.
- Pre-existing junction TOCTOU (G3). Fixed.
- The native network check is limited to the Core and Windows assemblies. Accepted; I6 stays Partial.
- STATUS wording. Corrected.

The second-pass review of G3 is recorded in STATUS.

**Not run or not claimed:**
- a machine with `LongPathsEnabled=0`
- packaging, the installer and release gates (owner approval required)
- stable Chrome or Edge
- the settings app at long paths
- runtime network-egress observation
- physical fault injection

Journal and reservation files are still opened by path inside `%LOCALAPPDATA%\BeamKeep`, which is outside the same-user threat model stated in the host. Nothing is committed: commits need the owner's approval.
