# Code review and rebuild — 2026-10-02

## Project understanding

BeamKeep is an installed Windows research tool with settings and ordered routing rules. The browser extension captures only on explicit user action. The first destination writes Markdown into a local folder, including an Obsidian vault; the product is not limited to Obsidian. Remote destinations and sync-provider confirmation remain future work. A confirmed local note is not evidence that Obsidian Sync or OneDrive uploaded it.

Reviewed the product contract, current implementation, tests, packaging flow, and prior audit/status records. This is a repair cycle, not an independent security audit or production certification.

## Repairs

| Finding | Change | Regression evidence |
| --- | --- | --- |
| MV3 worker globals lose a pending choice when the worker stops; its timer cannot enforce expiry while suspended. | Use trusted-context browser session storage, wall-clock expiry, and an expiry alarm. Recover a chooser without delivering it; recover an in-flight write as UNKNOWN without replay. | Worker restart, original operation/deadline, expired wake, interrupted write, malformed storage, cancellation, storage failure, duplicate clicks. |
| An already-open popup shows stale choices after expiry, cancellation elsewhere, or a connection check. | Refresh status while choosing/saving/checking. Keep unchanged buttons and focus intact; disable controls during a connection check. | Popup expiry, button identity preservation, status-only polling, checking-to-ready. |
| Multiple settings windows can replace each other's saved changes. | Serialize saves with a named Windows mutex; desktop commits compare the revision it read. Stale commits preserve current bytes and offer Reload saved settings. | Two competing writers, unchanged bytes on conflict, reload-and-save, refusal after settings removal. These tests exercise separate store instances within one process; cross-process mutex behavior has not been separately stress-tested. |
| A valid 100-destination configuration with Unicode labels/IDs can exceed the host's former 64 KiB response cap. | Raise the application response quota to 256 KiB while keeping the 512 KiB request quota. All current bounded summary fields fit. | Binary-framed maximum-length Unicode chooser, all 100 destinations, exact length and bounded response. |
| The domain defaults to Obsidian and native protocol code directly implements filesystem delivery. | Default new profiles to markdown; keep obsidian as a backward-compatible alias. Move rendering, source grouping and SafeVault calls into LocalMarkdownAdapter. No dynamic plugins or remote adapters added. | Real Markdown delivery plus existing legacy Obsidian append tests and unsupported-adapter refusal. |

## Capture data retention

Only one pending capture is retained in chrome.storage.session, which Chrome documents as memory storage, not disk or browser sync. It contains the validated operation ID, selected text, page/frame URL, title, capture time, destination IDs/labels, status and absolute expiry. Content scripts cannot access it. No destination filesystem path enters the browser.

The pending payload is removed before a chosen delivery, on cancellation, on expiry cleanup, and after terminal results. In-flight recovery stores only status, not captured text. The choice becomes unusable after two minutes even if a browser alarm runs late; physical memory cleanup occurs when the alarm/worker runs or the browser clears its session. Reloading/updating/disabling the extension or restarting the browser clears session data. This is not an encrypted disk queue or a guarantee of forensic memory erasure.

The storage and alarms permissions serve this narrow recovery/expiry flow. No local or sync storage is used. Storage failure blocks new delivery rather than permitting an untracked automatic retry.

Sources: [Chrome storage/session](https://developer.chrome.com/docs/extensions/reference/api/storage), [service-worker lifecycle](https://developer.chrome.com/docs/extensions/develop/concepts/service-workers/lifecycle), [native messaging limits](https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging).

## Validation

Initial repaired suite passed 29 core checks, 69 Windows integration checks, 23 extension tests and both release-promotion assertions. Final build/package verification results are recorded in STATUS.md after completion.

scripts/smoke-browser-session.mjs tests actual Chrome extension API behavior using a dedicated profile and synthetic seeded session state. It does not configure native messaging or write user notes. It intentionally distinguishes browser suspension evidence from real native-host delivery.

## Remaining limits

Append remains experimental: crash, disk-full, cross-process note writers, user edits and sync coexistence need further validation. Edge stable, live Obsidian behavior, Obsidian Sync, OneDrive, universal outside-browser capture, accessibility and performance remain open. Installer/signing/store distribution remain release work. The review did not add a global Windows shortcut or universal right-click integration, and does not claim all requested product scenarios are implemented.

Final validation: build.ps1 and test.ps1 passed (29 core + 69 Windows + 23 extension tests, plus two promotion assertions); builds had zero warnings/errors. Optional real-browser session smoke failed before assertions: sandboxed Chrome GPU process exit -1073741790 and browser exit 3221225477. Kept browser sandbox enabled; session restart coverage remains simulated.

Package validation: rebuilt matching local package/installer, verified 416 payload checksums, and passed the three packaged native-host startup/protocol smokes. Installer remains unsigned. Installer lifecycle was not rerun because installer source was unchanged. Restart the desktop app and reload the unpacked extension to use the rebuild.
