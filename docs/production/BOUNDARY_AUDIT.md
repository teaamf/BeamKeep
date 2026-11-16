# Independent production boundary audit

Latest verdict: the signed-journal snapshot passed the executed replay, process-kill, lost-output, torn/forged/transplanted-terminal, missing-key and privacy probes. The baseline replay defect and first-journal false-evidence risk described below are historical and were not reproduced in that final snapshot. Remaining production evidence gaps are listed in the final section.

Baseline observed 2026-10-03. Requirements were derived from the audit brief and current source; prior audit reports and author rationale were not consulted. Implementation files were not edited. All note/configuration mutations used synthetic harness fixtures. The baseline predates the new operation journal and must not be read as a verdict on that later implementation.

## Requirements used

- Browser text, title, URLs and destination ID are data, never filesystem authority.
- Native mutation remains inside the configured, authorized local NTFS folder/name objects.
- Native responses and operation metadata do not contain capture body, source URL or destination path.
- A previously attempted operation cannot append again after its outcome became uncertain, including after source/destination changes or ordinary note replacement.
- A confirmed result requires verified local delivery; absence of a receipt is not evidence of rejection.

## Reproduced baseline defect

**B-01 — Confirmed, high impact: grouped append has no operation-wide replay barrier.** `LocalMarkdownAdapter.cs:28-32` selects `SafeVault.Append` without app-state reservations. `SafeVault.cs:153` chooses the file from the browser-derived source key; `SafeVault.cs:168-169` recognizes the UUID only in that selected file. A different allowed source or destination therefore accepts the same UUID. This is repeat delivery inside authorized folders, not a path escape.

Minimal native-session reproduction: configure two ordinary authorized folders A/B in `append` mode; submit UUID O with text T and `https://x.example/source-one` to A; discard its receipt to model an uncertain caller outcome; submit O/T with `https://x.example/source-two` to A; submit original O/T with explicit configured destination ID B. All three returned `confirmed`; A contained two managed notes and B one. No filesystem/configuration change was needed for the latter two requests. The audit-only probe ran against the existing Windows DLLs from `tests/BeamKeep.Windows.Tests/bin/Debug/net10.0-windows`.

Two additional executed variants exposed the same missing barrier:

1. Deliver O in grouped mode, restore its file to the valid managed header only, replay O: `confirmed` again, with 93 bytes before replay and 387 after. `ManagedNoteFormat.cs:29-52` accepts the restored version, which contains no evidence of O.
2. Deliver O through `append-existing`; retain its actual `.reserved` receipt; change the same synthetic state's destination to grouped mode and replay O: `confirmed` again. Both the original ordinary note and grouped note contained O, despite the still-existing reservation. The reservation is consulted only at `SafeVault.cs:60`.

The normal browser worker does not automatically perform these replays. Its behavior does not provide a native invariant against replayed/browser-modified requests, changed settings, or a future recovery caller.

## Acceptable behavior supported by evidence

- `NativeRequest` has no path field (`Models.cs:10`); strict unknown/duplicate-property handling rejects injected `path` fields (`NativeSession.cs:40-43`). Explicit destination IDs select exact configured entries (`Capture.cs:52-57` at audit time; now `RoutingEngine.cs` after the 2026-11-16 split); path-like IDs returned `UNKNOWN_DESTINATION` in the audit probe. URL grouping produces a checked 64-character hexadecimal key (`SourceIdentity.cs:11-14`, `ManagedNoteFormat.cs:14`), rather than a supplied path component.
- Folder chains remain open during native writes, reject reparse directories, and compare saved root/folder identities (`SafeVault.cs:192-254`). Existing notes reject reparse objects, directories and link counts other than one (`SafeVault.cs:80-90`). Static wrong-identity, traversal/device-name and hardlink tests passed. Existing-note name replacement within the authorized folder is deliberately permitted (`SafeVault.cs:25-35`); this is configured name authority, rather than an identity claim about one immutable file.
- Native response shapes include status/correlation IDs and configured labels, with no capture or location fields (`Models.cs:11`, `NativeSession.cs:56,68-81`). Body/URL/path canary tests passed; the audit probe also returned no body/title-path canary. Reservation contents are a constant marker and UUID-only filenames (`OperationReservations.cs:14-21`); existing metadata canary checks passed.
- Existing-note replay protection survives ordinary note edits/replacement and a fresh native process while its app-state receipts survive (`SafeVault.cs:60`; `tests/BeamKeep.Windows.Tests/Program.cs:258-280,313-322`). Empty reservations stop replay conservatively; they do not claim delivery.
- The extension persists the saving marker before native delivery, clears chooser capture state, and treats disconnect/timeout/restart as unknown without retry (`background.ts:68-69,88-109,120-121`). Existing lifecycle tests passed for those transitions, late receipts, duplicate chooser clicks and failed session persistence.

