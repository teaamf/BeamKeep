# SBOM and software supply-chain plan

## Format and generation

Emit a CycloneDX JSON bill of materials for each release candidate. Generate .NET dependency inventory with the CycloneDX .NET tool from restored project graph, and extension inventory with npm sbom from package-lock. Generate during the reproducible package workflow and record generator/version, build commit, application version, protocol version, and artifact hashes. [R34]

## Coverage checks

The source dependency graph is not the whole shipped product. Compare SBOM components against self-contained .NET publish outputs, native runtime assets, Node build tools that are not shipped, bundled extension JS, NSIS runtime/compressor and packaged installer. Mark build-only versus runtime components. If a tool cannot enumerate a bundled or native payload, record the gap and inventory it manually.

## Distribution

Archive the exact SBOM beside each installer and package, include serial number/timestamp and hashes, and verify it after promotion. Do not include paths containing usernames or captured data. Public distribution can attach SBOM; private alpha may keep it with internal artifacts.

## Vulnerability and license workflow

At restore/build, run NuGet and npm package vulnerability checks and compare advisories against actual shipped reachability. Review any critical/high finding or exception with owner, exploitability, mitigation and expiry. Generate a third-party license list and verify notices travel with artifacts. A clean SBOM or scan is evidence, not proof that software is safe.

## Gate

No release candidate without current SBOM, dependency/license inventory, artifact hashes, generator versions, and written reconciliation of unrepresented native/compressed contents.
