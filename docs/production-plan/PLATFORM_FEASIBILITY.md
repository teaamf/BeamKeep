# Platform feasibility

## Feature matrix

| User action | Windows/browser capability | Feasibility | V1 |
|---|---|---|---|
| Right-click selected text in Chrome/Edge | MV3 contextMenus click event, Native Messaging | High, but verify exact stable browser and installed extension origin | Yes |
| Browser shortcut | MV3 commands + explicit active-tab access | High; collision and browser settings UX apply | Yes |
| Capture from browser without opening settings | Native host launched by browser | High; request/response only, provided host registration and extension IDs match | Yes |
| Arbitrary app selected text and right-click | No universal documented Win32 selected-text API; shell context menu only applies to shell objects | Not a safe universal feature | No |
| Explicit clipboard capture | Windows clipboard APIs; reading after a user action is feasible | Feasible later with explicit hotkey and no listener/polling | No |
| Windows Share receives from apps | Share Target contract, package identity required | Feasible later, but requires packaging/activation work and source-app support | No |
| Explorer file action | IExplorerCommand/Shell integration, package identity for packaged route | Feasible for Explorer files, not general selected text | No |
| Global Windows hotkey | RegisterHotKey in a running process; collisions possible | Feasible later with a resident per-user app, not needed for browser V1 | No |
| Obsidian destination | Direct vault file write, official URI, official CLI, or plugin API | Multiple real options; compare on live system before choice | Yes, one create path |
| Obsidian Sync | External sync sees vault changes according to provider behavior | Unknown for BeamKeep's write and concurrency pattern | Must test; don't claim until passed |
| OneDrive | Cloud Files placeholders/reparse states affect file operations | Current writer intentionally refuses all reparse points | Must test separately; no broad support claim |
| Network API destination | Per-adapter HTTP and OAuth feasible | Architecturally plausible, outside first feature | No |

## Process topology recommendation

WPF owns settings, authorization, and the visible test-destination flow. The browser starts a short-lived native host; the host reads settings, verifies that request metadata is structurally valid, applies a deterministic route and calls one delivery implementation. The host closes when the Native Messaging channel closes. A shared .NET library carries immutable domain contracts and pure route/render code; it does not require a broker process.

If later Windows Share, explicit global hotkey, or queued delivery needs a persistent process, measure that concrete requirement and add an optional per-user broker as a separate decision. Do not start a service, daemon, localhost server, or driver to solve hypothetical future work.

## Browser permissions and capture context

Begin with current permissions contextMenus, nativeMessaging, activeTab, and scripting, then prove each one is required by the final action path. Context menu invocation provides selection context; browser commands may need a one-time script execution to read the active selection. Do not request all-URLs host permissions or persistent content scripts. Restricted browser pages may be uncapturable; explain that to the user instead of broadening access. [R03-R08]

Treat title, selection, and URL as browser-observed/untrusted metadata. Page URL is useful for routing but can contain sensitive query values; retain full URL only as note provenance when user consent and product behavior warrant it. Diagnostics must omit it. A URL that does not parse into supported HTTP(S) is rejected from routing rather than treated as a path.

## Windows-native integrations

Windows Share target receiving needs identity; full MSIX or sparse/external-location packaging is a future branch. WPF can share outward via interop, but that does not make it a receive target. Explorer commands operate on Shell-selected files, not arbitrary text selection. The credible future fallback is an explicit clipboard hotkey (with clipboard read only after invocation), followed by Windows Share where source apps expose it. Do not scrape other applications or inject global UI. [R17-R22]

## Feasibility result

All selected platform primitives exist in official documentation. Real platform flow remains unproven. Stage 1 in [PLAN.md](PLAN.md) is therefore mandatory before architecture freeze.
