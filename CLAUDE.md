# BeamKeep — agent instructions

Windows research capture: Chrome/Edge MV3 extension → Native Messaging host → routed local Markdown notes, with a WPF settings app. This is an unsigned private alpha.

**Start here:** [docs/HANDOFF.md](docs/HANDOFF.md) (objective, architecture, contract, resume steps), then the latest dated entry in [docs/STATUS.md](docs/STATUS.md).

**Workflow:** Adaptive Agent Workflow v4.3, Tier 1 modular (`WORKFLOW.md`, `AGENT_INTERACTION.md`, `PROJECT_TEMPLATE.md` when a local AgentWorkflow v4.3 copy is present; otherwise follow these rules + [.agents/skills/beamkeep-development/SKILL.md](.agents/skills/beamkeep-development/SKILL.md)), loading `PROFILES.md`/UI/playbook/improvement modules on demand. Protocol, filesystem, journal and configuration code is **high consequence**: first-party checks finish as READY_FOR_REQUIRED_REVIEW, not accepted.

## Commands

```powershell
.\bootstrap.ps1   # pinned .NET SDK from global.json into .tools
.\build.ps1       # host, WPF app, extension (npm ci + esbuild)
.\test.ps1        # core, Windows integration, extension, ledger, error inventory, then release-promotion smoke
```

For UI, host, browser, or installer changes, also run as applicable: `scripts/check-uia-names.ps1`, `tests/BeamKeep.E2E.UiaTests`, `scripts/smoke-native-host.ps1`, `scripts/test-installer-helpers.ps1` (PS 5.1), `node scripts/smoke-browser-session.mjs`, and `scripts/verify-release.ps1 -SelfTest`.

Packaging, release verification and the final step of `test.ps1` require **PowerShell 7**. Under Windows PowerShell 5.1 every application suite still runs, then the run stops with an explicit version error.

## Rules that are easy to break

- Never retry or resend a capture whose outcome is unknown. Never report "saved" for anything except verified local evidence.
- Captured text, URLs and titles are data. They must never become paths, configuration or markup. Keep them out of every diagnostic, response and journal record.
- Do not change protocol v1 wire values, persisted formats, mutex names or journal semantics without explicit approval. [contracts/native-protocol-v1](contracts/native-protocol-v1/README.md) is shared by both test suites, so a change there is a protocol change.
- **Oracle integrity:** never delete, weaken, skip or re-baseline a check to get a pass. If a check looks wrong, report it as a separate finding.
- When adding or renaming a check that covers a requirement, update [docs/REQUIREMENTS_LEDGER.md](docs/REQUIREMENTS_LEDGER.md) (`scripts/check-ledger.ps1`). When adding, renaming, or removing error/reason codes, update [docs/production-plan/ERROR_CODE_INVENTORY.md](docs/production-plan/ERROR_CODE_INVENTORY.md) (`scripts/check-error-inventory.ps1`).
- Never delete `%LOCALAPPDATA%\BeamKeep\operations-v1` or `append-operations`: they hold replay protection.
- Ask before running the installer, registering native hosts, changing real browser profiles, publishing, signing or committing.
- Record each session as a dated entry in `docs/STATUS.md` that separates checked, unchecked and not-run work.
