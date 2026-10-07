# Third-party components (draft for license review)

This draft is generated from the [SBOM](../../scripts/write-sbom.ps1) inventory of the 7 October 2026 package (commit `749b71a`). It is **not** a completed license review: the release gate's `third-party-notices` and `license-review` cases still need a human reviewer, who must confirm the obligations and decide whether this text ships inside the package.

| Component | Version | Shipped in | License | Notice source |
|---|---|---|---|---|
| .NET runtime (`Microsoft.NETCore.App.Runtime.win-x64`) | 10.0.12 | Host and app (self-contained) | MIT | `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` in [dotnet/runtime](https://github.com/dotnet/runtime) at the 10.0.12 tag. The runtime itself bundles components under further licenses listed there |
| Windows Desktop runtime (`Microsoft.WindowsDesktop.App.Runtime.win-x64`) | 10.0.12 | Settings app (self-contained) | MIT | `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` in [dotnet/wpf](https://github.com/dotnet/wpf) and [dotnet/winforms](https://github.com/dotnet/winforms) at the matching tag |
| NSIS installer stub | 3.12 | `BeamKeep-Setup.exe` | zlib/libpng (some NSIS parts are bzip2 or CPL) | [NSIS license](https://nsis.sourceforge.io/License). The reviewer must confirm which parts the stub and compressor in use contain |

Build-time only (not shipped; the extension bundle imports no npm code): `esbuild` 0.25.0 (MIT), `typescript` 5.7.3 (Apache-2.0), `@types/chrome` 0.0.287 (MIT), and the .NET SDK 10.0.401.

BeamKeep's own source has no declared license in this repository. The owner must choose one before any distribution beyond the private alpha.
