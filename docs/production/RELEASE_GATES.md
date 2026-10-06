# Release gates and evidence

`scripts/verify-release.ps1` inspects the exact artifacts on disk and evaluates cumulative release stages. It does not build, run the installer, launch a browser or native host, sign, publish, change registrations, or change settings. Its only normal write is the JSON report at `artifacts/production/release-gates.json`; `-NoReport` suppresses that write. The existing NSIS installer remains the packaging mechanism.

```powershell
pwsh -NoProfile -File scripts/verify-release.ps1 -Stage alpha
pwsh -NoProfile -File scripts/verify-release.ps1 -Stage private-beta -NoReport
pwsh -NoProfile -File scripts/verify-release.ps1 -Stage rc -NoReport
pwsh -NoProfile -File scripts/verify-release.ps1 -Stage production -NoReport
pwsh -NoProfile -File scripts/verify-release.ps1 -SelfTest
```

Every invocation reports all four stages, while its exit code reflects the requested stage. The verifier is independent of the CI service and distribution provider. It requires PowerShell 7.5 or newer on Windows for the JSON, hashing and Authenticode inspection APIs. JSON timestamps remain strings so the strict UTC evidence checks apply to the original value.

| Status | Meaning | Exit code for requested stage |
|---|---|---|
| `pass` | Every required gate has accepted evidence. | `0` |
| `unqualified` | A required test has not been performed, its evidence is absent/unavailable, or its record does not meet the schema. This does not claim the product failed that test. | `2` |
| `failed` | An inspected artifact violates a gate, a valid record documents a failed case, or a malformed artifact/evidence document prevents trusted inspection. | `1` |

A stage with both failures and evidence gaps is `failed`. `stages.<stage>.blockingGates` retains each failure and gap separately, with a stable `reasonCode`. Signing failure does not block the alpha artifact-inspection stage. It does block RC and production. Missing signature inspection or a missing timestamp is unqualified; an observed `NotSigned`, invalid signature, or untrusted signature is failed.

## Stage matrix

Every stage includes the gates in earlier stages. These gates concern the advertised local Windows scenario; passing them does not qualify OneDrive, Obsidian Sync, or another provider.

