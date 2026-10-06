# Failure and delivery semantics

## Outcome states

| State | Meaning | User action |
|---|---|---|
| CONFIRMED_LOCAL_SUCCESS | Destination adapter verified the local write/receipt it controls | Show “Saved locally to …”; do not imply remote sync |
| KNOWN_FAILURE_BEFORE_WRITE | Validation/authorization failed before destination mutation began | Correct destination/configuration and explicitly capture again |
| PARTIAL_WRITE | Mutation began and adapter observed incomplete/invalid result | Show safe location label and recovery steps; do not auto-delete |
| UNKNOWN_COMMIT | Write may have committed but acknowledgement or verification was lost | Tell user the save may exist; inspect destination; never automatic resend |
| NEEDS_DESTINATION | No destination resolved and no write occurred | User selects configured profile or cancels |
| REMOTE_SYNC_CONFIRMED | Provider positively confirms operation-specific remote state | Future-only; requires provider evidence correlated to operation |

“Exactly once” is not a generic contract. Create-new operation ID collision can prevent a duplicate file, but may not distinguish a prior completed write from a pre-existing collision unless content/receipt can be safely verified. Future HTTP adapters may have idempotency keys; advertise only what service contract guarantees.

## Retry policy

No automatic retry after timeout, Native Messaging disconnect, partial write, sync uncertainty, or unknown commit. A failure known to be before write can be retried only after an explicit user action. On new explicit capture, generate a new operation ID and preserve original time/source facts.

## Partial recovery

Never remove or overwrite a file simply because BeamKeep sees a partial result. Identify candidate filename by operation ID and offer open-folder/reveal action; do not display user path to browser extension. Recovery can inspect file and compare hash if safe but should not mutate without explicit user consent. Append recovery is deferred until journal semantics and Obsidian-aware editing are designed.

## Native process loss

If host exits before request accepted, report host unavailable. If host accepted but response is lost after possible write, status UNKNOWN. Correlate UI state by operation UUID; popup/status polling asks host for no capture content and does not resend. Current protocol status operation and receipt persistence need contract decision; V1 can conservatively report unknown and direct the user to inspect.

## Diagnostics

Record only stage, safe error code, time/duration, operation UUID and sanitized version/profile label. Never include arbitrary exception text, note bytes, title, query string, auth token, filesystem absolute path or full native JSON.
