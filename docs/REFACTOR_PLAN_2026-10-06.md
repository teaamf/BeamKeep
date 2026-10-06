# Refactor and gap-integration plan — 6 October 2026

Workflow: Adaptive Agent Workflow v4.2, using the PRACTICAL_PLAYBOOKS O2 "Refactor or representation change" procedure. Context and contract: [HANDOFF.md](HANDOFF.md).

## Part A — Behavior-preserving refactor

### Invariants frozen before changing structure

1. Native protocol v1 wire shape, status strings, error codes and limits are unchanged.
2. Persisted formats are unchanged: configuration JSON, journal records, the managed note format, reservations and file names.
3. The outcome classification (confirmed, rejected, partial, unknown) for every failure path is unchanged, including the order in which exception types are classified.
4. No test, fixture or threshold is edited to obtain a pass (workflow §10). Test files change only in Part B, and only by adding checks.
5. The extension's user-visible messages are unchanged.

### Oracles

- **O-A1:** the full regression suite (43 core, 146 Windows, 35 extension) passes with an unchanged test source.
- **O-A2:** for refactors that should be purely mechanical (named constants), the compiled method IL of the affected types matches the baseline assembly byte for byte, apart from metadata tokens. Constant fields are inlined by the compiler, so equal IL shows equal behavior. This is checked with a scratch comparer that uses `System.Reflection.Metadata`.
- **O-A3:** self-review of the full diff against the baseline snapshot. This is a first-party check and not independent.

### Items (ordered by risk, lowest first)

| ID | Change | Files | Risk | Oracle |
|---|---|---|---|---|
| A1 | Name the Win32 access, share, disposition, flag, attribute and error constants in `SafeVault` (`GENERIC_READ`, `FILE_FLAG_OPEN_REPARSE_POINT`, `ERROR_FILE_EXISTS`, …) | SafeVault.cs | Low | O-A1, O-A2 |
| A2 | Add one `DeliveryStatus` catalog for the four outcome strings, used by the writer, the journal and the session | Core/Models.cs, SafeVault, OperationJournal, NativeSession, LocalMarkdownAdapter | Low | O-A1, O-A2 |
| A3 | Centralize the duplicated limits (100,000 characters, 2,048 title, 8,192 URL, 256 KiB selection, 2 MiB rendered block, 100/200 ID/label) in Core `Limits` | Core, Windows | Low | O-A1, O-A2 |
| A4 | Extract the duplicated SafeVault exception → outcome mapping into one `Failure(...)` classifier, keeping per-mode codes (`ArgumentException` → UNSAFE_DESTINATION or INVALID_CAPTURE, and `DecoderFallbackException` before `ArgumentException` for existing notes) | SafeVault.cs | Medium | O-A1, O-A3 |
| A5 | Extract the identity string and the "ordinary single-link file" check helpers in SafeVault | SafeVault.cs | Low–Medium | O-A1, O-A3 |
| A6 | Extract the duplicated cross-process named-mutex acquisition (`ConfigurationStore.Save`, `OperationJournal.Begin`) into `NamedLock` | new NamedLock.cs | Medium | O-A1 (cross-process race tests) |
| A7 | Split `NativeSession.Handle` into status, configuration-load and capture-delivery steps, keeping the check order identical | NativeSession.cs | Medium | O-A1, O-A3 |
| A8 | Extension: one exported `STATUSES` list shared by the response validator and session-restore validation | protocol.ts, background.ts | Low | O-A1 (extension) |
| A9 | Remove `csproj` properties that `Directory.Build.props` already sets | Core and Core.Tests csproj | Low | Build |
| A10 | Make PowerShell 7 preconditions explicit (`#Requires -Version 7.0` in PS7-only scripts). `test.ps1` runs every application suite before the PS7-only promotion smoke, so failures appear early and clearly | test.ps1, scripts | Low | Run under 5.1: clear message, no skipped checks |

### Deliberately not changed

These are left alone on purpose (Chesterton's fence and the workflow's limit on speculative work):

- **The two configuration validators** (`RoutingEngine.Resolve` and `ConfigurationStore.Validate`). Re-validating at the routing boundary is defense in depth, so they stay separate.
- **The custom test harness.** It works and contains process-level probes. Migrating to xUnit would be an oracle change.
- **The `obsidian` adapter alias, `.previous` snapshots and the journal ceiling.** These are documented compatibility and safety decisions.
- **UI code.** It was validated by live observation on 5 October, and changing it would invalidate that evidence.

## Part B — Gap integration (from HANDOFF §8)

After Part A, the project was checked again against workflow §1–§13, A1–A8 and P1/P5:

- **Confirmed gaps:** H1–H6.
- **Ruled out by evidence:** documentation link integrity. All 1,605 local Markdown links resolve, so no checker was added (workflow: keep the backlog evidence-driven).
- **Already satisfied by the project:**
  - security boundary: explicit user invocation, origin allowlist, canary assertions on responses, journal and configuration;
  - pinned toolchain: SDK hash and lockfiles;
  - recovery semantics;
  - release-gate independence rules.
