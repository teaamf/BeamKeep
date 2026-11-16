# Independent browser and protocol audit

Date: 2026-10-03. Scope: extension manifest, worker, popup, protocol validator, extension tests, current NativeSession/routing/delivery boundary, and recorded browser evidence. This report records findings before repairs. The auditor changed no implementation, browser profile, native registration, settings, or note. Only this report was written.

Baseline SHA-256:

- `extension/src/background.ts`: `D7CE4E797BB8DB46573DBD8246A65908A18AC11DFAA9DEE0FC2998D92C3CE01F`
- `extension/src/protocol.ts`: `7A4920A802401C3ADA1D7038454ED38386F9D2C83776E17BD19BF8CED060F1FC`

## Result and evidence

The existing extension suite passed all 23 tests using `npm.cmd test` in `extension`. Additional probes bundled the actual TypeScript with esbuild in memory and reused the existing VM harness, without creating test files or launching a browser. These probes establish deterministic worker/validator behavior; they do not qualify stable Chrome or Edge.

No automatic retransmission was found after disconnect, timeout, or worker recovery. Explicit capture surfaces and requested permissions are appropriately narrow. There are confirmed outcome/validation defects and a probable navigation provenance defect. Real browser lifecycle and installed-host qualification remain missing evidence. This is not a production pass.

| ID | Classification | Priority | Finding |
|---|---|---|---|
| B01 | Confirmed defect, malformed-reply boundary | P1 | A setup error code overrides UNKNOWN/PARTIAL/CONFIRMED and claims nothing was saved |
| B02 | Confirmed defect | P2 | A stale cancel command erases an unresolved result and claims a selection was discarded |
| B03 | Probable browser defect; deterministic code behavior confirmed | P2 | Shortcut combines selected text from one document snapshot with URL/title from an earlier snapshot |
| B04 | Confirmed robustness defect, fault injection only | P2 | Invalid restored in-flight state becomes REJECTED rather than UNKNOWN |
| B05 | Confirmed validation defect, malformed-reply boundary | P2 | Handshake accepts arbitrary content under operationId |
| B06 | Confirmed documentation defect | P2 | Frozen v1 text contradicts response quota and actual session retention |

## B01 — error code must not override delivery outcome

Evidence: [worker](../../extension/src/background.ts), lines 110–121, especially 114; [response validator](../../extension/src/protocol.ts), lines 5–13.

The validator accepts correlated replies combining `status: 'unknown'`, `'partial'`, or `'confirmed'` with `errorCode: 'SETUP_REQUIRED'`. The setup branch runs before the status branches, changing all three to `rejected` with: “Open BeamKeep for Windows and add a destination, then select the text again. Nothing was saved.” This violates the uncertainty contract and can invite duplicate manual recapture after a possible write.

Minimal reproduction using the unchanged lifecycle harness:

```js
const h = harness();
await h.capture();
h.respond('unknown', {errorCode: 'SETUP_REQUIRED'});
await h.flush();
console.log(await h.message({type: 'state'}));
// status: rejected; message ends "Nothing was saved."
```

The same result was observed for `partial` and `confirmed`. This is a malformed-reply handling finding: current `NativeSession` returns setup rejection before delivery, and no current host path emitting those contradictory pairs was found. Invalid/contradictory capture replies should conservatively become UNKNOWN; the worker should interpret an outcome before choosing error guidance. Add regressions for the status/error combinations.

## B02 — cancel is accepted when there is nothing pending

Evidence: [worker](../../extension/src/background.ts), lines 180–189; [popup](../../extension/src/popup.ts), lines 23–30.

The cancel guard checks `!busy && storageReady`, but does not require a pending chooser or correlate cancellation to its operation. After a lost native connection, a trusted popup cancel message changes UNKNOWN to READY and reports “Pending selection discarded.” It does not cancel the native mutation. A second popup or an extension page holding a stale chooser can submit this action before its next 500 ms refresh. The worker-level outcome change is confirmed; the multi-popup timing was not demonstrated in a real browser.

Minimal reproduction:

```js
const h = harness();
await h.capture();
h.ports[0].onDisconnect.emit();
await h.flush();
console.log(await h.message({type: 'state'}));  // unknown
console.log(await h.message({type: 'cancel'})); // ready, "Pending selection discarded."
```

Require an actual pending chooser, and preferably its operation identity, before publishing a discard. A stale cancel should return the current result unchanged. It must not imply that an in-flight or uncertain save was discarded.

## B03 — shortcut source snapshot can disagree with captured text

