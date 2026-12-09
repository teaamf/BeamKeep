# Dependency policy and toolchain

## Current pinned toolchain facts

The repository pins .NET SDK 10.0.405 with rollForward disabled and verifies the self-contained runtime at .NET 10.0.16. C# projects target net10.0 or net10.0-windows with warnings treated as errors and deterministic builds enabled. The extension uses Node 24.16.0, npm lock, TypeScript 5.7.3, esbuild 0.25.0, @types/chrome 0.0.287 and Node's built-in test runner. Packaging pins NSIS 3.12.0. [Microsoft December 2026 servicing notes](https://devblogs.microsoft.com/dotnet/dotnet-and-dotnet-framework-december-2026-servicing-updates/)

## Recommended production tools

| Purpose | Recommendation | Policy |
|---|---|---|
| Windows app/core | C# and supported .NET 10 LTS SDK; WPF | Recheck official support at implementation start; pin SDK exact patch. [R16] |
| Extension | TypeScript + npm + esbuild | Keep package-lock; build with npm ci; no global install. [R40] |
| Unit tests | xUnit v3 after test-runner spike; existing Node test runner for TS logic | Pin runner and SDK; avoid preview runners in shipping pipeline. [R29] |
| Property tests | FsCheck v3 | Use for pure contracts; pin release and retain failing seeds. [R30] |
| JSON contracts | Checked-in versioned schema fixtures, System.Text.Json source generation for .NET DTO metadata, explicit strict validator, TypeScript protocol types | Keep one reviewed compatibility corpus across C# and TypeScript; avoid runtime reflection or a runtime schema interpreter. |
| Browser tests | Playwright persistent Chromium for repeatable extension logic plus manual/automated real Chrome and Edge stable profiles | Playwright is not browser/store-registration certification. [R09] |
| WPF UI tests | Microsoft UI Automation via FlaUI after an evaluation | Include manual Narrator verification. [R25,R38] |
| Script tests | Pester current stable for focused PowerShell scripts; retain existing lifecycle smoke | Ensure harness also runs under Windows PowerShell 5.1 where installer requires it. [R39] |
| Fuzzing | SharpFuzz proof of concept plus Windows regression harness | Pin only after native Windows execution strategy works; do not use archived OneFuzz. [R31,R32] |
| Static analysis | Roslyn analyzers, compiler warnings-as-errors, TypeScript strict mode | Track new warnings; do not suppress broadly. [R41] |
| TypeScript lint | ESLint flat config with typescript-eslint recommended rules, evaluated and pinned | Add only when it catches issues beyond tsc; do not duplicate type-check errors. [R44] |
| SBOM | CycloneDX for .NET, npm sbom for extension | Produce at release from resolved lock/restore graph; compare against shipped files. [R34] |
| Secret scanning | Gitleaks CLI in local/release scripts, with maintenance status reviewed each release | It is feature-complete/security-fixes-only; replace if security maintenance ceases. [R43] |
| Binary signature checks | PowerShell Get-AuthenticodeSignature plus Windows SDK SignTool verify /pa | Check signer identity, chain, timestamp and hash after final artifact promotion. [R26,R45] |
| Benchmark | BenchmarkDotNet for pure routines; WPR/WPA for system traces | Use same pinned builds and record machine. [R33] |
| Installer | NSIS current pin for private per-user route | Re-evaluate MSIX only if package identity becomes a committed feature. |
| Formatting/linting | dotnet format --verify-no-changes, TypeScript compiler and ESLint only if a pinned justified config is adopted | No formatter dependency added without value. |
| Vulnerability/license | NuGet audit, npm audit with reviewed exceptions, license manifest and secret scan | Fail release on exploitable critical/high package risk or unknown license; don't treat scanners as proof. |
| PowerShell analysis | PSScriptAnalyzer plus Pester for scripts | Keep runtime compatibility tests for installer path. [R39,R46] |
| Documentation | Markdown with checked relative links and Mermaid diagrams; validate local links in a repository script | No external publishing service required; keep source URLs in RESEARCH_LEDGER. |

## Dependency admission

Every direct dependency needs an owner, purpose, upstream health/license review, update cadence, transitive graph, SBOM presence, and removal cost. Avoid cloud services, telemetry SDKs, dynamic plugins, unpinned downloads and dependencies used only for speculative future adapters. Use lockfiles and verified package hashes/signatures where toolchain supports them. New dependency changes receive supply-chain review.

## CI-neutral execution

Expose provider-neutral PowerShell entry points for restore, build, test, package, verify and SBOM. CI can call them later from any provider. Do not require GitHub/Azure account, organization, hosted runner, or secret that does not exist today.

