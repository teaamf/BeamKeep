# BeamKeep hands-on scenarios — 15–16 October 2026

The owner requested use of the app in as many scenarios as possible and separately approved development-host registration and an isolated browser profile. This is first-party exploratory evidence, not independent acceptance or release qualification. Application source, acceptance tests, protocol values and persisted formats were not changed.

The desktop candidate was built from `16edfdd069098ba0bdaaed07c4b8993b2f71bf3c`. Both the actual settings executable and `BeamKeep.UiReview` were exercised; the latter runs the same `SettingsWindow` and editor against a separate synthetic store. The UI fixture and existing guarded restoration tool rebuilt with locked restores and zero warnings/errors. SDK 10.0.401, PowerShell 7.5.11 and Node v24.16.0 were observed. The fixture crash event identifies its installed WPF runtime as .NET 10.0.11; these apphost launches did not select the bundled SDK's runtime. Packaged-host probes used the existing self-contained package, whose artifact hashes are recorded below.

## Confirmed defect

**[P2] Handle malformed saved settings when an already-open window saves a change.** Location: [SettingsWindow.cs:124](../../src/BeamKeep.App/SettingsWindow.cs), called from [ConfigurationStore.cs:52](../../src/BeamKeep.Windows/ConfigurationStore.cs).

Reproduction in the isolated store:

1. Open the configured UI fixture with valid settings and three destinations.
2. Replace only its synthetic `configuration.json` with truncated JSON while the window remains open.
3. Click **Use as default** on Research log.
4. The settings process exits. Windows Application event 1026 records an unhandled `System.Text.Json.JsonReaderException`, through `ConfigurationStore.Load → Save → ConfigurationEditor.Commit → SettingsWindow.Commit`.

The save path reloads the file to compare revisions. Its parsing exception is not included in the UI's exception filter, so it terminates the WPF dispatcher instead of showing a recoverable error. Startup and explicit Reload handle the same malformed file gracefully. The fault injector restored the exact valid fixture bytes after the probe; no destination write occurred. [Crash event and stack](../../artifacts/hands-on-2026-10-15/settings-corruption-crash-events.json).

The relevant exception filter and revision-load path also exist at `df61b75`. This is a pre-existing defect, not anb introduced regression in the previously reviewed `df61b75..16edfdd` range or PR #1. No application fix was applied.

## Desktop scenario record

These are 42 grouped exploratory scenarios, with 41 passes and the one failure above. They are not unit-test counts. “Pass” supports only the stated observation. Raw accessibility observations and screenshots displayed during execution supplied the UI evidence; filesystem assertions additionally checked persisted settings and fixture restoration.

