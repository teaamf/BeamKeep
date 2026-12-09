# Install and use BeamKeep on Chromium

BeamKeep uses a Windows companion and a browser extension. This walkthrough is for the unsigned Windows 11 x64 alpha using a dedicated local NTFS test vault. The video combines illustrated setup instructions, rendered interface examples and excerpts from earlier synthetic research captures made with the development extension and native host.

## Video sequence

| Chapter | What to do |
|---|---|
| 0:00 · Install the companion | Use the matching alpha `BeamKeep-Setup.exe` from a trusted source, or build it using the User Guide. Run it as your Windows user. The default install location is `%LOCALAPPDATA%\Programs\BeamKeep`. Windows may block unsigned software. |
| 0:18 · Load the extension | Open `chrome://extensions` in Chrome or `edge://extensions` in Edge. Enable **Developer mode** and select **Load unpacked**. Select the installed `Extension` folder. For the developer registration path, select the checkout's built `extension\dist` folder instead. Pin **BeamKeep** from the Extensions menu. |
| 0:38 · Configure and connect | In BeamKeep for Windows open **Places**, add **New note** and choose the vault and capture folder. Set it as default or leave **Ask each time**. Use **Browser → Copy extension path** to locate the extension folder. Open the browser popup and select **Connect**. |
| 0:55 · Save and verify | Select a synthetic passage on an HTTP or HTTPS page. Right-click and choose **Save selection with BeamKeep**, or use the capture shortcut shown in the popup. The suggested shortcut is `Ctrl+Shift+Y`. Open the popup and confirm **Saved locally**, then read the Markdown note and confirm passage, source and timestamp. |
| 1:32 · Route and choose | Use **Rules → Preview a website** to check where a matching source will go. Unmatched sites use the default or ask for a place. The video then shows an earlier chooser and note readback in Obsidian. |
| 2:18 · Recover and continue | For **Check your note** or **Partial save**, inspect the note and use **Check last save** to look up evidence. Use **New note** for clippings, **By page** for a managed note per article, **One note** for a running log, or Windows **Capture** for typed or pasted text. Both append modes are experimental. |

Full steps and compatibility details are available in the [User Guide](USER_GUIDE.md). The browser controls are documented by [Chrome for Developers](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world#load-unpacked) and [Microsoft Edge Developer documentation](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading).

If you use Brave, open `brave://extensions` for the **Developer mode** and **Load unpacked** step. Brave uses the Chrome-compatible host registration. The live Brave check verified both capture gestures and the local receipt through the packaged host.
