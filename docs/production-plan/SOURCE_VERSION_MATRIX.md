# Source and version matrix

Revalidate this matrix at architecture freeze. Version ranges are compatibility targets, not a promise to support every past build.

| Component | Target | Current repository evidence | Freeze-time requirement |
|---|---|---|---|
| Windows | Windows 11 x64, standard user | NSIS per-user install and WPF app exist. Installer lifecycle smoke passed under the current user. | Record exact Windows editions/builds tested; include clean standard-user install and uninstall. Defer Windows 10 and ARM64. |
| .NET | .NET 10 LTS, self-contained Windows x64 publish | global.json pins SDK 10.0.401 with rollForward disabled; package is self-contained. | Update only to a currently supported servicing SDK after all tests pass; record runtime and SDK patch in release metadata. [R16] |
| WPF | .NET WPF; standard controls preferred | Settings window and destination editor exist. Runtime WPF UX and UIA audit are pending. | Validate keyboard navigation, DPI, high contrast, UI Automation names, focus, and standard-user activation. [R25] |
| Chrome | Current stable desktop, MV3 | Extension manifest declares MV3, contextMenus, nativeMessaging, activeTab, scripting and command Ctrl+Shift+Y. Live browser flow unverified. | Test actual stable release and published/private extension ID registration. Recheck API and store rules. [R01,R03-R07] |
| Edge | Current stable desktop, MV3 | Host manifest registration includes Edge paths and installer handles registration ownership. Live flow unverified. | Test actual Edge stable separately; verify extension identity and all used APIs. [R02,R08] |
| Extension | TypeScript, MV3, bundled module service worker | TypeScript/esbuild build and 54 extension tests pass; chooser/capture state persists across worker restarts in `chrome.storage.session` and passes Playwright worker-stop smoke (`scripts/smoke-browser-session.mjs`); stable Chrome/Edge `Q1` remains open. | Lock npm dependencies; run type/lint/build/unit plus service-worker suspension scenarios. |
| Native Messaging | Version 1 currently, strict JSON framing | Host validates request; 512 KiB max request, 64 KiB response per slice contract; Windows registration is generated during install. | Freeze a v2 envelope or make v1 explicit; exact origins per channel, version negotiation, fuzzing, response sanitization. [R01,R02] |
| Destination | Obsidian vault/local Markdown, CREATE_NEW baseline | Destination-neutral `markdown` adapter ID (`obsidian` retained as legacy alias); SafeVault supports local NTFS (including `\\?\` long paths and handle-relative `NtCreateFile` opens) and rejects reparse points. | Run the direct/URI/CLI spike and test Obsidian observation; do not claim OneDrive support. |
| Obsidian Sync | External service, no BeamKeep service coupling | No live test. | Test as a separate matrix with offline/concurrent edits/conflicts and remote state observed independently. [R15] |
| OneDrive | Files On-Demand environment, not a BeamKeep adapter | All reparse paths rejected in current writer; no live OneDrive test. | Test all placeholder states and exact Cloud Files tags before any targeted allow policy. [R23,R24] |
| Installer | Per-user NSIS private alpha | Installer lifecycle and pair-promotion smokes pass; unsigned 0.1.0-alpha, not publicly releasable. | Clean-profile test; signing and distribution channel selected later. Preserve NSIS if no package-identity feature is scheduled. [R19,R26] |
| Toolchain | dotnet SDK pinned; Node/npm locked; NSIS pinned | Current packaging pins Node 24.16.0 and NSIS 3.12.0; extension lock exists. | Pin test/fuzz/SBOM tools in repo; provide restore/build scripts that do not assume a cloud CI vendor. |

## Browser channel identity

Development unpacked extension IDs and published store IDs are distinct trust inputs. Installer registration must be generated for the exact extension origin that the user installed. A missing or wrong origin is a setup error, not a reason to use a wildcard. Keep separate Chrome and Edge registration evidence, version, and channel. [R01,R02]

## Compatibility policy

At first public release, support current stable Chrome and Edge versions that pass the release suite and publish a tested-version record. During private testing, declare the exact versions used. Never infer Edge support from Chrome-only automated tests or Chromium branding. Firefox is later.