- **Folded into existing items:** the oracle-integrity check of changes to test files (§10) needs version history, so it belongs to B6.

| ID | Gap | Integration | Done when |
|---|---|---|---|
| B1 (H5) | No agent instruction file | Add a short `CLAUDE.md`: workflow pointer, project invariants, commands, PS7 note, oracle-integrity rule, resume steps | The file exists and links resolve |
| B2 (H3) | No cross-language contract check | Add a `contracts/native-protocol-v1/` corpus with `limits.json` plus golden valid and invalid responses. C# tests assert that the constants equal `limits.json` and that real `NativeSession` responses match the golden shapes. Extension tests assert that the TS limits equal `limits.json`, that every golden valid response is accepted and that every invalid one is rejected | Both suites consume the corpus and the new checks pass |
| B3 (H4) | No requirement-to-evidence ledger | Add `docs/REQUIREMENTS_LEDGER.md` mapping product invariants I1–I10 and the delivery semantics to the named checks that cover them, with an honest status for each (supported within scope, partial, or not covered). Add `scripts/check-ledger.ps1`, which verifies that every cited check name exists in the test sources | The script passes, and no cited check is missing |
| B4 (H2) | PS7 is not checked | `bootstrap.ps1` reports whether PowerShell 7 is available. A10 adds the `#Requires` declarations | Clear message on 5.1 |
| B5 (H6) | `.gitignore` gaps | Ignore `extension/.npm-cache/` and `tmp/` | `git status` no longer lists them |
| B6 (H1) | No commits | **Requires the owner's decision.** Recommend an initial baseline commit on a branch, then one commit per verified increment | The owner answers |

## Results

### Part A (implemented 6 October 2026)

| Item | Outcome | Evidence |
|---|---|---|
| A1–A3 | Done: new `Core/Limits.cs` (`ProtocolStatus`, `Limits`) and named Win32 constants | **O-A2:** IL identical to baseline for every method (Core 217/217, Windows 262/262). The oracle was challenged by planting `ShareRead = 3`, which flagged exactly the four methods that use it, and was then restored (playbook O4) |
| A4, A5 | Done: `SafeVault.Failure`, `IsOrdinaryFile`, `Identity` | IL changes are limited to `Create`, `Append`, `AppendExisting`, `OpenChain`, `OpenDataFile`, `OpenExistingNote` and the new helpers. The `DecoderFallbackException` → `INVALID_NOTE_ENCODING` precedence is preserved. `Create` keeps its reparse-only check (its handle is always a new file) |
| A6 | Done: `NamedLock`, with mutex names unchanged | Cross-process writer, configuration-guard and journal tests pass. Side effect: `OperationJournal.Begin` now acquires inside its `try`, so a failure while creating the mutex releases the folder guard. Previously that handle leaked until finalization. Callers see the same exceptions |
| A7 | Done: `Handle` → `HandleStatus`, `LoadConfiguration`, `HandleCapture`, `Deliver` | Check order is unchanged. The `replay` flag keeps its value on journal-dispose failure (unreachable today, preserved anyway). `RunAsync` framing is IL-identical |
| A8 | Done: `STATUSES` exported from `protocol.ts` | 35/35 extension tests pass |
| A9 | Done: Core and Core.Tests `csproj` rely on `Directory.Build.props` | Builds with 0 warnings and 0 errors (warnings are errors) |
| A10 | Done: `#Requires -Version 7.0` on `package.ps1`, `verify-package.ps1`, `smoke-release-promotion.ps1`, `smoke-installer.ps1`. `register-dev-host.ps1` made cross-version (UTF-8 without BOM via .NET) so `-Unregister` keeps working on 5.1. `test.ps1` runs the PS7 smoke last | Under PS 5.1 all 224 application checks run, then the run fails explicitly with `ScriptRequiresUnmatchedPSVersion` instead of a mid-run encoding error |

**O-A1:** `build.ps1` passes. 43 core, 146 Windows and 35 extension checks pass, matching the baseline counts. The tool projects (`GuideFixture`, `UiReview`) also build. **Oracle integrity:** compared with the baseline snapshot, no test source or assertion changed. The only change under `tests/` is the A9 `csproj` property trim.

**Not verified:** `smoke-release-promotion.ps1`, packaging and the installer smoke under PowerShell 7 (PS 7 is not installed on this machine); live browser or WPF behavior (no UI or extension behavior changed); independent review.

**Assurance status: READY_FOR_REQUIRED_REVIEW.** A4, A6 and A7 change the structure of high-consequence paths. The evidence here is first-party: tests, IL scope and self-review. Before these are accepted, a fresh-context reviewer should receive the baseline snapshot, this diff and the invariants above, but not this narrative. The riskiest points to check are the `Failure` exception precedence, `NamedLock` release ordering inside `OperationJournal.Begin`'s `finally`, and the unknown/rejected boundary in `NativeSession.Deliver`.

