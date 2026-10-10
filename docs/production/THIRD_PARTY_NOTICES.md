# Third-party components (prepared for license review)

**Status (9 October 2026): inventory complete, license review still open.**
- This record is prepared for the release gate's `third-party-notices` and `license-review` cases. It is **not** a completed license review.
- A human reviewer must confirm each obligation, sign the table at the end, and decide whether §4 ships inside the package.
- BeamKeep's own source has **no license** in this repository. The owner must choose one before any distribution beyond the private alpha (§5).

Sources:
- the [SBOM generator](../../scripts/write-sbom.ps1) inventory of the 7 October 2026 package (commit `749b71a`)
- every `packages.lock.json`
- `extension/package-lock.json` (lockfileVersion 3)
- the built extension bundle, rechecked on 9 October

## 1. Shipped in the installer or package

| Component | Version | Where | License (to confirm) | Notice source | Reviewer must confirm |
|---|---|---|---|---|---|
| .NET runtime (`Microsoft.NETCore.App.Runtime.win-x64`) | 10.0.12 | Host and settings app, self-contained publish | MIT | `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` in [dotnet/runtime](https://github.com/dotnet/runtime) at the `v10.0.12` tag | The runtime bundles code under other licenses (listed in its `THIRD-PARTY-NOTICES.TXT`). Self-contained publish does not copy that notice file into the output, so BeamKeep must ship or link it |
| Windows Desktop runtime (`Microsoft.WindowsDesktop.App.Runtime.win-x64`) | 10.0.12 | Settings app only (WPF), self-contained | MIT for the managed WPF and WinForms sources | `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` in [dotnet/wpf](https://github.com/dotnet/wpf) and [dotnet/winforms](https://github.com/dotnet/winforms) at the matching tag | The runtime pack also ships native binaries, such as the `*_cor3.dll` files. Confirm their terms from the runtime pack's own license files, not from the repository license alone |
| NSIS installer stub | 3.12 (`NSIS-Tool` NuGet 3.12.0, SHA-512 pinned in `scripts/get-nsis.ps1`) | `BeamKeep-Setup.exe` | zlib/libpng for the stub and the zlib compressor (`SetCompressor /SOLID zlib` in `installer/BeamKeep.nsi`) | `tools\COPYING` in the NSIS-Tool package; [NSIS license](https://nsis.sourceforge.io/License) | NSIS also contains bzip2 and CPL parts. The installer uses zlib, not bzip2 or LZMA. Confirm which plug-ins are embedded: `nsExec` and the MUI2 and LogicLib headers, all compile-time includes |

**Not shipped:** NuGet packages. No project in `src/` declares a `PackageReference`. Every lock file lists only `beamkeep.core` and `beamkeep.windows` project references, so the package contains no third-party managed library.

**Not shipped:** npm packages. The extension's sources import only their own modules (`./protocol`, `./presentation`). The 9 October rebuild of `extension/dist/background.js` and `popup.js` contains no `node_modules` path and no third-party license or copyright banner. esbuild may emit small helper functions into its output. esbuild's MIT license covers its own source, and the reviewer should state whether generated helpers need attribution (commonly they do not).

## 2. Build-time tools (not shipped)

From `extension/package-lock.json`. Every entry is `dev`. `npm ci` installs only the one `@esbuild/*` binary for the build machine's platform.

| Package | Version | License (lock file) | Notes |
|---|---|---|---|
| `typescript` | 5.7.3 | Apache-2.0 | Type check only (`tsc --noEmit`) |
| `esbuild` | 0.25.0 | MIT | Bundler |
| `@esbuild/win32-x64` (and 22 other platform binaries) | 0.25.0 | MIT | Optional and platform-selected. The Windows build uses `win32-x64` |
| `@types/chrome` | 0.0.287 | MIT | Type declarations |
| `@types/filesystem` | 0.0.36 | MIT | Transitive (`@types/chrome`) |
| `@types/filewriter` | 0.0.33 | MIT | Transitive (`@types/filesystem`) |
| `@types/har-format` | 1.2.16 | MIT | Transitive (`@types/chrome`) |

Other build tools:
- .NET SDK 10.0.401: SHA-512 pinned in `bootstrap.ps1`, MIT and Microsoft terms.
- Node.js 24.16.0: MIT and its bundled notices.
- PowerShell 7.5.11: MIT. It runs packaging only.
- NSIS `makensis` 3.12.

None of these is redistributed.

The license values above come from the lock file. On 9 October the installed `LICENSE` files of `esbuild`, `typescript`, `@types/chrome`, `@types/filesystem`, `@types/filewriter` and `@types/har-format` were opened, and each matched its row. The `@esbuild/linux-x64` package used in that check has no license file of its own, only `"license": "MIT"` in `package.json`.

## 3. Gaps the reviewer should close

1. **.NET runtime notices.** Decide whether to copy `THIRD-PARTY-NOTICES.TXT` for runtime 10.0.12 into the package, for example as `licenses\dotnet-runtime-THIRD-PARTY-NOTICES.txt`, or to link it from the settings app's About text. A self-contained redistribution normally carries it.
2. **Native WPF binaries.** List the native DLLs in the published `BeamKeep.App` folder and confirm their terms.
3. **NSIS.** Confirm that the generated installer embeds only zlib/libpng-licensed code, and record the COPYING text it ships under.
4. **Vulnerability review** (`sbom-and-dependencies` / `vulnerability-review`). Check the runtime 10.0.12 servicing level against the .NET security advisories on the release date. No npm package is shipped, so npm advisories affect only the build.
5. **SBOM gap.** `scripts/write-sbom.ps1` does not list transitive build-tool packages (§2). That is acceptable if the SBOM's scope is "shipped components", and the SBOM should say so.

## 4. Draft notice text (to ship only after review)

```text
BeamKeep includes the following third-party software.

.NET Runtime 10.0.12 and Windows Desktop Runtime 10.0.12
Copyright (c) .NET Foundation and Contributors. Licensed under the MIT License.
These runtimes include further third-party components; see THIRD-PARTY-NOTICES.TXT
from https://github.com/dotnet/runtime, https://github.com/dotnet/wpf and
https://github.com/dotnet/winforms at the 10.0.12 release.

The setup program is built with NSIS 3.12 (https://nsis.sourceforge.io).
NSIS is licensed under the zlib/libpng license.
```

The reviewer must check the copyright lines against the license files of the exact versions. They are written from the upstream repositories' standard headers and were not compared with the shipped files.

## 5. BeamKeep's own license (owner decision)

The repository has no `LICENSE` file. Until the owner chooses one, BeamKeep is "all rights reserved" by default. That is consistent with a private alpha, but it blocks any public or third-party distribution. Common choices are MIT or Apache-2.0 (permissive) and GPL-3.0 (copyleft). All three are compatible with the MIT, Apache-2.0 and zlib components above. This record makes no recommendation. It is the owner's call.

## Sign-off

| Case | Reviewer | Date | Result |
|---|---|---|---|
| `third-party-notices` | | | |
| `license-review` | | | |
| `vulnerability-review` | | | |
