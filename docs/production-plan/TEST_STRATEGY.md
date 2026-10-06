# Test strategy

## Existing baseline

The repository currently runs custom PowerShell/.NET integration scripts plus extension Node tests. The latest recorded integrated result is 29 core checks, 61 Windows integration checks and 13 extension tests; package integrity covered 416 payload files; host process smoke checks passed. These results do not cover live Chrome/Edge capture, Obsidian observation, sync, OneDrive, append crashes, accessibility or performance. Preserve known-good harnesses and add coverage where the evidence gap is real.

## Test layers

| Layer | Scope | Suggested mechanism |
|---|---|---|
| Pure unit | URL/host normalization, ordered routes, provenance, Markdown escaping, destination ID, outcome mapping | xUnit v3 after evaluating runner compatibility; FsCheck for properties; no filesystem |
| Protocol contract | Framing, JSON schema, versioning, duplicate/unknown fields, bounds, no stdout noise | .NET tests plus real host redirected binary process tests |
| Adapter contract | Profile validation, capabilities, one CREATE_NEW transaction, safe receipt | Contract suite run against every concrete adapter |
| Windows integration | NTFS permissions, identity, links, race, disk full/failure injection, installer registry ownership | Existing Windows scripts plus Pester for focused PowerShell harnesses |
| Extension logic | Context-menu/command capture, no auto retry, response matching, chooser states | Node test runner/VM tests; TypeScript compile |
| Browser E2E | Stable Chrome and stable Edge, actual extension ID/native host registration, restart and worker suspension | Real browser profiles; Playwright is useful for bundled Chromium but not sole proof |
| WPF UX/accessibility | First run, config save, destination test, route editor, error handling, keyboard/UIA | FlaUI/UIA smoke plus manual screen-reader review |
| Provider compatibility | Obsidian normal vault, Sync, OneDrive states separately | Disposable controlled environments with event/hash records |
| Release | Self-contained package, inventory/hash, installer lifecycle, signature, SBOM, clean profile | Reproducible PowerShell entry points and release checklist |

## Key cases

Unit/contract: route precedence, hostname label boundary, IDN, port, trailing dot, malformed URL, metadata provenance, config migration, UUID, Markdown injection, protocol mismatch, strict UTF-8, unexpected origin.

Filesystem: create-new collision, destination replaced, junction/symlink/hardlink/ADS, parent swap race, long path, permission loss, locked file, full disk, concurrent processes, partial/unknown write, reopen/readback, Obsidian open/closed.

Browser: missing host, wrong ID, unsupported page, no selection, long selection, selection containing controls/HTML, response lost after write, duplicate invocation, worker suspension, browser restart, popup close and expire.

Installer: clean install, upgrade, failure rollback, extension registration, Chrome and Edge installed in either order, browser absent then added, other user unaffected, standard-user privileges, uninstall preserving user data and unrelated registrations.

## Exit criteria

Every test records version and environment. Deterministic suite runs on each change; provider/browsers run on each release candidate or compatibility change. No test treats a timeout after write as safe to retry. Test output itself is scanned for canary strings.

## Tool references

Use official .NET test platform docs [R29], xUnit v3 [R42], FsCheck [R30], Playwright extension constraints [R09], FlaUI/UIA [R38], and Pester [R39]. Pin dependencies and run tests under the same supported .NET/PowerShell versions used for packaging.