| ID | Scenario and actual observation | Result |
|---|---|---|
| D01 | Configured Home and all five navigation pages render and expose named controls. | Pass |
| D02 | New-note destination check reports **Folder found · No write test**. | Pass |
| D03 | Existing-note destination check succeeds with the same limited claim. | Pass |
| D04 | By-page destination check succeeds without claiming delivery or sync. | Pass |
| D05 | Change default, observe revision/default on disk, then Undo restores it. | Pass |
| D06 | **Ask each time** clears the default; Undo restores it. | Pass |
| D07 | `sub.x.example` matches a rule that includes subdomains. | Pass |
| D08 | `sub.y.example` does not match an exact-host rule and uses the default. | Pass |
| D09 | A `file:` preview is refused with HTTP/HTTPS guidance. | Pass |
| D10 | A wildcard hostname shows validation guidance and disables Save. | Pass |
| D11 | A credential-bearing HTTPS rule shows validation guidance and disables Save. | Pass |
| D12 | A normal uppercase-host HTTPS URL saves as its normalized hostname; Undo restores the prior rule. | Pass |
| D13 | Pause a rule, observe Paused, then Undo restores On. | Pass |
| D14 | Move a rule down, observe changed order, then Undo restores it. | Pass |
| D15 | Open removal confirmation and cancel it; the rule remains. Deletion was not confirmed. | Pass |
| D16 | A second settings window cannot overwrite a newer revision; disk retains the first save. | Pass |
| D17 | Reload refreshes the stale window to the saved configuration. | Pass |
| D18 | Stale Undo is refused with **Nothing was overwritten**; Reload clears history. | Pass |
| D19 | A blank destination name disables the folder/note picker action. | Pass |
| D20 | `Synthetic UI · café 研究` is accepted as an in-memory draft and renders correctly. | Pass |
| D21 | Selecting One note changes the action to Choose note; By page changes it to Choose folder and exposes experimental guidance. | Pass |
| D22 | Cancelling the first vault picker preserves settings revision and draft. | Pass |
| D23 | Cancelling the second existing-note picker also preserves settings revision and draft. | Pass |
| D24 | At approximately the 840×620 minimum, destination cards scroll and the add form/mode choices remain usable. | Pass |
| D25 | An exclusive lock on the synthetic existing note produces **The note is busy**. | Pass |
| D26 | Temporarily moving the synthetic destination folder produces an unavailable message. | Pass |
| D27 | A new directory at the same path produces **Folder replaced · Add it again**; restoring the original directory identity passes. | Pass |
| D28 | UTF-16 bytes in the synthetic note produce the UTF-8 guidance. | Pass |
| D29 | A synthetic note of 16 MiB + 1 byte produces the size-limit guidance. | Pass |
| D30 | A missing existing note is reported unavailable and is not recreated; restoring its original bytes passes again. | Pass |
| D31 | Actual empty first-run UI successfully authorizes a New note destination through both pickers. | Pass |
| D32 | Actual UI successfully authorizes an existing BOM/CRLF Markdown note in the test vault. No append was attempted. | Pass |
| D33 | Actual UI successfully authorizes a By page destination. | Pass |
| D34 | A new rule stays disabled until a destination is explicitly chosen; normalized hostname, subdomain choice and destination persist at revision 16. | Pass |
| D35 | With no default and no matching rule, Preview reports **Choose in browser**. This is routing preview, not a browser chooser test. | Pass |
| D36 | Restart preserves three destinations and one rule and starts with Undo disabled. | Pass |
| D37 | Malformed synthetic settings at startup produce a warning and disable the editing form. | Pass |
| D38 | Reload while the file is malformed preserves that recovery view and reports failure. | Pass |
| D39 | Restoring valid fixture bytes and pressing Reload restores the three destinations and enabled controls. | Pass |
| D40 | Malform the file after successful load, then commit a default change: uncaught parsing exception terminates the process. | **Fail — P2** |
| D41 | After guarded restoration of live settings, the actual app reopens with the original empty Home and Undo disabled. | Pass |
| D42 | Browser/Help disclosures distinguish connection from delivery, local confirmation from sync, and historical receipts from resending. | Pass |

Two small usability observations were also visible: the Home summary says `1 rules`, and an old routing-preview result remains displayed while its URL is edited until Preview is pressed again. They are separate from the confirmed crash and do not establish a failed routing decision.

## Browser and native-host evidence

The real extension loaded in a disposable **Chrome for Testing 152.0.7977.82** profile with ID `iciolpmonfkjkfafodibpelfhcjfphdg`. Its actual Connect button eventually displayed **Connected**, with **Windows companion is connected**. No extension APIs or native replies were mocked for this connection check. Some extension UI inspection used its real popup page in a browser tab, not the toolbar popup.

A synthetic local HTTP page and paragraph selection were prepared. No browser capture command was successfully exercised and **no browser-to-note save is claimed**. Computer Use first timed out on its app approval, then explicitly stopped because it could not determine the current browser URL confidently enough to enforce policy. The browser input path was not bypassed. The owned browser and loopback server were subsequently closed as cleanup.

The restricted browser initially could not reach loopback. The same fixture worked with normal Windows process access. The Playwright CLI download failed on npm DNS access; the already installed Playwright 1.62.1 runtime was used for browser page inspection instead. These setup/tool limitations are not product findings.

