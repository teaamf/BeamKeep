# BeamKeep

Save selected web text as local Markdown on Windows 11 x64.

[Watch the setup and capture demo](https://github.com/teaamf/BeamKeep/releases/download/alpha-review-2026-12-09/BeamKeep-Chromium-install-and-use.mp4)

1. From the repo folder, use PowerShell 7.5+ and Node.js 24.16.0. Run `.\bootstrap.ps1` then `.\package.ps1`. Open `artifacts\release\BeamKeep-Setup.exe` (unsigned alpha).
2. In BeamKeep, open **Places** and add a **New note** folder.
3. In Brave, open `brave://extensions`. Turn on **Developer mode**, choose **Load unpacked**, and select `%LOCALAPPDATA%\Programs\BeamKeep\Extension`.
4. Select text on a web page, right-click, and choose **Save selection with BeamKeep**.