## Architecture risks and missing evidence

- **Architecture risk, not a reproduced escape:** configuration loading checks a path's attributes before opening that same path (`ConfigurationStore.cs:33-35`). These are separate operations, so the reparse check does not establish the opened file's identity under a timed child-file swap. A reproducer would replace `configuration.json` between those calls. An attacker able to rewrite ordinary local configuration already controls configuration contents; this audit has not established additional filesystem authority from this race.
- **Missing evidence:** no actual host kill or failed output-stream delivery was injected during reserve/flush/write/readback. The existing interrupted-append check creates an empty reservation in advance (`tests/BeamKeep.Windows.Tests/Program.cs:276-280`); it demonstrates conservative replay behavior, not every real interruption boundary or power-loss durability.
- **Missing evidence:** passing tests cover static links and wrong identities, not timed directory renames, reparse insertion, hardlink insertion, or data-directory replacement during an in-flight write. Source inspection supports the directory-handle pinning mechanism but does not replace active race experiments.
- **Retention constraint:** replay safety for existing notes depends on retained app-state receipts. Explicit receipt deletion, rollback/restoration of app-state, or ordinary replacement of that state directory can erase evidence. An operation-wide guarantee needs a stated state-retention/recovery scope; no test of those events was performed.

## Validation and snapshot

- Existing prebuilt Windows integration harness: **121 passed**.
- Existing extension protocol/lifecycle/popup harness: **23 passed**.
- Audit probe: reproduced B-01 URL/destination variants; invalid path ID and unknown field rejected; no canary leakage.
- Separate native-session process probes: reproduced valid-header restoration and retained-receipt mode-change variants.
- No clean baseline build was performed. Baseline DLL SHA-256: `023E52BB491BD07C9ACF888589A63CAE60C7C3AA7A5E4F1773879906F4913E4F`.
- Baseline `SafeVault.cs` SHA-256: `AD6A5E015871AC900401F1A4D7D262145F21E6EA71D6C97991028DE46369D63C`; `OperationReservations.cs`: `AD65DA8399D9DF675BD610249196F5BC99968D35C54CBC9C8E478DD71E6F5525`; `NativeSession.cs`: `2DAB930D43E35DD9757A16CE8F901249F38500598C47EDA33EF0C9E05FB07751`.

Tool note: initializing the SDK in an isolated temporary CLI home emitted an “Installed an ASP.NET Core HTTPS development certificate” banner. This was an unintended SDK initialization side effect; no personal notes/settings were deliberately opened or edited by the audit.
## Journal follow-up: first implementation

A fresh isolated build of source snapshots exercised `OperationJournal.cs` SHA-256 `19235CFA0DB77ED0558C78EF2C509E947C4086BACB91DD7E8889462A2F2FD7D8`, `NativeSession.cs` `A653C4C41E370AF515E41BB875F85EE1C937E13DA07B3E263C664634471EE980`, `JournalKey.cs` `EE096401638F0BE379AA0C2802D5CACCDFE3A405833DAAD3837AEEC11802B1F3`, and `SafeVault.cs` `B3B48D270DEEE4531F33CC10A831ED73305A447644461487668CB37853B544B1`. This superseded baseline B-01 for operations entering the new native journal.