| First required stage | Gate | Required evidence |
|---|---|---|
| Alpha | `package-integrity` | Every payload matches the SHA-256 inventory; inventory is complete and unique; relative paths cannot escape; no reparse points. |
| Alpha | `build-output-inventory` | Verified desktop and host Windows executables, assemblies, extension manifest/background/popup outputs, and origin file exist. |
| Alpha | `shipped-runtime-policy` | `global.json` explicitly pins SDK `10.0.401` with `rollForward: "disable"`; the packaged app includes exactly `Microsoft.NETCore.App` and `Microsoft.WindowsDesktop.App` `10.0.12`; the packaged host includes exactly `Microsoft.NETCore.App` `10.0.12`, as read from their shipped runtimeconfigs. |
| Alpha | `installer-fingerprint` | Installer has a Windows PE header and its exact SHA-256 is recorded. |
| Alpha | `native-origin-policy` | Exact `chrome-extension://<32-character-ID>/` origins only, no wildcard or duplicate; any manifest key derives an allowed ID; development identity is recorded separately. |
| Alpha | `artifact-stability` | Every payload hash and the exact inventory, installer and extension-manifest fingerprints are rechecked at the end of inspection; no added payload or reparse point. |
| Private beta | `evidence-document` | Valid schema and exact binding to this package inventory, installer and extension manifest. |
| Private beta | `build-and-tests` | Fresh release build, core/Windows/extension tests and package verification for these bytes. |
| Private beta | `native-process-smoke` | Handshake, rejected origin, truncated frame and clean stdout for this packaged host. |
| Private beta | `stable-chrome`, `stable-edge` | Separate real installed stable-browser tests, actual extension ID and registered native host, context-menu/command capture, real note delivery, restart, worker suspension and unknown/no-resend. Independent review required. |
| Private beta | `filesystem-security` | Independent qualification of authorization, reparse/hardlink/ADS/traversal attacks, parent swaps/races, concurrency, failure injection and outside-write sentinels. |
| Private beta | `privacy` | Independent canary scan of capture/URL data, diagnostics and crash/error paths; network-egress and retention/expiry checks. |
| Private beta | `accessibility` | Independent keyboard setup/recovery, actual screen reader, UIA names/states, focus/contrast and 100–200% DPI qualification. |
| Private beta | `installer-lifecycle` | Independently reviewed clean isolated Windows x64 profile; standard-user install, upgrade, rollback and uninstall; settings/vault/unrelated registration preservation. |
| Private beta | `delivery-semantics` | Independently reviewed confirmed readback, partial/unknown states, no automatic retry, and local note observation with destination app open and closed. |
| Private beta | `sbom-and-dependencies` | Hashed SBOM, third-party notices, locked dependencies, license and vulnerability review. |
| Private beta | `product-support-review` | Versioned contract/matrix, setup/recovery help, privacy text, known limits and compatibility-claim limits. |
| Private beta | `stop-ship-review` | Independent review of known findings; zero open Critical, High and stop-ship findings. |
| RC | `external-security-review` | External independent review, protocol/filesystem and installer-ownership coverage; zero open Critical/High findings. |
| RC | `update-and-rollback` | Independently reviewed upgrade, failed update, rollback, settings migration and channel policy. |
| RC | `rc-signoff` | Independent review of candidate identity, complete qualification and no stop-ship finding. |
| RC | `signed-artifacts` | Actual `Valid` Authenticode signatures with timestamp certificates on installer, desktop app and native host. |
| Production | `chrome-store-approval`, `edge-store-approval` | Independent review of real approved listings, published IDs, privacy/permissions and approval references. |
| Production | `production-native-origins` | Exact union of approved Chrome/Edge IDs, no development origin, no additional allowed identity. |
| Production | `distribution-approval` | Independent trusted-channel, published-hash, support/incident and signing/reputation review. |
| Production | `post-distribution-smoke` | Independently reviewed download of the distributed exact installer, installed payload binding, standard-user installation, real stable Chrome/Edge capture and note readback, correct native registration and preservation on uninstall. |

The pre-servicing alpha inspected during this implementation had 416 verified payload files, the development identity `iciolpmonfkjkfafodibpelfhcjfphdg`, `NotSigned` signatures on all three release executables, and shipped runtime `10.0.11`. It fails the new `10.0.12` runtime gate until a serviced package is built. The machine report is the authority for exact hashes, shipped versions and current stage decisions; regenerate it after final packaging. Installing SDK `10.0.401` alone does not qualify older self-contained artifacts. Existing scenario-run prose, mock-browser tests and the Chrome for Testing synthetic session probe are useful development checks; they are not accepted as stable Chrome/Edge qualification, independent audits, clean-profile installation, or post-distribution smoke. Alpha artifact inspection does not assert source freshness, installer embedded-payload correspondence, or passing fresh build/test execution.

## Evidence schema, version 1

By default the verifier looks for `artifacts/production/release-evidence.json`. `-EvidencePath` selects another workspace file. Package, installer, evidence, report and proof paths must remain inside this workspace; reparse points in their ancestry are rejected. Qualification proof paths are workspace-relative. The generated gate report cannot itself be a proof file. Selecting the report path as the evidence file prevents a report write and reports a path conflict. Proof file contents are not printed.

The top-level JSON object has exactly these fields:

| Field | Type and constraints |
|---|---|
| `schemaVersion` | Integer `1`. |
| `artifactBinding` | Object with exactly `packageInventorySha256`, `installerSha256`, `extensionManifestSha256`; lowercase 64-character SHA-256 values equal to the inspected artifacts. |
| `productionExtensionIds` | Object with optional `chrome` and `edge` keys only. Values must be real 32-character `[a-p]` extension IDs supported by store-approval records. Keep it empty until IDs exist; never create placeholder IDs. |
| `qualifications` | Array of unique known qualification records. An empty array is valid and leaves every qualification unqualified. |

