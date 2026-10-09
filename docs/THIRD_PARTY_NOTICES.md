# Third-party notices

Build-tool record. The shipped-component inventory, reviewer gaps and draft notice text are in [production/THIRD_PARTY_NOTICES.md](production/THIRD_PARTY_NOTICES.md).

| Component | Version | Source | Purpose | License record |
| --- | --- | --- | --- | --- |
| .NET SDK | 10.0.401 | Microsoft official SDK archive, SHA-512 pinned in bootstrap.ps1 | Build and publish the Windows app and native host | Microsoft .NET license files ship with the SDK and published runtime |
| Node.js | 24.16.0 | Build environment | Build and test the TypeScript browser extension | Node.js license notices apply; the build uses the existing Node.js installation |
| NSIS-Tool NuGet package | 3.12.0 | NuGet.org, signed by the NuGet repository; package SHA-512 pinned in scripts\get-nsis.ps1 | Build the Windows setup executable | Package contains the NSIS 3.12 license text at tools\COPYING; its zlib/libpng compressor is used. The generated installer does not use the LZMA compressor. |
| TypeScript | 5.7.3 | npm, locked in extension\package-lock.json | Type-check extension sources | MIT |
| esbuild | 0.25.0 | npm, locked in extension\package-lock.json | Bundle the extension | MIT |
| @types/chrome | 0.0.287 | npm, locked in extension\package-lock.json | Extension API type declarations | MIT |

The application package is self-contained and includes the .NET runtime files emitted by dotnet publish. The npm production payload is the generated browser extension; npm's locked packages are build-time tools and are not copied into the installer.
