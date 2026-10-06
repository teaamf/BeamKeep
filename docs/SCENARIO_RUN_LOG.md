# BeamKeep scenario run log

Run date: 2026-09-24  
Build under test: repository working tree, version 0.1.0-alpha  
Command: test.ps1  
Result: PASS — 29 Core checks, 61 Windows integration checks, 13 extension tests, and 2 release-promotion assertions.

This is a recorded automated scenario run, not a screen-recorded video or a live Chrome/Edge user session. The tests use synthetic text, temporary NTFS vaults, mock browser APIs and isolated promotion fixtures. No real notes or browsing history were used.

## Core capture and routing scenarios

| Scenario | Result |
|---|---|
| Accept a valid selected-text capture with HTTP(S) source | PASS |
| Reject JavaScript and file URLs | PASS |
| Reject URL user credentials and control characters | PASS |
| Normalize hostname/default port while retaining URL provenance | PASS |
| Route an exact host and an included subdomain | PASS |
| Refuse a suffix-spoof host such as evil-example.com for an example.com rule | PASS |
| Route by frame host when an explicit frame URL is present | PASS |
| Apply first visible rule when rules overlap | PASS |
| Apply a configured chooser selection | PASS |
| Reject a chooser ID that is not configured, including a path-like value | PASS |
| Reject duplicate destinations and invalid rules/configuration | PASS |
| Reject empty and oversized capture text | PASS |
| Use a deterministic UTC timestamp in rendered output | PASS |
| Do not inherit the page route for an opaque frame URL | PASS |

## Markdown and provenance scenarios

| Scenario | Result |
|---|---|
| Escape script-like markup and Markdown syntax in selected text | PASS |
| Quote every selected-text line, including blank lines | PASS |
| Escape source title | PASS |
| Preserve frame provenance when present | PASS |
| Keep captured title, source URL and timestamp in source context | PASS |

## Source identity scenarios

| Scenario | Result |
|---|---|
| Treat hostname case and default HTTPS port consistently | PASS |
| Treat fragment variants as one source identity | PASS |
| Preserve distinct query values and query order | PASS |
| Preserve path case and HTTP versus HTTPS distinction | PASS |
| Produce a versioned path-safe digest | PASS |
| Reject a non-web source for append identity | PASS |

## Configuration, destination and local-write scenarios

| Scenario | Result |
|---|---|
| Authorize a vault and record root file identity | PASS |
| Save/load configuration and retain a prior revision | PASS |
| Refuse oversized settings without replacing the readable configuration | PASS |
| Refuse invalid hostname/rule configuration without replacement | PASS |
| Create one local note and escape stored Markdown | PASS |
| Keep capture body, source URL and absolute vault path out of the native response | PASS |
| Treat replayed create operation as unknown and leave one note | PASS |
| Reject unsupported native protocol and browser-supplied path | PASS |
| Return needs-destination for an unmatched host without writing | PASS |
| Refuse changed root or child-folder identity | PASS |
| Refuse traversal, rooted/drive path, ADS, reserved device name, and trailing-dot folder | PASS |

## Native protocol and privacy scenarios

| Scenario | Result |
|---|---|
| Complete binary-framed handshake and exact response framing | PASS |
| Reject duplicate and unknown top-level JSON members | PASS |
| Reject duplicate and unknown nested capture members | PASS |
| Reject oversized frame before payload allocation | PASS |
| Reject truncated prefix/body without returning a receipt | PASS |
| Reject invalid UTF-8 | PASS |
| Leave destination unchanged after malformed messages | PASS |
| Keep captured-body canary out of configuration state | PASS |

## Experimental append scenarios

These passed in the automated suite but do not approve append for private V1. The current independent review did not cover crashes, power loss, disk failures or cross-process races; see [the production plan](production-plan/PLAN.md).

| Scenario | Result |
|---|---|
| Parse a completed managed capture block | PASS |
| Reject truncated, duplicate, unrelated and altered managed-note content | PASS |
| Create a source note and append a second capture | PASS |
| Preserve complete operations and refuse replay without changing bytes | PASS |
| Refuse a locked note | PASS |
| Refuse to mutate a user-edited managed note while preserving its bytes | PASS |
| Run 12 simultaneous same-process writers; outcomes are confirmed or busy | PASS |
| Match confirmed receipts to complete operations in the resulting file | PASS |
| Refuse a pre-existing hard link and preserve the outside sentinel | PASS |
| Route configured append mode through NativeSession | PASS |
| Group same-source captures while treating fragment variants together | PASS |
| Reject opaque-frame append identity | PASS |

## Extension logic scenarios

These run in a mocked worker harness; they are not proof of actual Chrome/Edge lifecycle or Native Messaging behavior.

| Scenario | Result |
|---|---|
| Lost native connection reports unknown and does not retry | PASS |
| Native timeout ignores a late receipt | PASS |
| Simulated chooser expiry prevents later delivery | PASS |
| Configured chooser ID preserves operation identity; untrusted popup sender is refused | PASS |
| Cancelled chooser cannot later deliver selection | PASS |
| Success feedback does not open/focus popup | PASS |
| Empty destination list gives setup guidance | PASS |
| Popup follows an in-flight write with status-only requests | PASS |
| Response must match request and operation IDs | PASS |
| Chooser accepts only configured IDs | PASS |
| Response rejects unknown fields, oversized labels and duplicate destinations | PASS |
| Capture rejects empty, unsafe-scheme and oversized multibyte text | PASS |
| Host limits and opaque frame provenance are validated | PASS |

The simulated timer-expiry test does not simulate Chrome suspending the MV3 worker; the production plan treats that as unresolved.

## Release-promotion scenarios

| Scenario | Result |
|---|---|
| Failed installer promotion restores the previous matching package/installer pair | PASS |
| Successful promotion publishes and verifies a matching new pair | PASS |

npm emitted a warning that the local user config setting allow-scripts is unknown and may stop working in a future npm major; extension tests still passed.

## Not recorded in this run

- Actual screen video or visual WPF interaction.
- Live Chrome or Edge context-menu/shortcut capture and installed extension ID registration.
- Real browser worker suspension/restart.
- Obsidian open/closed file observation or Obsidian Sync.
- OneDrive Files On-Demand, online-only hydration, or cloud conflict behavior.
- Cross-process append, crash/power-loss append recovery, disk-full behavior.
- Windows clipboard capture, Share Target, Explorer command, global hotkey, or universal selected-text capture; these are not part of the implemented browser-first alpha.

Do not present any unrecorded row as a demonstrated capability. The next screen-recorded demonstration should use a disposable vault and synthetic content after the real Chrome/Edge gates in [PLAN.md](production-plan/PLAN.md) pass.
