---
name: beamkeep-development
description: Build, test, investigate, or review changes in the BeamKeep Windows research-capture repository, including its WPF app, native host, Markdown writer, journal, and browser extension. Use for BeamKeep engineering work, not unrelated Windows projects or research capture.
---

# BeamKeep development

Work from the repository root. Use the requested task and review target as inputs; preserve the user's scope and approvals.

## Establish current state

Read the applicable agent instructions and these project sources:

- [CLAUDE.md](../../../CLAUDE.md): project rules and adopted workflow.
- [Handoff](../../../docs/HANDOFF.md): architecture, trust boundaries, and resume procedure.
- [Engineering status](../../../docs/STATUS.md): latest dated evidence and remaining work.
- [Requirements ledger](../../../docs/REQUIREMENTS_LEDGER.md): requirements and their checks.

Check `git status --short --branch` and the relevant history before acting. The handoff contains historical claims about commits, tools, and unfinished work: verify them against Git, installed tools, and the latest dated evidence. Preserve unrelated work. Resolve the repository from the current checkout, not a hard-coded machine path.

## Toolchain and verification

Read [global.json](../../../global.json) for the SDK pin (currently 10.0.401) and use the bundled `.tools/dotnet/dotnet.exe`. Use PowerShell 7: prefer `.tools/pwsh/pwsh.exe` when present, otherwise use `pwsh` from PATH and verify its major version. A clean checkout does not contain the ignored portable runtime. Run [bootstrap.ps1](../../../bootstrap.ps1) to obtain the pinned SDK before building a clean checkout. Report actual SDK, PowerShell, Node, and npm versions when material. Dependency versions come from the existing lockfiles.

From the repository root, the established commands are:

```powershell
$beamkeepPwsh = if (Test-Path -LiteralPath .\.tools\pwsh\pwsh.exe) { (Resolve-Path .\.tools\pwsh\pwsh.exe).Path } else { 'pwsh' }
& $beamkeepPwsh -NoLogo -NoProfile -File .\build.ps1
& $beamkeepPwsh -NoLogo -NoProfile -File .\test.ps1
```

[build.ps1](../../../build.ps1) builds the host, WPF app, and extension with locked dependencies. [test.ps1](../../../test.ps1) runs core, Windows integration, extension, ledger, and synthetic release-promotion checks. The promotion smoke uses workspace fixtures; it does not qualify or publish a release.

For targeted .NET work, restore with `-r win-x64 --locked-mode`, then build or run with `--no-restore`. Do not use an implicit restore that rewrites lockfiles. Build the extension before relying on bundle-dependent tests.

Run checks appropriate to the change; application or build changes need the established build and full suite. Validate instruction-only changes through their metadata, references, and realistic task routing. Record observed results, not historical test-count thresholds. If the environment blocks a check, diagnose the failure and report its limits; do not weaken an oracle to obtain a pass.

## CI evidence

The [BeamKeep CI workflow](../../../.github/workflows/ci.yml) exposes the check **Windows build and tests** on pull requests targeting main, pushes to main, and manual dispatch. It runs the existing bootstrap, build, and full test scripts with Node 24.16.0 and the hash-verified SDK. It does not package or run an installer, benchmark, or browser qualification.

Logs are `artifacts/ci/bootstrap.log`, `build.log`, and `test.log`, uploaded as a `beamkeep-ci-logs-<run>-<attempt>` artifact for seven days. Record the run URL, source head, evaluated commit (the PR merge candidate when applicable), runner image, and actual result. The hosted `windows-2025` runner supplies Windows Server evidence; retain the project's Windows 11 qualification gaps.

Distinguish **missing** checks (no evidence), **pending** checks (unfinished), **failed** checks, and **successful** checks for the named candidate. Neither an absent check nor a previous commit's green run verifies the current candidate.

For actual GitHub Actions failures, use the installed `gh-fix-ci` guidance when available, or inspect the same run/jobs/logs through the authenticated GitHub connector or CLI. Reuse the user's existing approval for workflow repairs within scope. Report application or acceptance-test defects separately; do not skip or weaken checks to make CI green. Keep non-Actions provider failures scoped to their details URL.

## Review mode

Keep the requested review read-only. Inspect every changed path, surrounding code, callers, and tests before concluding. Do not edit tracked files, commit, post review comments, or delegate the review. Existing checks may create ignored build/test artifacts.

Use the explicit commit or range. For a base-branch review, select its configured upstream when it is ahead of the local branch, otherwise the local ref, and compare from `git merge-base HEAD <comparison-ref>`. If the local ref is unavailable, try its configured upstream explicitly. With no specified target, inspect staged, unstaged, and relevant untracked changes; if the checkout is clean, ask for a review target.

Prioritize concrete regressions in protocol validation, destination containment, outcome classification, journal authentication/replay protection, configuration concurrency, and extension lifecycle behavior. Distinguish introduced defects from pre-existing issues, intentional changes, and documented qualification gaps.

Return every actionable finding in severity order, with a short `[P1]`/`[P2]`/`[P3]` title (or `[P0]` for a universal critical blocker), a precise changed-file location, and the demonstrated failing scenario. If none qualify, say `No findings.` Follow with a brief overall assessment and material test gaps. Report findings without applying fixes unless the user separately scopes implementation. Do not update the status log during a review-only task.

## Development mode

Make the smallest coherent change that fulfills the task. Follow the project's existing architecture and test harness. Use the ledger to select evidence; update its citations when adding or renaming requirement checks.

Preserve the key invariants described in the project sources:

- Confirmed receipts require verified local evidence; unknown deliveries are never automatically resent.
- Captured text, URLs, and titles remain data and stay out of diagnostics, responses, and journals.
- Preserve all replay-protection state, including `operations-v1` and `append-operations`.
- Protocol values, persisted formats, mutex names, and journal semantics need explicit approval for compatibility changes.

Protocol, filesystem, journal, and configuration changes are high consequence under the adopted workflow. First-party checks do not supply independent acceptance: use `READY_FOR_REQUIRED_REVIEW` when the applicable assessment is still outstanding. Passing local tests does not establish release qualification; report only checks actually performed and the scope they support.

Honor the approval boundaries in CLAUDE.md, including installers, host registration, real browser profiles, publishing, signing, and commits. Reuse authorization already supplied for the exact action and target; the skill itself grants none.

When GitHub work is part of the task, use a confirmed connector or authenticated `gh` for the repository resolved from its remote. The optional `gh-address-comments` and `gh-fix-ci` skills support PR work; they are not prerequisites for local development. Setup alone does not authorize replies, PR changes, or CI repairs.

After development or an explicitly requested setup phase, append a dated entry to the existing status log. Identify the candidate and scope, actual checks and results, findings, unchecked work, blockers, and next ready action. Keep review-only output in the conversation. Finish with the concrete changes, evidence, assurance limits, and any remaining user action.