Evidence: [worker](../../extension/src/background.ts), lines 162–175; [routing/source selection](../../src/BeamKeep.Core/RoutingEngine.cs) (lines 58–64 of the former `Capture.cs`, split by type on 2026-11-16); [source grouping](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), lines 19–23.

The one-shot script returns text, `location.href`, and `document.title` together. The worker uses `tab.url` and `tab.title` from an earlier `tabs.query` result for a main-frame capture. Same-origin navigation, History API changes, or title changes between those two asynchronous operations can therefore pair new text with stale provenance; append-per-source identity can be assigned to the wrong page.

Minimal reproduction: make `tabs.query` resolve `{id: 1, url: 'https://example.com/old', title: 'Old'}` and `executeScript` resolve `[{frameId: 0, result: {text: 'New selection', url: 'https://example.com/new', title: 'New'}}]`, emit `capture-selection`, flush the harness, then inspect `ports[0].sent[0].capture`. It carries `New selection` with `/old` and `Old`. The executed audit probe used distinct old/new hosts and observed this mismatch; the same-origin variant removes any dependency on cross-origin permission retention.

A real browser ordering reproduction is still required, so this is a probable browser defect with confirmed data-combination behavior. Cross-origin navigation may revoke activeTab and reject injection; the report does not claim a demonstrated cross-origin wrong-route write. Use the returned document URL/title for main-frame provenance, or bind/verify the document snapshot before capture.

## B04 — corrupt recovery record must preserve uncertainty

Evidence: [worker](../../extension/src/background.ts), lines 62–69.

Generic saved-state validation precedes detection of `saving`. A record with `state.status: 'saving'`, `message: 'Saving'`, and invalid `destinations: null` restores as `rejected` with “The previous capture state could not be restored. Select the text again.” A prior delivery may have mutated its destination. The replacement feedback omits inspection and uncertainty guidance.

Minimal reproduction:

```js
const h = harness({now: Date.now(), failStorage: false, data: {
  captureSession: {state: {status: 'saving', message: 'Saving', destinations: null},
                   pending: null, pendingUntil: 0}
}});
console.log(await h.message({type: 'state'})); // rejected
```

This is a confirmed synthetic corruption behavior, not evidence that Chrome corrupts session storage or that ordinary worker termination produces such a record. Corrupt/indeterminate recovery data should refuse delivery and preserve UNKNOWN. Safely expired or invalid pre-write chooser data may still be rejected.

## B05 — operation metadata is not type-validated on handshake

Evidence: [validator](../../extension/src/protocol.ts), lines 10–13.

When no expected capture operation ID is supplied, the `operationId` check is bypassed completely. The following malformed reply is accepted:

```js
validResponse({protocolVersion: 1, requestId: 'a', status: 'ready',
  operationId: {body: 'synthetic private text', pageUrl: 'https://private.example/'}}, 'a');
// true
```

The outer member allowlist consequently does not establish a content-free bounded metadata shape. Current host handshake replies contain no operation ID, and the worker does not echo this injected object to popup state; no current host content disclosure is demonstrated. Validate every supplied operation ID as a bounded UUID (and forbid it where the operation contract requires absence). Validate operation-specific response semantics as well as enum membership.

## B06 — contract and retention documentation are stale

Evidence: [SLICE_CONTRACT](../SLICE_CONTRACT.md), lines 3 and 11; [host quota](../../src/BeamKeep.Windows/NativeSession.cs), lines 10–13; [worker retention](../../extension/src/background.ts), lines 34–41 and 110–113.

The contract says max response is 65,536 bytes, but the host cap is 262,144 bytes. It also says “No body or URL in extension storage,” although a pending chooser stores text, URL, title, operation and deadline in trusted `storage.session`. The implementation review documents that memory retention accurately; the v1 contract should do so too. This is a privacy/documentation inconsistency, not evidence of disk or browser-sync capture retention.

## Architecture risks and acceptable boundaries

