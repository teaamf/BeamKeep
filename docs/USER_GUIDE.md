# BeamKeep user guide — from installation to every use case

BeamKeep saves text you select in Chrome, Edge or Brave into local Markdown notes (for example an Obsidian vault), routed by website. It is an **unsigned alpha for one Windows account**: use a test vault and synthetic text while evaluating it. Labels below are the exact words shown in the app and extension.

## 1. Install

Choose one path.

**A. Alpha installer (per user)**
1. Run `artifacts\release\BeamKeep-Setup.exe` (built by `.\package.ps1`). It installs to `%LOCALAPPDATA%\Programs\BeamKeep`, registers the native host for Chrome and Edge, and adds Start-menu shortcuts **BeamKeep** and **Uninstall BeamKeep**.
2. The browser extension is not installed by setup; load it as in step 2 from the installed `Extension` folder.

**B. Developer build (from this repository, PowerShell 7)**
```powershell
.\bootstrap.ps1
.\build.ps1
.\test.ps1
.\package.ps1
.\register-dev-host.ps1
```
`register-dev-host.ps1` registers `artifacts\package\BeamKeep\BeamKeep.Host.exe` for Chrome and Edge for your Windows user. Keep the repository at that path.

## 2. Load the browser extension

1. Open `chrome://extensions` (Edge: Manage extensions; Brave: `brave://extensions`) and turn on **Developer mode**.
2. Choose **Load unpacked** and select `extension\dist` (developer build) or the installed `Extension` folder.
3. The extension ID is fixed: `iciolpmonfkjkfafodibpelfhcjfphdg`. No ID editing is needed.
4. Pin **BeamKeep** from the puzzle-piece menu.

Brave note: the setup scripts register the native host for Chrome and Edge only, but Brave uses the Chrome registration. On 2026-11-17 the extension loaded in Brave and **Connect** showed **Connected**. A confirmed note save from Brave has not been tested yet.

## 3. First run of the settings app

Open **BeamKeep** from the Start menu (or `BeamKeep.App.exe`). The sidebar has **Home**, **Places**, **Rules**, **Browser** and **Help**. Home shows **Where to?** until you add a place. Under **How it works** it notes that each saved passage records the page's full web address, including anything after a "?".

## 4. Add a place (destination)

**Places → Add a place**: enter a name you will recognize in the browser (for example "Reading log", 1–200 characters), pick a save mode, then choose the vault and folder or note. Cancelling either picker changes nothing.

| Save mode | What it does | Picker steps |
|---|---|---|
| **New note** | Each capture becomes its own Markdown note (`capture-<id>.md`) in the chosen folder. Recommended first. | Step 1 vault → Step 2 capture folder |
| **By page · Experimental** | Captures from the same page go into one BeamKeep-managed note per source. Do not edit the managed content, or further appends stop. | Step 1 vault → Step 2 capture folder |
| **One note · Experimental** | Every capture is appended to the end of one existing UTF-8 `.md` note you choose, from any website. You may keep editing that note between captures. Note plus capture must fit in 16 MiB. | Step 1 vault → Step 2 existing note |

Supported: ordinary local NTFS folders. Not supported: network shares, symbolic links, junctions, cloud placeholder folders, UTF-16 or non-UTF-8 notes, notes with extra hard links.

Per place: **Use as default** (star), **Check destination** (checks the folder is reachable and still the authorized one; shows "Folder found · No write test" or "Folder replaced · Add it again"; it writes nothing), **Remove destination** (removes the place and its website rules; notes stay where they are).

## 5. Route websites with rules

**Rules → Add a website rule**: enter a hostname or paste a page address (`example.com` or `https://example.com/article`), optionally tick **Also match … subdomains**, choose a place, **Add rule**.
- **First match wins**, top to bottom; use **Move rule up/down** to set priority.
- Each rule can be **Paused** or enabled, edited or removed (notes and destinations remain).
- **Preview a website**: paste a full HTTP/HTTPS address to see which place it would use. Preview only; no note is saved.
- No matching rule: the default place is used; with **Ask each time** (no default) the browser asks you to choose.

Every settings change saves immediately. The **Undo** arrow reverses up to 20 changes made in this window (never notes); **Reload** loads saved settings and clears that history. If another settings window saved first, you are told to reload before changing anything.

