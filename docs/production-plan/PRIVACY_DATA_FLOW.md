# Privacy and data flow

## V1 data flow

~~~text
Web page selection/title/URL
    → extension memory after explicit invocation
    → Native Messaging request in process pipe
    → short-lived host memory
    → fixed Markdown transform
    → user-authorized local vault
    → sanitized status in extension UI
~~~

No BeamKeep network service, telemetry, browsing history, account, cloud queue, or clipboard listener exists in V1. The persistent copy in the vault is the user's intentional destination data. The full source URL may include query parameters or identifiers; decide whether to preserve it and explain that choice during setup.

## Retention

The 2026-10-02 repair uses trusted-context chrome.storage.session for one pending chooser. It survives worker loss but is cleared on browser restart/extension reload. Choice eligibility is limited to two minutes by wall clock, with an alarm and active-popup status polling for cleanup. The in-flight marker contains no capture text and never causes automatic delivery. See [exact retained fields, cleanup timing and limitations](../REVIEW_REBUILD_2026-10-02.md#capture-data-retention). Session storage is memory only, not local/sync disk storage.

Host buffers are bounded and cleared where practical; this is best-effort lifecycle hygiene, not a forensic guarantee against OS paging, crash dumps or same-user inspection. No capture content goes into normal logs, WPF diagnostics, native host errors, installer telemetry, or crash upload. No automatic crash upload in the private alpha.

## Diagnostics

Allowlist fields: event code, operation UUID, app/extension version, stage, destination adapter ID, sanitized destination label if useful, duration bucket, result state, stable error enum. Exclude text, full URL, query, title, rendered note, raw JSON, file path, token, exception message, and environment values. Local diagnostic export previews the exact file and is user initiated.

## Future network adapters

Every adapter documents endpoints, data fields, account scopes, OAuth redirect, token storage, retries, and remote receipt. User consent is per provider and destination. Browser extension never receives API tokens. Use external system browser plus PKCE for OAuth native apps, least scopes and current OAuth BCP. [R27,R28]

## Privacy verification

Use unique canary strings in selected text and URL query. Run successful, rejected, timeout, malformed, crash-injection and installer cases; search all produced diagnostic files, test output and generated artifacts. The privacy test fails if a canary appears outside the intended vault note or explicitly previewed export. Tests must avoid collecting real browsing data.
