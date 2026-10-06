# Production hardening — 3 October 2026

Historical candidate. See the [5 October UI candidate](UI_CANDIDATE_STATUS.md) for the current interface and artifact. The installer described here is preserved at artifacts/ui-review-2026-10-05/previous/BeamKeep-Setup-2026-10-03.exe; artifacts/release/BeamKeep-Setup.exe now holds the newer candidate.

The next integrated alpha is built and packaged. **Production is not shipped; private beta is not qualified.** This record implements the submitted continuous-engineering brief against the existing application, preserving its Windows desktop, browser-first capture, local Markdown and provider-independent core.

## Implemented and independently challenged

- All native write modes now use a bounded metadata-only operation journal. Current-user DPAPI protects its random key. HMAC authenticates intents, request fingerprints and terminal receipts; terminal authentication binds its originating intent. Guarded directory/file handles reject redirection and aliases. Intents flush before adapter entry; receipts flush before response.
- Historical replay leaves notes unchanged, even after operation markers are removed or the configured write mode changes. Reused IDs with changed capture/source/destination reject. Legacy existing-note reservations block cross-mode replay. Missing/torn/forged/transplanted evidence and interrupted intents remain unknown.
- **Check last save** queries the last operation ID without retaining or resending the passage. Original terminal evidence is explicitly scoped to the local filesystem. A rejection of the query itself remains uncertain. Restored state fields, correlation and contradictory reply metadata are validated.
- Fixed stale source/title capture after navigation, stale chooser cancellation clearing unknown feedback, uncertain outcomes hidden by setup guidance, deadline extension after repeated choices, and receipt-check restart feedback. Append modes remain experimental during active editor/sync scenarios.
- Serviced SDK to 10.0.401 and actual packaged runtimes to 10.0.12; pinned Microsoft archive SHA-512. NuGet lockfiles and locked Windows-x64 restores align development, tests and packaging. All 5,577 installed SDK archive files match the vendor archive. npm audit reports zero advisories for the locked extension graph at this retrieval; this is a point-in-time advisory result.
- Added exact-artifact release gates and reviewed-evidence schema. Alpha artifact inspection passes; beta remains unqualified; RC/production fail signing and lack required qualification/store/distribution evidence. Attestations do not replace actual experiments or authenticate the reviewer.

The conventional per-user NSIS installer is retained. Switching to Inno would discard existing ownership/rollback evidence without retiring a current risk. The proposed expanded capture envelope/provenance/capabilities remain a future versioned contract change; recovery was added compatibly to the working protocol. No permanent architectural freeze, cloud service or resident broker was introduced.

## Executed evidence

| Evidence | Result and limitation |
|---|---|
| Reproduced baseline | 43 core + 121 Windows + 23 extension checks. |
| Final locked test suite | 43 core + 146 Windows + 31 extension = **220 checks**, plus two release-promotion assertions. |
| Recovery failures | Actual child termination after durable intent, after destination verification and after terminal persistence; response transport loss; torn/authenticated metadata; changed capture/destination; read-only status with missing key. No delivery retry. |
| Immediate post-kill lookup | One run returned unknown immediately after termination; the retained receipt later read confirmed. The regression asserts immediate conservative classification, then polls only status for a bounded interval to test the readable final receipt. This is not physical power-loss qualification. |
| Independent audits | [Browser audit](BROWSER_AUDIT.md) and [boundary audit](BOUNDARY_AUDIT.md) contain independent reproductions, source hashes and repair rechecks. They are agent audits, not external production security signoff. |
| Package | 416 payload checksums, actual self-contained runtimeconfigs, matched package/installer promotion; packaged-host handshake/clean stdout, origin refusal and truncated-input termination pass. |
| Gate verifier | 30 schema assertions and three fail-closed fixtures; final build/native-smoke records bind actual proof hashes to this candidate, with `independent: false`. Timestamp round-trip, future-date and UTC-format checks cover the JSON parser repair. No invented store IDs or compatibility passes. |
| Synthetic note-taking | Five actual NativeSession deliveries in a dedicated recovery vault: X/Y to one existing research log, two captures to a managed source note, one new clipping. These are not browser capture evidence. |
| UI/live attempt | Rebuilt WPF app launched and displayed/reloaded the three demo destinations. Isolated Chrome for Testing 152.0.7977.82 launched; **no new browser capture or Obsidian observation occurred**. Computer Use stopped because it could not verify the browser URL confidently; UI automation ended. |
| Cleanup | Demo settings restored with a revision guard at revision 12; destination/rule/default values match the backup. Browser helper exited; notes/evidence and legacy walkthrough remain. The open app may display the cached demo: choose Reload settings. |

Installer: `artifacts/release/BeamKeep-Setup.exe`, 62,073,348 bytes, SHA-256 `b6c34d26269a74ff248d5426c80939d31601d955cf3d699d8a9054071c59938e`, Authenticode **NotSigned**. This cycle did not execute the installer or publish anything. Earlier installer lifecycle evidence remains historical.

Machine evidence/logs are in `artifacts/production/`, with build/test/package logs also under `artifacts/production-*.log`. The illustrated 2 October guide/video are preserved; [recovery instructions](RECOVERY.md) document the newer behavior. Source, settings and notes were not committed, pushed or deleted.

## Rolling risk map and next slices

```mermaid
flowchart TD
  Alpha[Integrated local alpha] --> Recovery[Authenticated recovery: tested]
  Alpha --> Browser[Stable Chrome and Edge: unqualified]
  Alpha --> Local[Destination containment: regression and independent probe evidence]
  Local --> Race[Active namespace race campaign: unqualified]
  Local --> Editor[Obsidian active-editor append E4: unqualified]
  Editor --> Plugin[If ordinary edits erase confirmed append: Vault.process plugin]
  Browser --> Beta[Private beta gates]
  Race --> Beta
  Editor --> Beta
  Beta --> Providers[Separate Sync and OneDrive experiments]
  Beta --> RC[Signing, SBOM, accessibility, performance and store identities]
  Providers --> RC
  RC --> Ship[Published artifacts and post-distribution smoke]
```

The next two implementation slices are a fault-injection/namespace campaign that establishes precise partial versus unknown evidence, and real stable-browser/Obsidian editor qualification. A separate race-audit delegation was stopped by the service's security filter before its campaign ran; it supplies no race evidence. All Critical/High promotion rules remain active for the affected path.

Further work: canonical cross-language schema corpus, crash/disk-full/flush/physical-power testing, journal quota/rollback and migration qualification, local-state recovery UI beyond the current browser session, stale-editor append experiments/plugin fallback if required, complete privacy/Narrator/DPI/contrast checks, ETW/performance/10,000-operation soak, SBOM/licenses, clean standard-user installer/upgrade rerun, and actual stable-browser qualification. The current alpha does not support cloud reparse vaults. Obsidian Sync/OneDrive need separate real provider/device experiments; neither has earned a compatibility claim.

Public completion needs genuine Windows signing resources, Chrome/Edge publisher accounts and resulting IDs, clean qualification machines and provider test accounts/devices. These were requested from the user; no response or invented identity is treated as authorization/evidence.

An isolated auditor's SDK initialization reported an ASP.NET development-certificate installation. This incidental tool side effect is recorded in its boundary report; no certificate was removed because there is no reliable pre-run identity snapshot. Build/test/package entry points now suppress SDK development-certificate generation.

Verified upstream references: [Microsoft .NET servicing policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [10.0 release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json), [DPAPI protection](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata), [Chrome native messaging](https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging), and [Obsidian Vault API](https://docs.obsidian.md/Plugins/Vault). Platform documentation informs the implementation; experiments determine promotion.
