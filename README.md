# BeamKeep

Installed Windows research capture and routing. Chrome/Edge are capture adapters; local Markdown is the first destination format, including Obsidian vaults. This is an unsigned developer build, not a released product. See the [production plan](docs/production-plan/PLAN.md) for architecture, feasibility blockers, and staged release criteria, the [latest scenario run log](docs/SCENARIO_RUN_LOG.md), and [engineering status](docs/STATUS.md) for tested behavior and open work. Contributors and agents should start with the [handoff](docs/HANDOFF.md) and the [requirements ledger](docs/REQUIREMENTS_LEDGER.md).

The 3 October hardening adds authenticated local recovery for every write mode and **Check last save** in the extension. See [recovery instructions](docs/production/RECOVERY.md), [independent browser audit](docs/production/BROWSER_AUDIT.md), [boundary audit](docs/production/BOUNDARY_AUDIT.md), and [release gates](docs/production/RELEASE_GATES.md). The illustrated guide records the 2 October UI; recovery instructions describe the newer behavior.

The 5 October interface uses a selection → place → note diagram, visual save choices, compact website routes and expandable details. See the [illustrated UI update](output/ui/BeamKeep-Visual-Guide.html), [design decisions](docs/design-review/VISUAL_SIMPLIFICATION.md), and [private beta qualification milestone](docs/production/PRIVATE_BETA_CANDIDATE.md). This is still an unsigned, unqualified local build.

**New here?** The [user guide](docs/USER_GUIDE.md) walks from installation through every everyday use case, save result and recovery step, using the exact labels in the app and extension.

## Build and check

Use PowerShell 7 on Windows 11 x64 with Node/npm installed. Run these commands from the repository directory:

```powershell
.\bootstrap.ps1
.\build.ps1
.\test.ps1
.\package.ps1
.\scripts\verify-package.ps1
.\scripts\smoke-native-host.ps1
.\scripts\verify-release.ps1 -Stage alpha
```

Bootstrap downloads the pinned .NET SDK into `.tools`. Build installs locked extension dependencies and compiles the application and extension. Packaging creates `artifacts\package\BeamKeep`. The verifier checks package file integrity; it does not establish release approval or signing. The native smoke test checks the executable's binary handshake and rejection behavior, not browser integration.

## Set up developer browser capture

1. Run `.\register-dev-host.ps1` from the repository directory. This registers the packaged host for the current Windows user in Chrome and Edge. Keep this repository and package at their registered paths.
2. Open `artifacts\package\BeamKeep\BeamKeep.App.exe`. In **Places**, add a place, enter a name and choose a save mode. **New note** and **By page** authorize a folder inside your test vault. **One note** lets you choose a vault and an existing UTF-8 `.md` note inside it. Append modes are experimental during active editing or sync. This developer adapter accepts ordinary local NTFS files/folders, not links or cloud placeholders.
3. Set a default destination or add domain rules. Rules are evaluated from top to bottom; the first enabled match wins. Without a match or default, capture asks for a destination.
4. In Chrome open `chrome://extensions`; in Edge open Manage extensions. Enable Developer mode, choose Load unpacked, and select this repository's `extension\dist` directory. The built extension has a fixed development ID matching the registration script; no manual ID substitution is needed. These are the documented [Chrome](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world#load-unpacked) and [Edge](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading) development installation flows.
5. Open BeamKeep's extension popup and check the Windows connection. A successful connection check proves the host can answer, not that a destination is writable.
6. On an ordinary HTTP/HTTPS webpage, select a short test passage and choose **Save selection with BeamKeep** from the right-click menu. The default browser command is Ctrl+Shift+Y; browser shortcut conflicts may require changing its assignment. For text inside an embedded frame, use the selection context menu.
7. Verify the new or appended Markdown content in the authorized folder. Existing-note destinations append to the chosen note regardless of source, preserving its text; you can edit that note between captures. Append-per-source still requires its BeamKeep-managed content to stay unchanged. A confirmed receipt means a verified local file write. It does not confirm Obsidian Sync or OneDrive upload.

The synthetic Chrome for Testing recording demonstrated real local note creation and append. Chrome/Edge stable qualification and Obsidian/sync compatibility remain unverified. Use synthetic test content and a dedicated test vault while validating this developer build.

## Settings and the illustrated guide

The desktop app has five pages: Home, Places, Rules, Browser and Help. Places holds your destinations. Rules supports inline editing, pausing, priority changes, and an expandable routing preview that does not write a note. Enter a hostname or paste an HTTP/HTTPS page address. Changes save immediately; the Undo arrow reverses up to 20 settings changes in the current window, without deleting or undoing notes. The Reload arrow loads saved settings and clears that undo history. Hover over an icon for its action name.

The complete assessment of the four supplied advice documents is in [the tip-by-tip review](docs/design-review/TIP_REVIEW.md). The illustrated feature guide is generated by `scripts/build-feature-guide.py`; its PDF and self-contained HTML are under `output/pdf`.

## Failures and recovery

- **No destination:** add one in the desktop app, then select the passage again.
- **Host unavailable:** confirm that packaging and registration completed, the package has not moved, and the extension was loaded from `extension\dist`.
- **Unknown or partial save:** choose **Check last save** to read historical local evidence without sending the passage again. If it stays uncertain, inspect the destination before capturing again. BeamKeep never automatically retries a delivery.
- **Folder replaced or unavailable:** use Check destination in the desktop app. This checks reachability and identity, not write access or remote sync. Reauthorize a replaced folder by removing its destination and adding the intended folder again; removing a destination preserves notes.
- **Settings cannot load:** preserve `%LOCALAPPDATA%\BeamKeep` while investigating. Do not replace it with an empty configuration. A `.previous` snapshot may exist; automatic restoration is not implemented.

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

The script removes only registrations pointing to this checkout. It retains settings and all notes. An unsigned alpha per-user installer is available at `artifacts\release\BeamKeep-Setup.exe`; it still requires a manual unpacked-extension install and is not a public production release.

