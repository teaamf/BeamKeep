# BeamKeep user guide — from installation to every use case

BeamKeep saves text you select in Chrome, Edge or Brave into local Markdown notes (for example an Obsidian vault), routed by website. It is an **unsigned alpha for one Windows account**: use a test vault and synthetic text while evaluating it. Labels below are the exact words shown in the app and extension.

## 1. Install

Choose one path.

**A. Alpha installer (per user)**
1. On a fresh checkout, run `.\bootstrap.ps1` first, then build or refresh the installer with PowerShell 7 (`.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\package.ps1`, requiring Node.js `v24.16.0` and first-run NuGet network access for `NSIS-Tool 3.12.0` if `.tools\nsis\` is absent). Then run `artifacts\release\BeamKeep-Setup.exe` (note: any pre-existing 7 October `2145c81e...` installer predates November updates until `package.ps1` is re-run). It installs to `%LOCALAPPDATA%\Programs\BeamKeep`, registers the native host for Chrome and Edge, and adds Start-menu shortcuts **BeamKeep** and **Uninstall BeamKeep**. Setup refuses installation if an existing journal under `%LOCALAPPDATA%\BeamKeep\operations-v1\segments\MANIFEST.json` uses an incompatible version (`exit 14`), or if a competing native-host registration (including Path B's `register-dev-host.ps1`) already exists (`exit 10`; run `.\register-dev-host.ps1 -Unregister` before switching paths). Because executables and setup are unsigned (`NotSigned`), Windows SmartScreen may warn, and Windows 11 Smart App Control can block unsigned binaries.
2. The browser extension is not installed by setup; load it as in section 2 from the installed `Extension` folder.

**B. Developer build (from this repository, PowerShell 7 + Node.js `v24.16.0`)**
```powershell
.\bootstrap.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\build.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\test.ps1
.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\package.ps1
.\register-dev-host.ps1
```
`register-dev-host.ps1` registers `artifacts\package\BeamKeep\BeamKeep.Host.exe` for Chrome and Edge for your Windows user (and refuses to overwrite an existing installer registration; uninstall BeamKeep first if switching from Path A). Re-run `package.ps1` after source changes so the registered host is current, or launch `src\BeamKeep.App\bin\Debug\net10.0-windows\BeamKeep.App.exe` directly for workspace UI testing. Keep the repository at that path.

## 2. Load the browser extension

1. Open `chrome://extensions` (Edge: `edge://extensions`; Brave: `brave://extensions`) and turn on **Developer mode**.
2. Choose **Load unpacked** and select `extension\dist` (developer build) or the installed `Extension` folder.
3. The extension ID is fixed: `iciolpmonfkjkfafodibpelfhcjfphdg`. No ID editing is needed.
4. Pin **BeamKeep** from the puzzle-piece menu.

Brave note: the setup scripts register the native host for Chrome and Edge only, but Brave uses the Chrome registration. On 2026-11-17 in a throwaway Brave 149 profile, **Connect** showed **Connected** and a seeded popup capture verified a **New note** save + **Check last save** end to end; live right-click selection capture in Brave and Edge remain unverified.

## 3. First run of the settings app

Open **BeamKeep** from the Start menu (or `BeamKeep.App.exe`). The sidebar has **Home**, **Capture** (Quick capture), **Places**, **Rules**, **Browser** and **Help** (`Ctrl+1`–`Ctrl+6`). Home shows **Where to?** until you add a place (or a recovery banner if saved settings cannot be read). Under **How it works** it notes that each saved passage records the page's full web address, including anything after a "?".

## 4. Add a place (destination)

Open **Places** (if no places exist yet, the **Add a place** form is already open; otherwise click **Add a place**): enter a **Name** you will recognize in the browser (for example "Reading log", 1–200 characters), pick a save mode, then click **Choose folder…** (or **Choose note…** for **One note**) to select the vault and folder or note. Cancelling either picker changes nothing.

| Save mode (Place tile / Help label) | What it does | Picker steps |
|---|---|---|
| **New note** (*Create a new note*) | Each capture becomes its own Markdown note (`capture-<id>.md`) in the chosen folder. Recommended first. | Step 1 vault → Step 2 capture folder |
| **By page · Experimental** (*Group by source*) | Captures from the same page go into one BeamKeep-managed note per source. Do not edit the managed content, or further appends stop. | Step 1 vault → Step 2 capture folder |
| **One note · Experimental** (*Append to an existing note*) | Every capture is appended to the end of one existing UTF-8 `.md` note you choose, from any website. You may keep editing that note between captures. Note plus capture must fit in 16 MiB. | Step 1 vault → Step 2 existing note |

Supported: ordinary local NTFS folders. Not supported: network shares, symbolic links, junctions, cloud placeholder folders, UTF-16 or non-UTF-8 notes, notes with extra hard links.

Per place: **Use as default** (star), **Check destination** (inspects reachability and authorized identity without writing; shows `"Folder found · No write test"` or `"Note found · No write test"` for **One note**, or `"Folder replaced · Add it again"` / `"Note or folder replaced · Add it again"`, with a persisted **Last checked** timestamp), **Send test capture** / **Remove test note** (for **New note** and **By page**, writes a removable synthetic test note and shows **Remove test note** in the current window to delete only that test note), and **Remove destination** (removes the place and its website rules; notes stay where they are).

## 5. Route websites with rules

Open **Rules** (if rules already exist, click **Add rule**): enter a hostname or paste a page address in **Website** (`example.com` or `https://example.com/article`), optionally tick **Subdomains** (tooltip: *"Also match journal.example.com and other subdomains"*), choose a **Place**, and click **Add** (or **Save** when editing).
- **First match wins**, top to bottom; use **Move rule up** / **Move rule down** to set priority.
- Duplicate canonical `(host, subdomains)` rules are blocked inline before saving; overlapping rules (e.g. a subdomain rule shadowed by an earlier wildcard rule) show a non-blocking warning naming the earlier rule.
- Each rule can be toggled **On** / **Paused**, edited (**Edit rule**) or removed (**Remove rule**; notes and destinations remain).
- **Preview a website**: paste a full HTTP/HTTPS address in **Page URL** and click **Preview** to see which place it would use (clears automatically when the URL changes). Preview only; no note is saved.
- No matching rule: the default place is used; with **Ask each time** (no default) the browser asks you to choose.

Every settings change saves immediately. The **Undo** arrow (or `Ctrl+Z` when focus is outside a text box) reverses up to 20 settings changes made in this window (never notes); **Reload** (`F5`) loads saved settings and clears that history. If another settings window saved first, you are told to reload before changing anything.

## 6. Check the connection

In the desktop app, **Browser → Check browser setup** inspects per-user Chrome and Edge native-host registration (read-only) and runs a host handshake, and **Setup steps** includes a **Copy extension path** button pointing to your installed `Extension` folder or repository `extension\dist`.

In the browser, click the BeamKeep icon → **Connect**. Expected: **Connected** ("Windows companion is connected."). This proves the host answers, not that a place is writable. **Connect** remains visible after **Saved locally** and **Not saved** outcomes (hidden only during busy or uncertain states). "Not connected" means the host is not registered, the package moved, or the extension was loaded from the wrong folder.

## 7. Capture

- Select text on a normal HTTP/HTTPS page, right-click → **Save selection with BeamKeep**, or press **Ctrl+Shift+Y** (change it in the browser's shortcut settings if it conflicts).
- For text inside an embedded frame, use the right-click menu.
- Limits: up to 100,000 characters and 256 KiB of text per selection; `http`/`https` pages only.

The popup shows the result:

| Popup title | Meaning | What to do |
|---|---|---|
| **Saved locally** | The note write was flushed, read back and recorded. Sync (Obsidian Sync, OneDrive) is not checked. | Nothing. |
| **Where to?** | No rule or default matched. The time limit appears above the place buttons. | Click a place within two minutes, or **Cancel**. An expired choice needs a new selection. |
| **Not saved** | Refused before writing (for example no place configured, note busy, note too large, folder replaced). | **Details** expands automatically with the exact fix; resolve and select again. |
| **Partial save** | Writing started but did not finish. | **Details** expands automatically; open the note before capturing again. |
| **Check your note** | Outcome unknown (connection lost, timeout, interrupted). BeamKeep never retries. | **Details** expands automatically; use **Check last save**, or open the note before capturing again. |

## 8. Quick capture (without a browser)

Open **Capture** in the desktop app (`Ctrl+2`):
- Type or click **Paste from clipboard** (BeamKeep reads the clipboard only when you click that button, never in the background).
- Optionally enter a **Title (optional)** and **Source URL (optional)** (leave **Source URL** blank for clean local desktop provenance, or enter an `http://` or `https://` address to apply website rules—the field hint mentions `https://`, while the validator accepts HTTP or HTTPS; **By page** places require a Source URL).
- Leave **Place** on **Auto (rules or default)** or pick a specific place, then click **Save note**.

## 9. Recover an uncertain save

Choose **Check last save** in the popup. It sends only the last operation ID, never the passage.
- **Verified locally**: the original write happened.
- **Rejected before writing**: fix the place, then select again.
- **Partial or unknown**: inspect the note. Capturing the same text again is a new save and can duplicate it.

Works after the browser's worker restarts within the same browser session; a browser restart clears the shortcut. Details: [RECOVERY.md](production/RECOVERY.md).

## 10. Everyday use cases

- **Collect passages to sort later**: one **New note** place set as default.
- **Route by source**: places for "Research" and "News", rules `journal.example.com → Research`, `news.example.com → News`, everything else **Ask each time**.
- **Keep a running log**: a **One note** place pointing at `Projects\Research log.md`; add rules for several sites pointing to it. Headings, frontmatter, Unicode, BOM and CRLF line endings are preserved.
- **Group by page**: a **By page** place so captures from the same article collect in one note.
- **Test a rule before relying on it**: **Rules → Preview a website**.
- **Vault moved or renamed**: **Check destination** shows `"Folder replaced · Add it again"` (or `"Note or folder replaced · Add it again"` for **One note**); remove the place and add the intended folder or note again (notes are kept).

## 11. When something goes wrong

| Symptom | Fix |
|---|---|
| "Open BeamKeep for Windows and add a destination…" | Add a place (section 4). Nothing was saved. |
| Not connected | Re-run registration or the installer; load the extension from the right folder; keep the package path. |
| "Saved settings changed and can no longer be read…" | The settings file changed or broke while the window was open. Reload; if it still fails, open **Help → Recovery files** to **Restore previous settings** or **Archive unreadable settings & reset**. Nothing was overwritten. |
| Settings cannot load at start | Preserve `%LOCALAPPDATA%\BeamKeep`; open **Help → Recovery files** to restore a valid `configuration.json.previous` snapshot, archive the unreadable file to `configuration.json.corrupt-<timestamp>`, or copy a privacy-safe diagnostic summary. |
| Saves never reach the host's settings (it keeps saying "add a destination") although the app shows places | If something writes BeamKeep settings from inside a sandboxed or packaged app (for example an MSIX app), Windows may redirect `AppData\Local` into that app's private copy. Run the settings app normally from the Start menu. |
| Never delete | `%LOCALAPPDATA%\BeamKeep\operations-v1` and `append-operations`: they prevent duplicate writes. |

## 12. Update and remove

- After a source update: close the settings app (and any active native host/browser session if updating packaged binaries), run `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\build.ps1` and `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\package.ps1` (if using `register-dev-host.ps1` or `BeamKeep-Setup.exe`, `build.ps1` alone does not update the packaged `BeamKeep.Host.exe` and `BeamKeep.App.exe`; re-run `artifacts\release\BeamKeep-Setup.exe` too when using the installer), then reload the unpacked extension on the browser's extensions page.
- Remove: delete the extension in the browser; then run **Uninstall BeamKeep** (installer path) or `.\register-dev-host.ps1 -Unregister` (developer path). Settings and all notes are kept.

## Verified so far (2026-11-27)

Automated workspace checks cover Core domain, Windows integration, Extension VM/bundle, UIA name/behavioral E2E across all 6 settings pages (including Quick capture, Browser readiness, removable test capture, focus preservation, and corrupt-config recovery), Native Host stdio E2E, PS 5.1 installer preflight helpers, and Brave 149 Playwright loopback/session checks. Earlier (2026-11-17) manual browser checks verified Stable Chrome native connection and a Brave **New note** end-to-end save (via popup place choice from a seeded capture) + **Check last save**. Not yet verified: Edge, append modes from a live browser, Brave/Chrome/Edge live right-click menu capture, Narrator/DPI/contrast manual accessibility audit, and Obsidian Sync/OneDrive.