Executed results: changed URL/destination rejected `OPERATION_ID_REUSED`; exact replay after valid-header restoration left bytes unchanged; changed current location/label did not cause delivery and omitted the current label; actual process kills after durable intent and after verified adapter delivery both recovered `unknown/OPERATION_INTERRUPTED` without repeat append; output stream failure after native delivery recovered historical `confirmed` without repeat append; truncated terminal recovered `unknown/JOURNAL_UNAVAILABLE` without repeat append; legacy empty reservations blocked grouped replay. Capture body, URL and title-path canaries were absent from all journal files inspected.

**J-01 — Reproduced metadata-integrity architecture risk in the first journal revision.** Its terminal was plain JSON (`OperationJournal.cs:127-130`). Create and close an intent without invoking an adapter, externally append `{"status":"confirmed","errorCode":null,"verifiedAtUtc":"9999-12-31T00:00:00Z"}` plus newline, then query status or replay: both reported `confirmed`, although the note contained no operation marker. This needs external metadata write authority; it is not a browser-only attack or evidence that torn writes become valid confirmation. A later signed-record revision is audited separately below.
## Final signed-journal follow-up

**Verdict:** no duplicate delivery, false confirmation or capture/path leakage was reproduced through browser-controlled requests in this audited snapshot. B-01 is closed for newly journaled native operations and retained legacy existing-note receipts; the reproduced J-01 terminal alteration is rejected by the signed revision. This verdict is limited to the executed cases and retained trusted app-state.

The independent fresh snapshot build used `OperationJournal.cs` SHA-256 `E9B224473A6A02064362E91FC31559FC3C6D18A42E4FCA048F432E8E11ACCCDA`; the other source hashes are unchanged from the preceding follow-up. The source matched the workspace at the end of the probe run. SDK used for the final build: 10.0.401. Probe source and fixtures remain under `C:\Temp\beamkeep-boundary-audit-392585a2e017461b9a161f7d04003e25`.

- Both original replay variants (changed URL or selected configured destination) returned `rejected/OPERATION_ID_REUSED`. Exact replay after valid managed-header restoration returned its historical receipt with zero additional bytes. A changed current folder/label did not cause another delivery or attach the new label.
- Actual child-process termination after the intent's durable checkpoint, and after the adapter verified its write but before terminal creation, returned `unknown/OPERATION_INTERRUPTED` on status and replay. Every replay left note bytes unchanged. These checkpoints use journal/adapter calls in the native integration's order; they are not an instrumented production-host kill at every instruction.
- A throwing native output stream after delivery returned historical `confirmed` through status/replay with zero additional bytes. A truncated terminal returned `unknown/JOURNAL_UNAVAILABLE`, again with zero additional bytes.
- The J-01 unsigned fabricated terminal now returned `unknown/JOURNAL_UNAVAILABLE` through both status and replay. A valid signed terminal copied from another successful operation was also rejected as unknown; it could not confirm an intent for which no adapter ran. Authentication binds the terminal to its original intent (`OperationJournal.cs:138-150,168-172`).
- Removing the synthetic DPAPI key made status unknown without recreating any key; capture was rejected before delivery. A retained legacy empty reservation blocked grouped delivery as unknown. Body, URL and title-path canaries remained absent from inspected metadata.
- Journal reads/writes open the actual final object with no reparse following and validate link count (`SafeVault.cs:23-39`). The delivery retains the journal-directory ancestry guard through completion and zeroes its key on disposal (`OperationJournal.cs:44-47,95-96`). The current native exception mapping preserves unknown after adapter entry and omits current labels on historical replay (`NativeSession.cs:89-107`).

**Remaining evidence gaps / scope constraints:** real power-loss durability; faults during note/key/journal flush and readback; active rename/reparse/hardlink races; quota behavior; app-state rollback/deletion; and migration of pre-journal grouped/create operations lacking global receipts. The baseline configuration path-check/open race remains an architecture risk. Authenticated metadata does not establish a security boundary against software that already executes as the same Windows user and can invoke current-user DPAPI. A historical confirmed receipt proves the earlier verified write; it does not assert that an independently edited/deleted note still contains the capture.