# Error code inventory (characterization, 2026-11-16; updated 2026-11-27)

Redesign Phase 1. This is a **description of current behaviour**, not a new contract. It lists every error code string in product source so a later `ErrorCatalog` registry (Phase 2) can be checked against it. Protocol v1 wire values are frozen; renaming any code marked *wire* is a protocol change and needs explicit owner approval. [contracts/native-protocol-v1](../../contracts/native-protocol-v1/README.md) remains the authority for the wire shape; this file is not part of it.

Since Phase 2 the upper-case codes are defined once, in [`BeamKeep.Core.ErrorCodes`](../../src/BeamKeep.Core/ErrorCodes.cs); call sites use its constants. `scripts/check-error-inventory.ps1` (run by `test.ps1`) fails if a code literal in product source is missing here, or if a code listed here no longer appears in source.

**Reach** means where the code can surface:

- **wire** — can be sent by the native host in a protocol v1 `errorCode`, so the browser may display or act on it.
- **app** — raised only on settings-app paths (configuration save, undo, destination authorization) and mapped to text in `SettingsWindow*.cs`.
- **shared** — raised in `BeamKeep.Windows` code used by both host and app; reaches the wire on host paths.
- **extension** — synthesized by the extension itself; never sent by the host.
- **internal** — used as an exception message or lower-case Core code before translation; not itself a wire value.

Core validation and routing codes are lower case in `BeamKeep.Core` and become wire codes through `ToUpperInvariant` in `NativeSession` (`NativeSession.cs:105,112`). Both spellings are listed.

## Protocol and request shape

| Code | Reach | Origin | Outcome |
|---|---|---|---|
| `UNSUPPORTED_PROTOCOL` | wire | `NativeSession.Handle` | rejected |
| `INVALID_REQUEST_ID` | wire | `NativeSession.Handle` | rejected |
| `INVALID_MESSAGE` | wire | `NativeSession` request shape and parse failures | rejected |
| `INVALID_MESSAGE_SIZE` | wire | `NativeSession` frame length | rejected |
| `UNKNOWN_OPERATION` | wire | `NativeSession.Handle` | rejected |
| `SELECTION_TOO_LARGE` | wire | `NativeSession.HandleCapture` | rejected |

## Capture validation and routing (Core, upper-cased on the wire)

| Code | Reach | Origin | Outcome |
|---|---|---|---|
| `invalid_capture` / `INVALID_CAPTURE` | wire | `CapturePolicy.Validate` | rejected |
| `invalid_text` / `INVALID_TEXT` | wire | `CapturePolicy.Validate` | rejected |
| `invalid_title` / `INVALID_TITLE` | wire | `CapturePolicy.Validate` | rejected |
| `invalid_page_url` / `INVALID_PAGE_URL` | wire | `CapturePolicy.Validate` | rejected |
| `invalid_frame_url` / `INVALID_FRAME_URL` | wire | `CapturePolicy.Validate` | rejected |
| `invalid_timestamp` / `INVALID_TIMESTAMP` | wire | `CapturePolicy.Validate` | rejected |
| `invalid_configuration` / `INVALID_CONFIGURATION` | shared | `RoutingEngine.Resolve`; `ConfigurationStore` load/validate; editor refusal | rejected |
| `unknown_destination` / `UNKNOWN_DESTINATION` | wire | `RoutingEngine.Resolve` | rejected |
| `NO_ROUTE` | wire | `NativeSession.HandleCapture` fallback | rejected |
| `invalid_source_url` | internal | `SourceIdentity.FromUrl` `ArgumentException` message; the adapter checks first and reports `UNSUPPORTED_APPEND_SOURCE` | — |

## Configuration

| Code | Reach | Origin | Outcome |
|---|---|---|---|
| `SETUP_REQUIRED` | shared | `ConfigurationStore.Load`; `LocalMarkdownAdapter` | rejected |
| `CONFIGURATION_BUSY` | app | `ConfigurationStore.Save` named lock | save refused |
| `CONFIGURATION_CHANGED` | app | `ConfigurationStore.Save` revision check | save refused |
| `CONFIGURATION_TOO_LARGE` | app | `ConfigurationStore.Save` | save refused |
| `CONFIGURATION_UNREADABLE` | app | `ConfigurationEditor`: saved file became malformed or invalid after the editor loaded (Phase 0, 2026-11-16) | save or undo refused |
| `NO_UNDO` | app | `ConfigurationEditor.Undo` | undo refused |

## Destination and filesystem