The unchanged `scripts/smoke-native-host.ps1` separately passed its three packaged-process assertions:

- Handshake framing and clean binary stdout.
- Clean refusal of an unapproved extension origin.
- Clean termination on truncated input without a response.

These are process probes, not browser delivery tests. [Host smoke log](../../artifacts/hands-on-2026-10-15/packaged-host-smoke.log).

Still unverified here: shortcut and selection-context-menu delivery; empty selection, textarea and password selection; iframe capture; browser chooser delivery, cancel and expiry; worker suspension/restart; browser navigation/restart; uncertain/disconnected delivery and Check last save after an actual capture; and real note writes across all three modes. No stable Chrome or Edge executable was found at the six standard machine/user installation paths checked from the real Windows user context. Stable-browser qualification, Obsidian editing/sync, OneDrive, Narrator, other DPI/contrast combinations, installers and physical filesystem faults remain separate work. The full application regression suite was not rerun during this hands-on phase; its earlier results are recorded in the preceding review/CI work.

## Restoration and retained state

- Live settings started empty at revision 12, temporarily held three synthetic destinations and one rule, and were restored to the original empty semantics at **revision 17** using the existing `GuideFixture` revision guard. The app was closed for restoration, then reopened to verify the restored state. Revision was advanced, never rolled back.
- The isolated UI store retains the original settings semantics at revision 15. Both malformed-file injectors restored its exact pre-injection bytes. Its synthetic vault inventory and SHA-256 hashes match the pre-fault snapshot; the original directory identity was restored.
- The browser vault still contains only its original Markdown fixture, with its initial SHA-256 unchanged. No capture write or append occurred.
- No replay-protection records were deleted or rolled back. No installer, ceiling benchmark, browser-profile changes outside the disposable profiles, commits, pushes, review comments or PR changes were performed in this phase.
- The approved development-host registration remains for Chrome and Edge, pointing to `artifacts/native/com.beamkeep.host.json` and the existing packaged host. It was not unregistered because an authoritative pre-registration snapshot of the real registry was not captured.
- Closed disposable profiles were retained under `artifacts/hands-on-2026-10-15/browser-profiles/`. Small browser harnesses, snapshots and screenshots remain under `output/playwright/beamkeep-2026-10-15/` as uncommitted test evidence. The original toolkit edits were preserved.

## Evidence files

- [Desktop observations](../../artifacts/hands-on-2026-10-15/desktop-observations.txt)
- [Crash event](../../artifacts/hands-on-2026-10-15/settings-corruption-crash-events.json)
- [Restoration assertions](../../artifacts/hands-on-2026-10-15/restoration-verification.json)
- [Original live settings](../../artifacts/hands-on-2026-10-15/real-configuration-before-browser.json) and [restored settings](../../artifacts/hands-on-2026-10-15/real-configuration-restored.json)
- [Tested artifact hashes](../../artifacts/hands-on-2026-10-15/tested-artifact-hashes.json) and [tool versions](../../artifacts/hands-on-2026-10-15/tool-versions.json)
- [Stable-browser availability](../../artifacts/hands-on-2026-10-15/stable-browser-availability.json) and [retained development-host registration](../../artifacts/hands-on-2026-10-15/development-host-registration-after.json)
- [Browser observations](../../output/playwright/beamkeep-2026-10-15/browser-observations.jsonl) and [last browser screenshot](../../output/playwright/beamkeep-2026-10-15/last-browser-state.png)

Follow-up browser inventory exposed only the Codex in-app browser and MCP Apps, with no connected Chrome/Edge session or tab. Those surfaces do not expose the disposable extension browser used above. Live settings were rechecked at restored revision 17 with zero destinations/rules, and isolated fixture bytes still match the pre-injection snapshot.

The desktop defect needs separately scoped implementation and regression coverage. Browser capture work is blocked pending a suitable Chrome/Edge surface whose URL the tool can verify. No release or independent-acceptance status is advanced by this report.