Duplicate JSON keys, including differently cased duplicates, are rejected. Unknown fields and unknown qualification/case names are rejected. A changed package, extension manifest, or installer invalidates previously bound evidence, including after signing. Collect qualification against the final intended bytes.

Use the actual report binding to prepare an empty evidence document; this claims no test passes:

```powershell
$report = Get-Content -LiteralPath artifacts/production/release-gates.json -Raw | ConvertFrom-Json
[ordered]@{
    schemaVersion = 1
    artifactBinding = $report.artifactBinding
    productionExtensionIds = [ordered]@{}
    qualifications = @(
        [ordered]@{ id = 'stable-chrome'; result = 'unqualified'; reasonCode = 'not_performed' }
        [ordered]@{ id = 'stable-edge'; result = 'unqualified'; reasonCode = 'not_performed' }
    )
} | ConvertTo-Json -Depth 8
```

A record has `id` and `result` (`pass`, `failed`, or `unqualified`). An unqualified record may include `reasonCode` and omit the other fields. A pass or failure record requires all of these fields:

| Field | Type and constraints |
|---|---|
| `artifactBinding` | Exact same binding as the top-level document and actual artifacts. |
| `performedAtUtc` | UTC ISO time ending in `Z`; no future-dated result beyond five minutes of clock skew. |
| `executor`, `reviewer` | Nonempty strings identifying the operator and reviewer. Required independent gates must have `independent: true` and different names after trim/case normalization. |
| `independent` | JSON boolean. See matrix for gates requiring independent review. |
| `environment` | Exactly `os: "Windows"`, nonempty `osVersion`, `architecture: "x64"`, and boolean `isolated`. Installer lifecycle requires an isolated profile. Record exact Windows build and test environment in the proof files. |
| `cases` | Array of `{ "id": "<case-name>", "result": "pass|failed|unqualified" }` objects. Every required case below must appear once, with no extras. A pass requires every case to pass; a failure requires a failed case. |
| `files` | Nonempty array of `{ "path": "<workspace-relative-proof-file>", "sha256": "<actual-lowercase-SHA256>" }`. Paths must be unique; the verifier hashes every existing proof file and rejects missing or changed proof. Attach sanitized test logs, observations and the reviewer decision. |
| `details` | Object following the conditional rules below; `{}` for other gates. |
| `reasonCode` | Optional classification of the operator's result. The report uses verifier-defined reason codes for acceptance/rejection. |

Conditional `details` objects have exactly the listed fields:

- `stable-chrome` / `stable-edge`: `browser` (`chrome` / `edge` respectively), `channel: "stable"`, four-component numeric `version`, `extensionId` matching a packaged origin, `realBrowser: true`, `nativeHostRegistered: true`. A bundled Chromium or Chrome for Testing result cannot satisfy this record.
- `stop-ship-review`: integer `openCritical`, `openHigh`, `openStopShip`, all zero to pass. A positive count fails the gate.
- `external-security-review`: `external: true`, integer `openCritical` and `openHigh`, both zero to pass.
- `chrome-store-approval` / `edge-store-approval`: correct `browser`, real `extensionId` matching the declared production ID and packaged origin, HTTPS `listingUrl` on `chromewebstore.google.com` / `microsoftedge.microsoft.com` ending in that ID, nonempty `approvalReference`, `approved: true`.
- `post-distribution-smoke`: HTTPS `downloadUrl`, `downloadedInstallerSha256` and `installedPackageInventorySha256` matching the inspected release, four-component numeric `chromeVersion` and `edgeVersion`, `chromeExtensionId` and `edgeExtensionId` matching declared production IDs, `realStableBrowsers: true`, `standardUser: true`.

Required case IDs are executable schema in `$requirements` in `verify-release.ps1`:

| Qualification | Exact case IDs |
|---|---|
| `build-and-tests` | `release-build`, `core-tests`, `windows-tests`, `extension-tests`, `package-verification` |
| `native-process-smoke` | `handshake`, `unapproved-origin`, `truncated-frame`, `clean-stdout` |
| `stable-chrome`, `stable-edge` | `context-menu`, `keyboard-command`, `native-note-delivery`, `browser-restart`, `worker-suspension`, `unknown-no-resend` |
| `filesystem-security` | `authorization-boundary`, `reparse-points`, `hardlinks`, `ads-and-traversal`, `parent-swap-race`, `concurrent-writers`, `failure-injection`, `no-outside-write` |
| `privacy` | `capture-canaries`, `url-canaries`, `diagnostic-scan`, `crash-and-error-paths`, `no-network-egress`, `retention-and-expiry` |
| `accessibility` | `keyboard-setup`, `keyboard-recovery`, `screen-reader`, `uia-names-and-states`, `focus-and-contrast`, `dpi-100-to-200` |
| `installer-lifecycle` | `clean-profile`, `standard-user`, `install`, `upgrade`, `rollback`, `uninstall`, `preserve-settings-and-vault`, `preserve-unrelated-registration` |
| `delivery-semantics` | `confirmed-readback`, `partial-and-unknown`, `no-automatic-retry`, `local-app-open-and-closed` |
| `sbom-and-dependencies` | `sbom`, `third-party-notices`, `locked-dependencies`, `license-review`, `vulnerability-review` |
| `product-support-review` | `contract-and-version-matrix`, `setup-and-recovery-help`, `privacy-text`, `compatibility-claim-limits`, `known-limitations` |
| `stop-ship-review` | `no-unauthorized-write`, `no-secret-in-diagnostics`, `no-resend-after-unknown`, `standard-user-only`, `no-destructive-conflict`, `no-open-critical-or-high`, `installer-ownership`, `no-false-success` |
| `external-security-review` | `independent-review`, `no-open-critical-or-high`, `protocol-and-filesystem`, `installer-ownership` |
| `update-and-rollback` | `upgrade`, `failed-update`, `rollback`, `settings-migration`, `channel-policy` |
| `rc-signoff` | `candidate-identity`, `qualification-review`, `no-stop-ship-findings` |
| `chrome-store-approval`, `edge-store-approval` | `approved-listing`, `published-identity`, `privacy-and-permissions` |
| `distribution-approval` | `trusted-channel`, `published-artifact-hash`, `support-and-incident-process`, `signing-and-reputation-messaging` |
| `post-distribution-smoke` | `distributed-download-hash`, `standard-user-install`, `stable-chrome-capture`, `stable-edge-capture`, `native-registration`, `note-readback`, `uninstall-preservation` |

## Evidence trust and stop-ship rules

The verifier validates schema, coverage, exact artifact binding and proof-file integrity. It cannot authenticate a named reviewer, determine independence, interpret a screenshot or log, contact stores, prove network silence, or recreate a browser/NTFS/UIA/install test. Accepted records are human-reviewed attestations, not automatic certification. A release owner must inspect the referenced proof and verify the reviewer and external approvals before relying on a passing later-stage report. The report states this limitation. Merely setting a JSON field to `pass` is not legitimate qualification evidence.

Any demonstrated unauthorized write, captured secret in diagnostics, automatic resend after unknown delivery, wildcard native origin, administrative privilege requirement, destructive conflict, open Critical/High finding, installer ownership violation, or falsely reported success stops release. A missing required stable-browser, filesystem, privacy, accessibility or installation result leaves private beta and later unqualified. No broad Sync/OneDrive compatibility claim is allowed without separate provider-specific qualification.

`-SelfTest` runs isolated synthetic schema assertions for aggregation, unsafe paths, zero/one-element JSON arrays, duplicate keys, hash bindings, proof drift, real stable-browser requirements, independent review, consistent case results, and exact shipped runtime versions/framework sets. It does not create a release report or a qualification record, run an installer, or claim any product tests passed. The actual-alpha invocation and its blocked later-stage gates are saved only by the normal inspection command.