### Part B (implemented 6 October 2026)

| Item | Outcome | Evidence |
|---|---|---|
| B1 | `CLAUDE.md`: entry points, workflow tier, commands, the rules that are easy to break, oracle integrity | All links resolve |
| B2 | `contracts/native-protocol-v1/` (`limits.json`, `responses.json`, README), `tests/BeamKeep.Windows.Tests/Contract.cs` (11 checks) and `extension/test/contract.test.mjs` (5 tests) | All pass. The C# side compares **real** `NativeSession` responses for 7 scenarios against the goldens. Two defects were planted: a golden `evidenceScope` set to `remoteSync` failed both suites, and `maxTitleChars` drifted to 2047 failed both suites. Both files were restored byte for byte |
| B3 | `docs/REQUIREMENTS_LEDGER.md` (32 requirements: 21 Supported, 6 Partial, 5 Open) and `scripts/check-ledger.ps1`, which runs in `test.ps1` on PS 5.1 and 7. Mapping showed that **I1 and I6 had no automated check**, so `extension/test/manifest.test.mjs` now pins the reviewed permission set and forbids host, content-script and external access | The checker resolves all 112 cited checks. Planting a renamed check and an uncited Supported row produced 2 reported problems and a failing exit |
| B4 | `bootstrap.ps1` warns when PowerShell 7 is absent | The warning was observed on this machine |
| B5 | `.gitignore` ignores `tmp/` and `extension/.npm-cache/` | |
| B6 | **Open: needs the owner's decision.** No commit was made | |

**Final verification (6 October 2026, Windows PowerShell 5.1):** `build.ps1` passed with 0 warnings and 0 errors. **43 core, 157 Windows and 42 extension checks pass (242)**, and the requirements ledger check passes. Compared with the baseline, the test changes only add checks (one call line in `Program.cs` plus new files). The full test log contains no capture canary strings. `smoke-release-promotion.ps1` stopped with `ScriptRequiresUnmatchedPSVersion` because PowerShell 7 is not installed, so it was **not run**.

### Follow-up: commits, independent review and PowerShell 7 (6 October 2026)

**Commits** on branch `workflow-handoff-2026-10-06`: `df61b75` (baseline as found), `e872fa5` (Part A), `bc78598` (Part B and these records).

**Independent review of `e872fa5` against `df61b75`.** A fresh-context agent in its own git worktree received the diff, the invariants and the toolchain, but not this plan's narrative. Verdict: **NO_REGRESSION_FOUND**. All 8 invariants were preserved. The reviewer reran the suites on exports of both commits, with identical results: 43, 146 and 35 checks. Findings:

| ID | Finding | Disposition |
|---|---|---|
| F1 | `NamedLock` inside `Begin`'s `try` releases the folder guard if mutex creation throws | An intended improvement, already noted above |
| F2 | Under PS 5.1, `register-dev-host.ps1` now registers instead of failing on `utf8NoBOM`. Under PS 7 its output is byte-identical | Intended (A10 portability) |
| F3 | `test.ps1` runs the promotion smoke last. The reviewer confirmed that an unmet `#Requires` stops the run with exit 1 | Intended |
| F4 | Pre-existing: `docs/audits/append-probe` did not compile at the baseline either | Left as a historical audit artifact |
| F5 | Pre-existing: an unlisted exception type raised after the adapter starts (for example `InvalidOperationException`) ends the host process, so the browser receives a lost connection rather than an `unknown` response | The extension still reports *unknown* with no retry, but this is a robustness gap at the protocol boundary. **Open as its own task** |

Limits: separation was cooperative. The reviewer was the same model family and shared the filesystem, but had a fresh context and a separate worktree. Equivalence under forced exceptions was reasoned from the code; no fault-injection probe was run. **Assurance: ACCEPTED_FOR_STATED_SCOPE**, meaning behavior-preserving refactor with those limits. This is not external security sign-off.

**PowerShell 7.5.11** is installed portably at `.tools\pwsh` (official `PowerShell-7.5.11-win-x64.zip`, SHA-256 matching the release digest, Authenticode `Valid`). Results under it:
- `test.ps1` **passes completely**: 43, 157 and 42 checks, the ledger check, and **2/2 release-promotion assertions**.
- `verify-release.ps1 -SelfTest`: 30/30 pass.
- `verify-release.ps1 -Stage alpha -NoReport` against the 5 October artifacts: alpha passes.

**Not done:** `package.ps1` for the refactored source was refused by the session's permission policy and has not been run. The 5 October candidate is archived with its hash rechecked (`fb6d5eed…5fb6`) under `artifacts/ui-review-2026-10-05/candidate/`, together with the 416-file package and its gate report.
