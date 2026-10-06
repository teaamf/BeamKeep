# Browser architecture

## Scope and permissions

Chrome and Edge stable are independent launch targets. The current [manifest](../../extension/manifest.json) and [capture worker](../../extension/src/background.ts) request contextMenus, nativeMessaging, activeTab, scripting, storage, and alarms. Session storage holds one short-lived choice across worker suspension; an alarm wakes expiry cleanup. The production extension must demonstrate the need for each: contextMenus for explicit right-click; nativeMessaging for host connection; activeTab and scripting only if the shortcut's one-time selection read requires them. No broad host permissions, browsing-history permission, persistent content script, or continuous DOM observation. [R01-R08]

Context-menu action captures the selected-text field and documented page/frame URL and tab title fields associated with that click. Shortcut action uses the browser's command API and, only after invocation, a one-shot script in the active tab if the browser does not provide selection data. Restricted internal pages, PDFs and browser-owned surfaces may be unavailable; the UX must state that limitation.

Selection, title and URL are untrusted data. Page URL may be selected for deterministic host routing but must be canonicalized and constrained to HTTP(S). Extension does not infer publisher identity from page-controlled title or DOM metadata. Preserve the original observed URL as provenance if enabled; routing uses a normalized hostname and stores no query in diagnostic events.

## MV3 lifecycle and chooser recovery

The 2026-10-02 rebuild replaces the worker-global-only chooser with trusted-context session memory, an absolute deadline, an expiry alarm, and an in-flight UNKNOWN marker. The popup polls status without replaying delivery and preserves unchanged buttons. See [implementation review and exact retention policy](../REVIEW_REBUILD_2026-10-02.md). The defect and design discussion below describe the earlier implementation and the rationale for this repair.

The current extension keeps chooser state in service-worker globals and schedules an in-memory two-minute timer after the native connection has closed. MV3 workers can be terminated while idle and timers do not survive termination. Therefore current expiry logic is not a dependable two-minute user-visible promise, and the user's captured text can disappear with no explanation. This is a concrete fix-before-release issue, despite the existing unit tests for timer expiry. [R06]

Preferred design: on NEEDS_DESTINATION, open or update a popup that shows a short-lived pending capture and destination list while the native host is called only after user selection. If browser UX prevents reliable popup activation, a short-lived extension-local record is a fallback only after privacy review; it must be encrypted or minimize retained fields, expire on wall clock, be cleared after result/cancel, and never sync. A worker global alone is unacceptable. Explicitly test browser restart, worker stop, popup close, duplicate invocation, timeout, and expired chooser. Reopening the popup must show whether capture is expired; never silently re-deliver.

## Native bridge ownership

Each explicit action creates an operation UUID. The extension opens the host, sends one request, validates response version and request UUID, then closes. Use bounded request/response sizes and strict UTF-8. If the pipe closes after a capture was sent, present UNKNOWN and require the user to inspect the target or consciously make a new capture; never auto-resend. The extension has no destination filesystem path and no credential.

## Browser feedback

Use badge and accessible title for brief confirmed/error state; popup supplies full actionable reason and setup guidance. Do not steal focus from the page on success. Distinguish “Saved locally” from “Not synchronized by BeamKeep.” Do not claim cloud upload.

## Testing

Automated worker tests remain useful for payload validation, no-retry, origin behavior and status transitions. Playwright persistent Chromium tests can exercise extension logic, but it is not enough to prove Chrome/Edge integration. Current stable browsers must be tested with the exact extension ID, installer-generated host registration, actual restart/suspension, and both context menu and command. [R09]
