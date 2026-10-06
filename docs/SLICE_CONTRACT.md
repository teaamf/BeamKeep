# Native protocol v1 — integrated alpha, 3 October 2026

UTF-8 JSON uses a 32-bit little-endian length prefix. Requests are bounded at 524,288 bytes; responses at 262,144 bytes, covering all 100 valid Unicode destination labels. JSON is case-sensitive camelCase, depth limited to 16, and rejects unknown or duplicate fields. Stdout contains protocol frames only.

| Operation | Additional fields | Behavior |
|---|---|---|
| `handshake` | None | Compatible host returns `ready`; does not test writing. |
| `destinations` | None | Authorized opaque IDs and labels, never paths. |
| `capture` | `capture`, optional `destinationId` | Validates, routes and delivers to an authorized local destination. |
| `status` | Nonempty `operationId` only | Reads historical evidence; never delivers or creates a key; independent of current settings. |

Each request has `protocolVersion: 1`, a nonempty UUID `requestId`, and `operation`. Nullable unused fields may be omitted or null. Handshake/destinations reject supplied capture, destination or operation IDs. Capture rejects a separate operation ID. Status rejects a capture or destination ID.

Capture fields remain `operationId`, `text`, `pageUrl`, nullable `frameUrl`, `title`, and `capturedAt`. Limits: 100,000 UTF-16 text units and 262,144 UTF-8 text bytes; 8,192 URL units; 2,048 title units. Source URL must be HTTP(S) without credentials. Opaque frame provenance is retained; it does not inherit the containing page's routing host and cannot use grouped append. Context menu uses browser selection/page/frame data; keyboard capture uses one main-frame document snapshot for text, URL and title. Captured fields cannot determine a path.

Response fields remain `protocolVersion`, `requestId`, `status`, nullable `errorCode`, nullable `destinationLabel`, nullable `operationId`, nullable `destinations`. Status replies additionally contain `evidenceScope: "localFilesystem"`; this field is omitted on capture/handshake reply shapes for existing clients. No capture body, URL, absolute path, raw exception or stack trace is returned.

| Status | Meaning |
|---|---|
| `ready` | Protocol progress, no delivery outcome. |
| `needsDestination` | No destination write; choose an authorized ID. |
| `confirmed` | Original local write was flushed and read back, with a durable authenticated receipt. Later edits and remote sync are separate. |
| `rejected` | Original adapter was not entered, or it reports rejection before mutation. A protocol rejection of STATUS does not prove the earlier save failed. |
| `partial` | Mutation began and an incomplete result was observed. |
| `unknown` | Commit cannot be proven; missing, interrupted, locked, torn or unauthenticated records never authorize another delivery. |

All native write modes use an authenticated intent flushed before adapter entry and authenticated terminal evidence flushed before replying. Same operation/content/destination returns historical evidence without writing. Changed content, source or destination rejects `OPERATION_ID_REUSED`. Incomplete evidence remains uncertain. Legacy existing-note reservations block delivery through another mode; pre-journal create/grouped operations cannot gain retroactive global replay protection.

The browser retains chooser content only in trusted `chrome.storage.session` memory, for at most 120 seconds; worker restarts retain the original deadline. It removes text before delivery and retains only the last operation ID and safe feedback. Browser restart clears session state. Interrupted delivery becomes unknown; explicit **Check last save** sends only the ID. No automatic resend or capture history in local/sync storage exists.

Host: `com.beamkeep.host`; exact development origin comes from `extension/DEV_EXTENSION_ID.txt`. Configuration and journal cannot be edited through native messaging. This remains an alpha contract, not a stable-browser/store/sync qualification.