- **Architecture risk: recovery disappears across extension reload/update/disable or browser restart.** Chrome explicitly clears `storage.session` on these events. The worker then starts READY, with no operation recovery metadata. That loses the ability to remind the user about a previously uncertain save, but it neither says that save failed nor automatically resends it. A durable content-free receipt/status protocol would improve recovery; its absence alone is not classified as a defect under the current conservative v1 inspect-before-recapture contract. [Chrome storage documentation](https://developer.chrome.com/docs/extensions/reference/api/storage)
- **Architecture/validation risk: repeated NEEDS_DESTINATION can renew retention.** Choosing at 119 seconds and injecting another correlated `needsDestination` reply resets `pendingUntil` to another 120 seconds at worker line 111; the probe extended the original deadline by 119,000 ms. The current host resolves or rejects any supplied configured destination ID, so this repeated reply is not an observed normal host path. Enforce a single absolute chooser lifetime and treat impossible chosen-delivery replies as invalid if the bound must hold against malformed peers.
- **Acceptable: no automatic replay.** Disconnect and the 20-second request timeout produce UNKNOWN; `done` ignores late receipts. A valid persisted `saving` marker restores UNKNOWN. Before native delivery, the marker is committed and chooser content is removed. The passing VM tests cover lost connection, timeout/late receipt, worker recovery, storage refusal and duplicate choice clicks.
- **Acceptable: explicit capture and narrow permissions.** Only the selection context menu and browser command create capture content. No startup/page observer/content script captures text. Manifest permissions map to context menu, native bridge, one-shot shortcut injection, session recovery and expiry alarm. No host patterns, tabs/history permission or continuous DOM access were found. The shortcut excludes focused password input and refuses embedded-frame selection with guidance to use its context menu. Chrome documents main-frame injection as the default. [Chrome scripting documentation](https://developer.chrome.com/docs/extensions/reference/api/scripting)
- **Acceptable: frame treatment.** Context-menu page/frame fields are preserved separately. HTTP(S), credentials and control characters are validated for the page. Opaque frame provenance is intentionally retained as inert text; it does not silently inherit the parent host for rule routing, and append-per-source refuses unsupported opaque source identity. This is not a demonstrated HTTP(S)-routing escape.
- **Acceptable: normal chooser deadline.** The absolute deadline survives worker suspension, is checked again before choice delivery, and rejects at/after 120 seconds. Alarm delays may delay physical memory removal but cannot authorize an expired choice. Cancellation and terminal results remove pending content; the report does not infer forensic erasure from this behavior.
- **Acceptable: current host responses are content-free summaries.** Host replies use version/request/operation IDs, status/error codes and configured labels/IDs. No note bytes, full source URL or filesystem path enter normal replies. Unknown outer fields, oversized labels, duplicate destination IDs and correlation mismatches are rejected by the existing extension validator; B01/B05 identify remaining gaps.

## Missing evidence and required verification

1. Actual current stable Chrome and Edge context-menu capture, command capture, same/cross-origin and opaque frame cases, editable selection and restricted browser surfaces, using isolated profiles and synthetic local destinations.
2. Real worker stop/suspension, actual extension reload, browser close/restart and native process/pipe loss at boundaries before send, during mutation and after mutation before receipt; inspect destination bytes and verify no automatic duplicate delivery.
3. Current popup multi-window/stale-action behavior, focus on success/error, chooser accessibility and wall-clock expiry in a real browser.
4. Exact packaged extension IDs and installer-created registration exercised end-to-end with actual capture. The current browser-session smoke at `scripts/smoke-browser-session.mjs:28` seeds synthetic session records and does not test native delivery. The recorded rebuilt-worker launch failed before assertions (`docs/STATUS.md:135`); earlier footage is not qualification of this worker revision.

## Reproducing the independent VM probes

Run in `extension` using Node, `vm`, `randomUUID`, and esbuild. Bundle `src/background.ts` with `{bundle: true, write: false, format: 'iife', platform: 'browser'}`. Read `test/lifecycle.test.mjs` and evaluate its text from `function harness(` up to `test('lost native connection` in a VM scope containing `bundle, vm, randomUUID, Date, TextEncoder, URL`; return `harness`. Execute the minimal scenarios above. For B03, emit the command without awaiting its returned promise, flush to inspect the in-flight message, then provide a reply: the command promise waits for delivery completion. Protocol probes use an in-memory ESM bundle of `src/protocol.ts`.

All reported defect observations occurred on the baseline fingerprints above. No repair or post-repair pass is implied by this report.

## Post-change independent recheck — first recovery implementation

The parent requested this recheck after the baseline report was completed. This section is separate from the historical findings above. Checked worker fingerprint `67A3F906C82EE5C93E6B52BACBBBF288088CEC6086B319E86F9129E29D835E08`, popup `6FADBC69F37DEC8683D972D7F81705F2F263183E78728A55D7648C55492AEEDF`, and unchanged protocol validator `7A4920A802401C3ADA1D7038454ED38386F9D2C83776E17BD19BF8CED060F1FC`. These probes also ran only in memory; implementation was not edited by this auditor.

### Reproduced repair results

- **B01 outcome override repaired:** UNKNOWN/PARTIAL/CONFIRMED with SETUP_REQUIRED now preserves the outcome rather than claiming no save. The validator still accepts contradictory combinations; B05's strict metadata/semantics gap remains open at this snapshot.
- **B02 repaired:** cancel after a native disconnect leaves UNKNOWN and its inspection guidance intact.
- **B03 repaired in the deterministic probe:** query `/old` plus script result `/new` now sends `/new`, title `New`, with `New selection`. Real browser ordering/frame qualification remains missing evidence.
- **B04 repaired:** an invalid restored `saving` record now becomes UNKNOWN with inspection guidance.
- **Repeated chooser deadline repaired:** choosing at 119 seconds and receiving another NEEDS_DESTINATION preserved exactly the original deadline.
- **B05 remains open** in the unchanged response validator. **B06 remains historical/open** until contract text is updated and rechecked.

### Recovery behavior verified in the VM

A status lookup following UNKNOWN sent exactly `protocolVersion`, `requestId`, `operation: 'status'`, and `operationId`. No capture, destination, text, URL or title was transmitted. During that lookup, a concurrent capture gesture and another status request created no additional native port. The second status returned CHECKING. Session state contained no selected text.

A correlated CONFIRMED receipt changed feedback to verified local original-write success, with explicit separation from later edits and cloud sync. Wrong operation ID replies became UNKNOWN. A 20-second status timeout stayed UNKNOWN despite a later CONFIRMED reply. Worker restart during delivery retained the valid last operation ID, displayed UNKNOWN, and opened no native connection automatically. The code does not automatically invoke status or delivery recovery; the popup button is an explicit read-only action.

Chooser expiry removed pending capture text while retaining the operation ID in metadata. The operation ID lasts until overwritten by another capture or Chrome clears the extension session. This is content-free metadata retention, separate from the 120-second content bound. Browser/extension restart still removes the local reference; the durable host journal alone does not expose an automatic browser recovery path after that reset.

### R01 — rejected status query is confused with rejected delivery

**Confirmed defect at the malformed-response boundary, P1.** At this snapshot, `extension/src/background.ts:204` maps every correlated status reply of `rejected` to “The last save was rejected before writing.” A rejection of the query itself is not proof about its referenced save.

Minimal reproduction: capture, disconnect to UNKNOWN, send `{type: 'status'}`, then provide the status port with a matching request/operation reply `{status: 'rejected', errorCode: 'UNSUPPORTED_PROTOCOL'}`. Observed feedback claimed the last save was rejected before writing. No automatic delivery replay occurred, but manual recapture is invited under a false certainty claim.

Current `OperationJournal.Status` returns UNKNOWN for missing/unreadable/torn records, and a terminal rejection is a real before-write outcome. No normal current-host false rejection was demonstrated. The protocol/UI still needs to distinguish lookup rejection from a recorded delivery outcome; unsupported/invalid lookup replies should preserve UNKNOWN rather than being interpreted as delivery receipts.

### R02 — restored metadata shape is only partially validated

**Confirmed fault-injection validation gap, P2.** At `extension/src/background.ts:65–70`, saved state validates status/message/destinations but is then assigned wholesale to popup state. Seed a valid UNKNOWN state with `lastOperationId: {body: 'synthetic private text'}` and extra property `extraBody: 'synthetic retained body'`. `{type: 'state'}` returned both values unchanged. The internal last-operation guard correctly refused to send a native status request for the invalid object, so no native operation was authorized. Nevertheless, this does not establish a content-free, exact restored metadata schema. Reject/sanitize unexpected fields and validate optional operation metadata before replying or republishing.

This does not demonstrate spontaneous browser storage corruption or an external web-page injection into trusted session storage. Normal new worker writes are content-free after terminal outcomes.

### R03 — interrupted lookup uses connection-check recovery feedback

**Architecture/UX risk, P2; no false write-failure demonstrated.** A restored CHECKING state from a last-save lookup becomes READY with “The connection check was interrupted. Check the companion again.” The operation ID remains and no request is replayed. It would be clearer and safer to preserve UNKNOWN/inspection guidance for interrupted receipt lookup separately from handshake checking. At this snapshot, `checking` carries no persisted kind indicating which check was underway.

The first recovery implementation has improved outcome handling and no-retry behavior. These results do not close remaining response metadata/lookup semantics findings or live browser qualification gates.

## Final focused recheck — 2026-10-03

This section supersedes the open code findings in the earlier snapshots. It does not erase the baseline evidence or convert simulated checks into real browser qualification.

### Audited final source SHA-256

| File | SHA-256 |
|---|---|
| `extension/src/background.ts` | `456AF512F09FE503CE89982E365C2508AF8FEEB8BFFF14B8BC9F123DE4439FFB` |
| `extension/src/protocol.ts` | `E930F8F798DB10C9958594E57134CCB6B94D3D357F08AE9083F02BF55F0C594B` |
| `extension/src/popup.ts` | `6FADBC69F37DEC8683D972D7F81705F2F263183E78728A55D7648C55492AEEDF` |
| `extension/test/lifecycle.test.mjs` | `0575BF737F5E9B6B50EA568145332B5DCC9F52E839EF7EF6B3FD0412022BCD4F` |
| `extension/test/protocol.test.mjs` | `F40DB94D16B964C888930B6A950D48E3D7D709A7AFA2EC8F6BE2E62045C6DD2E` |

### Verification and finding disposition

`npm.cmd test` passed **31/31** extension tests. `tsc.cmd --noEmit` passed. The auditor separately reran in-memory malformed-response, restored-state and receipt-scope probes against the final bundles. No implementation, personal browser, native registration, configuration or note was modified by the auditor.

| Finding | Final result |
|---|---|
| B01 setup guidance overriding uncertainty | Closed. UNKNOWN/PARTIAL preserve their outcomes; contradictory CONFIRMED plus error is rejected and becomes UNKNOWN |
| B02 stale cancellation erasing result | Closed. Cancel requires an actual pending chooser and leaves terminal uncertainty unchanged |
| B03 mixed shortcut document snapshots | Closed at source/VM level. The injected URL/title accompany the injected text; actual browser navigation qualification remains open |
| B04 corrupt in-flight restoration becoming failure | Closed. Invalid state restores UNKNOWN with inspection guidance |
| B05 untyped handshake operation metadata | Closed. No expected operation requires absent/null operation ID; arbitrary object is rejected |
| B06 stale v1 documentation | Still open at this recheck: `docs/SLICE_CONTRACT.md` still states 64 KiB/no content in extension storage and omits status/evidence scope |
| Repeated chooser deadline extension | Closed. The original absolute deadline is retained and expiry is enforced |
| R01 query rejection confused with delivery failure | Closed. Final protocol distinguishes a journal receipt using validated `evidenceScope: 'localFilesystem'` |
| R02 restored metadata copied wholesale | Closed. Exact state allowlist, nonempty GUID and check-kind validation plus reconstruction remove unexpected metadata |
| R03 interrupted receipt lookup shown as connection check | Closed. Persisted `checkKind: 'status'` restores UNKNOWN and last-save inspection guidance |

### Independent final probe observations

1. The handshake reply containing `operationId: {body: 'synthetic private text'}` returned `false` from `validResponse`. CONFIRMED plus SETUP_REQUIRED, and NEEDS_DESTINATION plus an error code, also returned `false`.
2. Capture replies UNKNOWN/PARTIAL plus SETUP_REQUIRED no longer claimed “Nothing was saved.” A contradictory CONFIRMED plus SETUP_REQUIRED became UNKNOWN through the invalid-response path.
3. Restored UNKNOWN with an invalid operation-ID object and an extra body property became sanitized UNKNOWN; popup state and stored session contained neither synthetic body. An invalid `checkKind` likewise refused restoration safely.
4. A restored receipt lookup with valid operation ID and `checkKind: 'status'` became UNKNOWN with “last-save check was interrupted”; there were zero native connections and no content replay.
5. A correlated status-query UNSUPPORTED_PROTOCOL rejection stayed UNKNOWN. Independently probing both statuses with/without evidence scope showed: CONFIRMED without scope -> UNKNOWN; CONFIRMED with localFilesystem -> CONFIRMED; REJECTED without scope -> UNKNOWN; REJECTED with localFilesystem -> recorded before-write rejection. In each case there was one original capture request and one status request, with no replay. Current `NativeSession` supplies the scope for journal status results; the distinction describes the original local write and does not promise later note contents or cloud sync.
6. Reviewed new regressions cover explicit status request field shape, simultaneous status/capture actions, late receipt after timeout, worker restart during lookup, unvalidated restored metadata, source snapshot selection, stale cancel/setup guidance and fixed chooser lifetime. Existing disconnect/restart/expiry/duplicate-choice tests still pass.

There is no newly confirmed code defect in this focused final browser recheck. Documentation consistency and the real stable Chrome/Edge, packaged native bridge, lifecycle/failure-boundary, frame and accessibility evidence gates remain open. Full extension/browser restart still clears the browser's last-operation reference; no automatic replay or claim that the earlier delivery failed was found. This remains a source and simulated regression verification, not production qualification.
