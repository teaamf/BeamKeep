# Native protocol v1 contract corpus

These files are the single shared definition of the browser ↔ native-host boundary. Both test suites consume them:

| File | C# Windows tests (`tests/BeamKeep.Windows.Tests/Contract.cs`) | Extension tests (`extension/test/contract.test.mjs`) |
|---|---|---|
| `limits.json` | `Limits`, `ProtocolStatus` and `NativeSession` constants equal these values, and `CapturePolicy` accepts at each limit and rejects one past it | `STATUSES` equals `statuses`, and `validCapture` and `validResponse` accept at each limit and reject one past it |
| `responses.json` `valid` | Real `NativeSession` responses for each named scenario equal the golden JSON after the request and operation IDs are replaced with placeholders | Every case passes `validResponse` |
| `responses.json` `invalid` | Not used | Every case fails `validResponse` |

The placeholders `{requestId}` and `{operationId}` stand for the correlated identifiers. `expectOperationId` says whether the extension correlates a capture or status operation ID for that request.

A change here is a protocol change. Version it, review it as one, and update both implementations together.
