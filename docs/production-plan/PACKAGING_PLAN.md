# Packaging, installation, and update plan

## Current private path

Retain NSIS per-user installation for the browser + local vault feature set. The current installer requests standard-user execution, targets the current user's LocalAppData Programs location, owns only current-user Chrome/Edge Native Messaging values, and has guarded setup/upgrade/uninstall plus package/installer pair promotion tests. Current alpha is unsigned and manually loads the unpacked extension; it is not suitable for public distribution. See [PACKAGING.md](../PACKAGING.md).

## Installer choices

| Option | Benefit | Cost / fit |
|---|---|---|
| NSIS per-user EXE | Existing lifecycle protection and no elevation; simple private alpha | No package identity; manual extension onboarding; public signing/store UX unresolved |
| MSI/WiX | Familiar enterprise deployment and repair | More machine/admin and registry policy surface; not required for private per-user alpha |
| MSIX | Package identity, clean package lifecycle and Windows integrations | Changes deployment/update/runtime assumptions and needs package signing/distribution |
| Sparse package identity | Can retain existing executable location while adding selected identity-dependent extensions | Added registration, signing and servicing complexity; use only when Share Target or packaged Shell extension is actually selected |

Package identity is not needed for browser Native Messaging. It becomes relevant for Windows Share Target receiving and modern File Explorer context-menu integration. Keep those future features out of the first installer. [R17-R20]

## Release packaging obligations

- Pin SDK, Node, npm lock, NSIS and packaging helper versions.
- Clean build/publish from source with warnings-as-errors and deterministic properties.
- Inventory all packaged files and verify hashes after promotion.
- Register only exact browser origins; clean up only values the installer owns.
- Test first install, upgrade, rollback, uninstall refusal/retry, settings and vault preservation, and browser missing/installed later.
- Generate SBOM for app and extension dependencies; keep third-party notices and license inventory.
- Sign shipped installer and executable using a selected provider before public distribution; validate Authenticode chain/time-stamp and reputation expectations.
- Keep a version manifest listing app, protocol, config schema, extension and adapter contract compatibility.

## Updates

Automatic update is not V1. Support explicit installers that preserve user configuration, refuse unsafe downgrade/schema transitions, and keep rollback path until verification passes. Future update channel must authenticate metadata and packages, prevent downgrade/replay, and publish signed artifact hashes and SBOM. Do not invent CI, certificate, store, or cloud accounts.

## Clean-user gate

Run as standard user on a clean supported Windows profile, with Chrome only, Edge only, both, neither, and browser installed after BeamKeep. Verify no unexpected registry hive changes and uninstall preserves user vault/settings. This is the required experiment in PLAN.md.
