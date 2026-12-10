# BeamKeep

Installed Windows research capture and routing. Chrome/Edge are capture adapters; local Markdown is the first destination format, including Obsidian vaults. This is an unsigned developer build, not a released product. See the [production plan](docs/production-plan/PLAN.md) for architecture, feasibility blockers, and staged release criteria, the [latest scenario run log](docs/SCENARIO_RUN_LOG.md), and [engineering status](docs/STATUS.md) for tested behavior and open work. Contributors and agents should start with the [handoff](docs/HANDOFF.md) and the [requirements ledger](docs/REQUIREMENTS_LEDGER.md).

The desktop app has six pages (**Home**, **Capture**, **Places**, **Rules**, **Browser**, **Help**) supporting Quick Capture, **Check browser setup**, **Send test capture** / **Remove test note**, authenticated local recovery across all write modes (`.previous` restore/archive + **Check last save**), and privacy-safe allowlist diagnostics. See the [visual guide](output/ui/BeamKeep-Visual-Guide.html), [design decisions](docs/design-review/VISUAL_SIMPLIFICATION.md), [recovery instructions](docs/production/RECOVERY.md), and [release gates](docs/production/RELEASE_GATES.md).

Earlier milestones established the 3 October authenticated journal/recovery hardening ([independent browser audit](docs/production/BROWSER_AUDIT.md), [boundary audit](docs/production/BOUNDARY_AUDIT.md)) and the 5 October selection → place → note diagram ([private beta qualification milestone](docs/production/PRIVATE_BETA_CANDIDATE.md)). This is still an unsigned, unqualified local build.

**New here?** The [user guide](docs/USER_GUIDE.md) walks from installation through everyday use cases, save results and recovery. The [Chromium walkthrough](docs/INSTALLATION_WALKTHROUGH.md) covers loading the unpacked extension, connecting the companion and verifying a note.

## Build and check

