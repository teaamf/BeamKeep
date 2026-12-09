---
name: beamkeep-development
description: Build, test, investigate, or review changes in the BeamKeep Windows research-capture repository, including its WPF app, native host, Markdown writer, journal, and browser extension. Use for BeamKeep engineering work, not unrelated Windows projects or research capture.
---

# BeamKeep development

Work from the repository root, preserving user scope and approvals.

## Establish current state

Read [CLAUDE.md](../../../CLAUDE.md), [Handoff](../../../docs/HANDOFF.md), [Engineering status](../../../docs/STATUS.md), and [Requirements ledger](../../../docs/REQUIREMENTS_LEDGER.md). Check `git status --short --branch` and history before acting; verify historical claims in `HANDOFF.md` against Git, installed tools, and the latest dated `STATUS.md` entry. Resolve paths from the current checkout, never a hard-coded machine path.

Note for worktrees and `/swarm` (`share`/`branch` clones): `.tools/`, `.cache/`, `artifacts/`, and `extension/node_modules/` are gitignored and absent in fresh clones. `.\bootstrap.ps1` installs only `.tools\dotnet\` (SDK pinned in `global.json`) and `.\build.ps1` populates `extension\node_modules\`; neither installs `.tools\pwsh\`, `.tools\nsis\`, or `.tools\chrome\` (use system `pwsh` 7.5+ or copy `.tools\pwsh\` from the main checkout; `build.ps1` and application suites in `test.ps1` also run on Windows PowerShell 5.1).

## Toolchain and verification

Use the pinned SDK in [global.json](../../../global.json) via `.tools/dotnet/dotnet.exe`, PowerShell 7 via `.tools/pwsh/pwsh.exe`, and `Node.js v24.16.0` (required by `package.ps1`). Report actual tool versions when material.

```powershell
& .\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\build.ps1
& .\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\test.ps1
```

[build.ps1](../../../build.ps1) builds the host, WPF app, and extension with locked dependencies. [test.ps1](../../../test.ps1) runs core, Windows integration, extension, ledger (`check-ledger.ps1`), error inventory (`check-error-inventory.ps1`), and synthetic release-promotion smoke (which does not qualify or publish a release).

For targeted .NET work, restore with `-r win-x64 --locked-mode`, then build or run with `--no-restore` (never rewrite lockfiles implicitly). Build the extension before bundle-dependent tests. Targeted checks as applicable:

- UIA accessibility & behavioral E2E:
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\check-uia-names.ps1 -Mode configured` and `-Mode empty` (requires PS 7; writes `artifacts\production\uia-audit.json`)
  - `.\.tools\dotnet\dotnet.exe restore .\tests\BeamKeep.E2E.UiaTests\BeamKeep.E2E.UiaTests.csproj -r win-x64 --locked-mode --nologo` then `.\.tools\dotnet\dotnet.exe run --project .\tests\BeamKeep.E2E.UiaTests\BeamKeep.E2E.UiaTests.csproj -r win-x64 --no-restore`
- Host, installer helpers, browser, release schema:
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\smoke-native-host.ps1` (stages automatically if `-PackageDirectory` is omitted; pass `-IncludeProtocolE2E` when supplying `-PackageDirectory` or only 3 process checks run instead of 11)
  - `.\scripts\test-installer-helpers.ps1` (internally invokes Windows PowerShell 5.1)
  - `node .\scripts\smoke-browser-session.mjs` (disposable `.cache/browser-session-*` profile only)
  - `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-release.ps1 -SelfTest` (requires PowerShell 7.5)
- Packaging (when authorized): re-run `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\package.ps1` (PS 7 + Node `v24.16.0`) before relying on `artifacts\package\BeamKeep\` or approval-gated `.\register-dev-host.ps1`.

Record observed results and limits; never weaken an oracle to obtain a pass.

## Review mode

When acting as the assigned reviewer, keep the review read-only and do not edit tracked files, commit, post review comments, or delegate your review (ignored build/test artifacts from checks are acceptable).

Use the explicit commit/range, or compare from `git merge-base HEAD <comparison-ref>` (preferring configured upstream when ahead of the local branch); with no target, inspect staged, unstaged, and relevant untracked changes. Prioritize regressions in protocol validation, destination containment, outcome classification, journal authentication/replay protection, configuration concurrency, and extension lifecycle.

Report findings in severity order (`[P0]`/`[P1]`/`[P2]`/`[P3]`) with changed-file locations and failing scenarios (or `No findings.`), plus overall assessment and test gaps. Do not update `docs/STATUS.md` during a review-only task.

## Development mode

Make the smallest coherent change within the existing architecture and test harness. In the same increment:
- Update [docs/REQUIREMENTS_LEDGER.md](../../../docs/REQUIREMENTS_LEDGER.md) when adding/renaming checks (`check-ledger.ps1`).
- Update [docs/production-plan/ERROR_CODE_INVENTORY.md](../../../docs/production-plan/ERROR_CODE_INVENTORY.md) when adding/renaming/removing error or reason codes (`check-error-inventory.ps1`).
- Sync [README.md](../../../README.md), [docs/USER_GUIDE.md](../../../docs/USER_GUIDE.md), [docs/PACKAGING.md](../../../docs/PACKAGING.md), and [docs/THIRD_PARTY_NOTICES.md](../../../docs/THIRD_PARTY_NOTICES.md) when UI pages, user flows, or dependencies change (leave the historical `749b71a` draft in `docs/production/THIRD_PARTY_NOTICES.md` untouched until `package.ps1` + `scripts/write-sbom.ps1` regenerate a candidate SBOM).

Implementation traps & invariants:
- Never write real user settings from a sandboxed/MSIX process (`docs/USER_GUIDE.md:116`: Windows redirects `%LOCALAPPDATA%` privately, invisible to the host).
- Use `CultureInfo.InvariantCulture` for machine-parsed JSON numbers, release exclusive file locks before hashing files, and wrap `JsonException` cleanly at store boundaries.
- Confirmed receipts require verified local evidence; unknown deliveries are never auto-resent.
- Captured text, URLs, and titles remain data and stay out of diagnostics, responses, and journals.
- Preserve replay-protection state (`operations-v1` and `append-operations`), and require explicit approval before changing protocol v1 values, persisted formats, mutex names, or journal semantics.

Protocol, filesystem, journal, and configuration changes are **high consequence**: first-party checks finish as `READY_FOR_REQUIRED_REVIEW`, not accepted; passing local tests is not release qualification. Honor all `CLAUDE.md` approval boundaries (`.\register-dev-host.ps1`, installers, real browser profiles, publishing, signing, commits). Optional PR skills (`gh-address-comments`, `gh-fix-ci`) apply only to explicitly requested GitHub PR work.

Under `/teamwork` or `/swarm`, serialize `docs/STATUS.md` updates, `package.ps1`, `check-uia-names.ps1` (`artifacts\production\uia-audit.json`), and shared `%LOCALAPPDATA%\BeamKeep` or HKCU actions through the single coordinator/integrator after final verification. Finish with candidate/scope, actual checks/results, findings, unchecked work, blockers, and next ready action.