## 6. Check the connection

Click the BeamKeep icon → **Connect**. Expected: **Connected** ("Windows companion is connected."). This proves the host answers, not that a place is writable. "Not connected" means the host is not registered, the package moved, or the extension was loaded from the wrong folder.

## 7. Capture

- Select text on a normal HTTP/HTTPS page, right-click → **Save selection with BeamKeep**, or press **Ctrl+Shift+Y** (change it in the browser's shortcut settings if it conflicts).
- For text inside an embedded frame, use the right-click menu.
- Limits: up to 100,000 characters and 256 KiB of text per selection; `http`/`https` pages only.

The popup shows the result:

| Popup title | Meaning | What to do |
|---|---|---|
| **Saved locally** | The note write was flushed, read back and recorded. Sync (Obsidian Sync, OneDrive) is not checked. | Nothing. |
| **Where to?** | No rule or default matched. | Click a place within two minutes, or **Cancel**. An expired choice needs a new selection. |
| **Not saved** | Refused before writing (for example no place configured, note busy, note too large, folder replaced). | Open **Details** for the exact fix, then select again. |
| **Partial save** | Writing started but did not finish. | Open the note before capturing again. |
| **Check your note** | Outcome unknown (connection lost, timeout, interrupted). BeamKeep never retries. | Use **Check last save**, or open the note before capturing again. |

## 8. Recover an uncertain save

Choose **Check last save** in the popup. It sends only the last operation ID, never the passage.
- **Verified locally**: the original write happened.
- **Rejected before writing**: fix the place, then select again.
- **Partial or unknown**: inspect the note. Capturing the same text again is a new save and can duplicate it.

Works after the browser's worker restarts within the same browser session; a browser restart clears the shortcut. Details: [RECOVERY.md](production/RECOVERY.md).

## 9. Everyday use cases

- **Collect passages to sort later**: one **New note** place set as default.
- **Route by source**: places for "Research" and "News", rules `journal.example.com → Research`, `news.example.com → News`, everything else **Ask each time**.
- **Keep a running log**: a **One note** place pointing at `Projects\Research log.md`; add rules for several sites pointing to it. Headings, frontmatter, Unicode, BOM and CRLF line endings are preserved.
- **Group by page**: a **By page** place so captures from the same article collect in one note.
- **Test a rule before relying on it**: **Rules → Preview a website**.
- **Vault moved or renamed**: **Check destination** shows "Folder replaced"; remove the place and add the intended folder again (notes are kept).

## 10. When something goes wrong

| Symptom | Fix |
|---|---|
| "Open BeamKeep for Windows and add a destination…" | Add a place (section 4). Nothing was saved. |
| Not connected | Re-run registration or the installer; load the extension from the right folder; keep the package path. |
| "Saved settings changed and can no longer be read…" | The settings file changed or broke while the window was open. Reload; if it still fails, see Help → Recovery files. Nothing was overwritten. |
| Settings cannot load at start | Keep `%LOCALAPPDATA%\BeamKeep` as is; a `configuration.json.previous` snapshot may exist. No automatic restore. |
| Saves never reach the host's settings (it keeps saying "add a destination") although the app shows places | If something writes BeamKeep settings from inside a sandboxed or packaged app (for example an MSIX app), Windows may redirect `AppData\Local` into that app's private copy. Run the settings app normally from the Start menu. |
| Never delete | `%LOCALAPPDATA%\BeamKeep\operations-v1` and `append-operations`: they prevent duplicate writes. |

## 11. Update and remove

- After a source update: rebuild, then reload the extension on the browser's extensions page. Close the settings app before repackaging.
- Remove: delete the extension in the browser; then run **Uninstall BeamKeep** (installer path) or `.\register-dev-host.ps1 -Unregister` (developer path). Settings and all notes are kept.

## Verified so far (2026-11-17)

Stable Chrome: connection through the native host and a setup-guidance capture that wrote nothing. Brave: extension loads, **Connect** reaches the Windows host through the Chrome registration, and worker restart, cancel, interrupted-save and expiry scenarios pass. Brave, end to end: a capture sent through the extension and native host to a **New note** place showed **Saved locally**, wrote the expected note, and **Check last save** reported it verified locally. Not yet verified: Edge, the append modes from a browser, Obsidian Sync/OneDrive.