Use PowerShell 7 on Windows 11 x64 with Node.js `v24.16.0` (bundled PowerShell `7.5.11` is present in this checkout at `.\.tools\pwsh\pwsh.exe`; `.tools\` is gitignored and `bootstrap.ps1` installs only `.tools\dotnet\`, so fresh clones require system `pwsh` 7.5+ or copying `.tools\pwsh\`). Run these commands from the repository directory:

```powershell
.\bootstrap.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\build.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\test.ps1
powershell.exe -NoLogo -NoProfile -File .\scripts\test-installer-helpers.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\smoke-native-host.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\check-uia-names.ps1 -Mode configured
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\check-uia-names.ps1 -Mode empty
.\.tools\dotnet\dotnet.exe restore .\tests\BeamKeep.E2E.UiaTests\BeamKeep.E2E.UiaTests.csproj -r win-x64 --locked-mode --nologo
.\.tools\dotnet\dotnet.exe run --project .\tests\BeamKeep.E2E.UiaTests\BeamKeep.E2E.UiaTests.csproj -r win-x64 --no-restore
node .\scripts\smoke-browser-session.mjs
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-release.ps1 -SelfTest
```

To rebuild the self-contained package and per-user installer under `artifacts\package\BeamKeep` and `artifacts\release\BeamKeep-Setup.exe`:

```powershell
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\package.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-package.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\verify-release.ps1 -Stage alpha -NoReport
```

Bootstrap downloads the pinned .NET SDK from `global.json` into `.tools`. Build installs locked extension dependencies (`extension\node_modules\`) and compiles the application and extension (`extension\dist\`). `scripts\test-installer-helpers.ps1` exercises Windows PowerShell 5.1 junction and file-lock checks. Packaging requires Node.js `v24.16.0`, PowerShell 7, NuGet network access on first run (if `.tools\nsis\packages\nsis-tool\3.12.0\` is absent) so `scripts\get-nsis.ps1` can restore and verify `NSIS-Tool 3.12.0`, and no leftover `.BeamKeep.previous` / `.BeamKeep-Setup.previous.exe` recovery backups in `artifacts\`; it creates `artifacts\package\BeamKeep` plus `artifacts\release\BeamKeep-Setup.exe`. The verifier checks package file integrity; it does not establish release approval or signing. `smoke-native-host.ps1` tests the host's binary framing, `--data-dir`/`BEAMKEEP_DATA_DIR` isolation, `destinations`, `capture`, and `status` round-trips, while `smoke-browser-session.mjs` requires `build.ps1` (`extension\node_modules\esbuild` and `extension\dist\`), Playwright (`playwright`, `playwright-core`, or `BEAMKEEP_PLAYWRIGHT_MODULE`), and Brave or Chrome for Testing (`BEAMKEEP_TEST_CHROME` or `.tools\chrome\chrome-win64\chrome.exe`) to exercise extension worker lifecycle and loopback DOM extraction in an isolated throwaway browser profile. All executables and installers (`BeamKeep-Setup.exe`, `BeamKeep.App.exe`, `BeamKeep.Host.exe`, and local test binaries) are unsigned (`Authenticode: NotSigned`): Windows SmartScreen may warn, and Windows 11 Smart App Control (`VerifiedAndReputablePolicyState = 1`) can block running unsigned local binaries.

## Set up developer browser capture

1. On a fresh checkout (where `artifacts\package\BeamKeep\` does not exist) or whenever source files have changed since the last `package.ps1` run (any pre-existing 7 October 2026 `2145c81e...` artifact predates subsequent commits and November updates), run `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\package.ps1` first so `artifacts\package\BeamKeep\BeamKeep.Host.exe` matches your working tree. Then run `.\register-dev-host.ps1` from the repository directory to register that packaged host for the current Windows user in Chrome and Edge (Brave reads Chrome's per-user registration). `register-dev-host.ps1` refuses to overwrite a competing host registration (for example from `BeamKeep-Setup.exe`), so uninstall any existing installer build before switching to developer registration. Keep this repository and package at their registered paths.
2. Open `src\BeamKeep.App\bin\Debug\net10.0-windows\BeamKeep.App.exe` (for direct workspace Debug runs) or `artifacts\package\BeamKeep\BeamKeep.App.exe` (after re-running `package.ps1`). In **Places**, add a place, enter a name and choose a save mode. **New note** and **By page** authorize a folder inside your test vault. **One note** lets you choose a vault and an existing UTF-8 `.md` note inside it. Append modes are experimental during active editing or sync. This developer adapter accepts ordinary local NTFS files/folders, not links or cloud placeholders. You can verify reachability with **Check destination** (persists `Last checked` timestamps) and, for **New note** and **By page** places, write/remove a synthetic check file with **Send test capture** / **Remove test note** (**One note** appends to your existing file; use **Check destination** instead).
3. Set a default destination or add domain rules. Rules are evaluated from top to bottom; the first enabled match wins. Without a match or default, capture asks for a destination.
4. In Chrome open `chrome://extensions`; in Edge open `edge://extensions` (Brave: `brave://extensions`). Enable Developer mode, choose Load unpacked, and select this repository's `extension\dist` directory. The built extension has a fixed development ID matching the registration script; no manual ID substitution is needed. These are the documented [Chrome](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world#load-unpacked) and [Edge](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading) development installation flows.
5. Open BeamKeep's extension popup and click **Connect** to check the Windows connection. A successful connection check proves the host can answer, not that a destination is writable.
6. On an HTTP or HTTPS webpage, select a short test passage and choose **Save selection with BeamKeep** from the right-click menu, or use the capture shortcut shown in the popup. The suggested shortcut is Ctrl+Shift+Y. For text inside an embedded frame, use the selection context menu.
   If BeamKeep asks for a place, Tab to the destinations and use the Up or Down arrow to focus a destination. Press Enter to save there or Escape to discard the selection.
7. Verify the new or appended Markdown content in the authorized folder. Existing-note destinations append to the chosen note regardless of source, preserving its text; you can edit that note between captures. Append-per-source still requires its BeamKeep-managed content to stay unchanged. A confirmed receipt means a verified local file write. It does not confirm Obsidian Sync or OneDrive upload.

The installed Brave check verified both capture gestures, the chooser, a new Markdown note and the local receipt. Stable Chrome/Edge qualification and Obsidian Sync compatibility remain open. Use synthetic test content and a dedicated test vault while evaluating this developer build.

## Settings and the illustrated guide

The desktop app has six pages: **Home**, **Capture** (Quick capture), **Places**, **Rules**, **Browser** and **Help** (`Ctrl+1`–`Ctrl+6`). **Capture** saves clipboard or typed passages directly from Windows without a browser (clipboard text is read only when you click **Paste from clipboard**). **Places** holds your destinations, persisted **Last checked** timestamps, and **Send test capture** / **Remove test note**. **Rules** blocks exact duplicate predicates, warns on overlapping rules, and supports inline editing, pausing, priority changes, and an expandable routing preview (clears on URL edit) that does not write a note. **Browser** runs an in-app read-only Chrome/Edge readiness check (**Check browser setup**) and copies the extension folder path. Changes save immediately; the **Undo** arrow (or `Ctrl+Z` when focus is outside a text box) reverses up to 20 settings changes in the current window, without deleting or undoing notes. The **Reload** arrow (`F5`) loads saved settings and clears that undo history. Hover over an icon for its action name.

The complete assessment of the four supplied advice documents is in [the tip-by-tip review](docs/design-review/TIP_REVIEW.md). The illustrated feature guide (`output/pdf`) records the earlier October 5-page UI before **Capture** and browser readiness checks were added, while the [visual guide](output/ui/BeamKeep-Visual-Guide.html) is updated for the current 6-page UI; see [the redesign and workflow assessment](docs/audits/REDESIGN_AND_WORKFLOW_ASSESSMENT_2026-11-27.md) for the current audit.

## Failures and recovery

- **No destination:** add one in the desktop app, then select the passage again.
- **Host unavailable:** confirm that packaging and registration completed, the package has not moved, and the extension was loaded from `extension\dist` (developer build) or `Extension` (installed package).
- **Unknown or partial save:** choose **Check last save** to read historical local evidence without sending the passage again. The extension popup expands **Details** automatically on `rejected`, `unknown`, and `partial` states. If it stays uncertain, inspect the destination before capturing again. BeamKeep never automatically retries a delivery.
- **Folder replaced or unavailable:** use **Check destination** in the desktop app. This checks reachability and identity, not write access or remote sync. Reauthorize a replaced folder by removing its destination and adding the intended folder again; removing a destination preserves notes.
- **Settings cannot load:** preserve `%LOCALAPPDATA%\BeamKeep` while investigating. Do not replace it silently with an empty configuration. In **Help → Recovery files**, you can inspect a `.previous` snapshot and explicitly **Restore previous settings** or **Archive unreadable settings & reset** (moving the unreadable file to `configuration.json.corrupt-<timestamp>`), or **Copy diagnostic summary** (privacy-safe allowlist telemetry only).

## Route research into an existing note

Choose **Places → Add a place → One note**, enter a name (for example, Research log), then choose your vault and `Projects\Research log.md`. This append mode remains experimental during active editing or sync. Add rules for source X and source Y pointing to that place, or star it as the default. Both websites' selections go to the end of that one note, with source links and capture timestamps. Existing headings, frontmatter, Unicode text and UTF-8 BOM bytes are preserved. New blocks follow CRLF when the existing note uses CRLF. The whole note, including the new capture, must fit within 16 MiB.

The selected filename is authorized within the pinned vault/folder. Ordinary editor saves that replace the file at that name are accepted after fresh safety checks. Renaming, moving or deleting the note requires choosing it again; BeamKeep never recreates a missing existing-note destination. Concurrent writers either finish with a verified receipt or receive a busy rejection. Files with hardlinks or reparse points are refused.

All native write modes now create authenticated metadata-only intent/terminal records in `%LOCALAPPDATA%\BeamKeep\operations-v1`. The current-user DPAPI-protected key supplies request and receipt HMACs. Same-ID replay returns historical evidence without another write; changed content/source/destination is rejected. Existing-note `append-operations` reservations are also retained for older operations. Preserve both directories: removing or rolling back trusted state removes replay protection. The journal stops new delivery at 50,000 records rather than expiring replay protection. Inspect unknown/partial saves before a new capture. Active-editor append, physical power loss, disk-full and sync compatibility remain unqualified; append modes are experimental in those environments.

Pending destination choices survive worker suspension in browser session memory for up to two minutes of eligibility. Browser restart or extension reload discards them. An interrupted save is never automatically retried. See [the review and data-retention notes](docs/REVIEW_REBUILD_2026-10-02.md). If another settings window saves first, reload saved settings before applying your change.

After source changes, rebuild the extension and reload it on the browser's Extensions page. Close the desktop app before repackaging its binaries.

## Remove developer integration

Remove the extension using the browser's extension manager, then run:

```powershell
.\register-dev-host.ps1 -Unregister
```

The script removes only registrations pointing to this checkout. It retains settings and all notes. An unsigned alpha per-user installer is available at `artifacts\release\BeamKeep-Setup.exe` (built by `package.ps1`; any pre-existing 7 October 2026 artifact `2145c81e...` predates the November Quick Capture, `longPathAware`, and journal-v2 downgrade guard (`exit 14`) changes until `package.ps1` is re-run). Setup still requires a manual unpacked-extension install from the installed `Extension` directory and is not a public production release.

