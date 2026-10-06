# Threat model

## Assets

Selected research text and source URL; destination-vault contents; local destination authorization; route rules; future credentials; integrity of notes; operation outcome truth; installed host/extension; update/build artifacts.

## Trust boundaries and attackers

1. A malicious or compromised webpage can supply hostile selected text, title and URL.
2. A user or another same-user process can modify local config or vault paths.
3. Another extension/process can attempt to launch the host or forge requests.
4. A local filesystem attacker can race path components, replace roots, create links/reparse points, or hold locks.
5. Sync software can rename, hydrate, conflict, or partially observe a file.
6. A compromised dependency, extension package, installer, or update channel can alter delivered code.
7. Diagnostics/crash reports can accidentally disclose research content.

Assume Windows user-session compromise is outside the isolation boundary: a process running as the same user may often read the vault/config and invoke the app. Do not imply DPAPI prevents same-user malware.

## Security objectives

- No write outside a current authorized destination.
- No traversal, overwrite, unsafe reparse traversal, or content-controlled path.
- No implicit network egress in V1.
- No capture body/URL/secret in routine diagnostics.
- Correct known, partial and unknown result states.
- Extension origin is exact and installed code cannot arbitrarily change configuration.
- Malformed or oversized input fails before mutation.
- Installer/uninstaller changes only owned files and registry values.

## Controls and tests

| Threat | Controls | Evidence required |
|---|---|---|
| Hostile selection injects Markdown/HTML | Fixed transform, escaping, bounded content, no template execution | Golden/property tests and note inspection |
| Hostile URL routes incorrectly or leaks | Strict HTTP(S), canonical host rules, no URL in diagnostics | Fuzz URL parser; route explainability |
| Forged native host caller | Exact origin allowlist, registry ownership, protocol validation | Wrong-origin real-browser/process test |
| Request changes destination/path | Opaque profile ID only, browser cannot update config | Malformed-message and tamper tests |
| Path traversal/link attack | Handle-based no-follow opens, identity checks, CREATE_NEW, hardlink check | Fuzz plus adversarial swap race; no outside sentinel modification |
| Crash/disk full after mutation | Honest partial/unknown outcomes, no auto retry | Failure injection at every stage |
| Capture leaks in logs | Structured safe event allowlist, no exception/URL/body serialization | Canary text/url scan over logs/crash artifacts |
| Extension worker drops chooser | Popup/explicit persisted transient state, no global timer assumption | Real browser worker suspension/restart scenario |
| Supply-chain compromise | Lockfiles, pinned SDK, signatures, package hash inventory, SBOM, review | Reproducible release evidence |
| Uninstaller damages unrelated settings | Exact registry value ownership and inventoried-file deletion | Current lifecycle smoke plus clean-profile test |

## Residual risk

The current path-based final open needs a TOCTOU experiment and likely a hardened handle-relative create strategy. OneDrive placeholder paths remain unsupported. Append crash recovery and cross-process semantics are unproven. Unsigned alpha and manually loaded extension are private developer artifacts only. No High issue affecting the shipped local-create scenario can remain unresolved at the private release gate.
