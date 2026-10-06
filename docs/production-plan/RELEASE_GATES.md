# Release gates

## Private test readiness

Required evidence:

- Product contract and protocol/config schema versioned; known current-version matrix published.
- Chrome and Edge stable context-menu and command flows proven using actual extension IDs and installed host registration.
- Chooser survives worker suspension or V1 disables chooser and gives a deterministic safe route.
- Local Obsidian create tested in disposable vault, app open/closed; safe file observation and uniqueness demonstrated.
- No write outside authorized vault in adversarial path/reparse/hardlink and race tests.
- No unresolved Critical/High finding affecting a promoted path; hold that path without freezing unrelated implementation work.
- Privacy canaries do not appear in logs/test diagnostics; no V1 network egress.
- Known/partial/unknown delivery states and no automatic retry are tested.
- WPF setup and core recovery are keyboard accessible; screen-reader labels and major contrast/DPI issues reviewed.
- Standard-user installation/uninstallation passes on clean profile, preserves vault/settings and unrelated registry state.
- Package hash inventory, third-party notices, dependency checks and CycloneDX SBOM generated.
- Product comparison against Obsidian Web Clipper recorded; testers understand the differentiator and limitations.
- Help clearly states Sync/OneDrive compatibility status.

## Compatibility claims

Obsidian Sync compatibility requires its separate compatibility plan to pass. OneDrive compatibility requires each advertised Files On-Demand state to pass separately. Do not gate local NTFS create-only testing on claiming those providers; do block any broad “works with OneDrive/Sync” marketing or support claim until evidence passes.

## Public release readiness

Private readiness is not public release. Public requires selected trusted distribution channel, code/installer signing, extension store publication, published extension IDs, SmartScreen/reputation messaging, privacy/support/legal text review, update/rollback strategy, external security review, SBOM and notices, and support/incident process. Current artifact reports NotSigned and 0.1.0-alpha; it fails public release gate.

## Stop-ship rules

Any demonstrated write outside authorization, captured text/secret in diagnostics, automatic resend after unknown, wildcard Native Messaging origin, nonstandard-user privilege requirement, destructive sync conflict, unresolved Critical/High vulnerability, installer ownership violation, missing required origin/browser test, or falsely reported remote success stops release.