| Code | Reach | Origin | Outcome |
|---|---|---|---|
| `UNSAFE_DESTINATION` | shared | `SafeVault` guards | rejected before mutation, otherwise per adapter |
| `UNSUPPORTED_FILESYSTEM` | shared | `SafeVault` | rejected |
| `UNSUPPORTED_REPARSE_POINT` | shared | `SafeVault` | rejected |
| `DESTINATION_CHANGED` | shared | `SafeVault` identity checks | rejected |
| `DESTINATION_BUSY` | shared | `SafeVault` Win32 sharing/lock violation mapping | per write phase |
| `DESTINATION_UNAVAILABLE` | shared | `SafeVault` file/path not found mapping | per write phase |
| `DESTINATION_IO_ERROR` | shared | `SafeVault` I/O mapping | per write phase |
| `DISK_FULL` | shared | `SafeVault` Win32 mapping | per write phase |
| `PERMISSION_DENIED` | shared | `SafeVault` Win32 mapping | per write phase |
| `WRITE_VERIFICATION_FAILED` | shared | `SafeVault` readback | partial or unknown |
| `NOTE_TOO_LARGE` | shared | `SafeVault` append limit | rejected |
| `INVALID_NOTE_ENCODING` | shared | `SafeVault` existing-note decode | rejected |
| `MANAGED_NOTE_CHANGED` | wire | `SafeVault` managed-note checks | per write phase |
| `MANAGED_NOTE_INCOMPLETE` | wire | `SafeVault` managed-note checks | per write phase |
| `MANAGED_NOTE_TOO_LARGE` | wire | `SafeVault` managed-note checks | rejected |
| `UNSUPPORTED_ADAPTER` | wire | `LocalMarkdownAdapter` | rejected |
| `UNSUPPORTED_WRITE_MODE` | wire | `LocalMarkdownAdapter` | rejected |
| `UNSUPPORTED_APPEND_SOURCE` | wire | `LocalMarkdownAdapter` | rejected |

## Journal and replay protection

| Code | Reach | Origin | Outcome |
|---|---|---|---|
| `DELIVERY_INTERRUPTED` | wire | `NativeSession.Deliver` adapter exception | unknown |
| `JOURNAL_UNAVAILABLE` | wire | `OperationJournal`; `NativeSession.Deliver` | rejected before intent, unknown after |
| `JOURNAL_BUSY` | wire | `OperationJournal` named lock | rejected before intent |
| `JOURNAL_FULL` | wire | `OperationJournal` | rejected before intent |
| `OPERATION_ID_REUSED` | wire | `OperationJournal.Begin` fingerprint mismatch | rejected |
| `OPERATION_ALREADY_EXISTS` | wire | `OperationJournal` reservation | unknown |
| `OPERATION_INTERRUPTED` | wire | `OperationJournal` intent without result | unknown |
| `OPERATION_NOT_FOUND` | wire | `OperationJournal.Status` | unknown |

## Extension-local

| Code | Reach | Origin | Outcome |
|---|---|---|---|
| `CONNECTION_LOST` | extension | `background.ts` port failure | unknown for captures, rejected for handshake |

## Routing reason codes (`RoutingDecision.ReasonCode`)

| Code | Reach | Origin | Outcome |
|---|---|---|---|
| `RULE_MATCH` | internal | `RoutingEngine.Resolve` matched enabled rule | resolved |
| `DEFAULT` | internal | `RoutingEngine.Resolve` default destination fallback | resolved |
| `NEEDS_CHOICE` | internal | `RoutingEngine.Resolve` no rule and no default | needs destination |
| `INVALID_URL` | internal | `RoutingEngine.Resolve` invalid page/frame URL | rejected |
| `UNKNOWN_PROFILE` | internal | `RoutingEngine.Resolve` unknown explicit destination | rejected |
| `CONFIG_INVALID` | internal | `RoutingEngine.Resolve` invalid routing configuration | rejected |
| `INVALID_CAPTURE` | internal | `RoutingEngine.Resolve` non-URL capture validation failure | rejected |
| `EXPLICIT_CHOICE` | internal | `RoutingEngine.Resolve` explicit destination ID | resolved |

## Gaps

- *Outcome* for `SafeVault` codes depends on the write phase (before or after mutation began) and is summarised, not enumerated per call site.
- `CONFIGURATION_UNREADABLE` also covers two rare refusals inside the store's write step (the data directory has no parent, or the settings file became a reparse point after the revision check). Both refuse before any write; only the wording is broader than the cause.
- The check finds codes containing an underscore, plus single-word codes passed to `BeamKeepException` or a write result; none of the latter exist today.
- This inventory was built from source literals. Codes assembled at runtime from non-literal strings would be missed; none were found on 2026-11-16 or on re-verification on 2026-11-26/27 (64 source codes across 57 rows / 64 listed codes, including the 8 `RoutingDecision.ReasonCode` values).
