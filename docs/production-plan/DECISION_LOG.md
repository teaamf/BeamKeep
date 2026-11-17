# Decision log

These are planning decisions. “Provisional” means the named experiment may change the choice; it is not permission to claim an untested capability.

## D01 — Windows host application

- **Decision / recommendation:** WPF Windows desktop app with settings/rules is the installed product; browser is the first ingress.
- **Why:** This is the user's settled direction and provides a trusted setup surface for authorized destinations/rules.
- **Evidence:** Current WPF application exists; browser-first workflow is feasible through MV3 and Native Messaging [R01-R08].
- **Alternatives:** Extension-only, web app, Windows Forms, WinUI.
- **Trade-off:** A separate installer and extension onboarding add friction.
- **Security effect:** Central local authorization/config validation; installed code and registry registration require supply-chain care.
- **Future extensibility:** Add ingress adapters without changing the product identity.
- **Confidence:** High on product choice; medium on exact WPF UX.
- **What changes it:** Repeated user study shows no value above Web Clipper or WPF blocks required accessibility/performance.

## D02 — .NET version

- **Decision / recommendation:** Keep C# on .NET 10 LTS; pin a supported SDK servicing patch at implementation freeze.
- **Why:** Repository already targets net10 and .NET 10 is the selected LTS direction.
- **Evidence:** global.json pins 10.0.400; official lifecycle source R16.
- **Alternatives:** .NET 8, preview/current non-LTS, native C++.
- **Trade-off:** Patch updates require controlled rebuild and retest.
- **Security effect:** Supported runtime and reproducible builds; self-contained package must track vulnerable runtime updates.
- **Future extensibility:** Shared cross-platform Core target remains possible; WPF stays Windows-specific.
- **Confidence:** High, revalidate servicing status.
- **What changes it:** .NET support policy or WPF dependency incompatibility.

## D03 — Process topology

- **Decision / recommendation:** WPF settings process plus browser-launched short-lived host per Native Messaging session; shared libraries; no broker.
- **Why:** This directly satisfies current flow without permanently running software.
- **Evidence:** Native Messaging launches a host process; current package already follows per-user local host model [R01,R02].
- **Alternatives:** Always-running broker, service, localhost server.
- **Trade-off:** Cold host launch costs latency and there is no durable queue.
- **Security effect:** Smaller always-on attack surface; per-request protocol must be robust.
- **Future extensibility:** Add optional per-user broker only for proven Share/global-hotkey/queue need.
- **Confidence:** Medium-high.
- **What changes it:** Measured latency or a documented OS activation requirement.

## D04 — Browser-to-host bridge

- **Decision / recommendation:** Native Messaging, strict framed JSON, exact allowed origins per browser/channel.
- **Why:** Official browser-supported process bridge with no local listening port.
- **Evidence:** Chrome and Edge docs R01-R02 specify host manifest, origin and framing mechanics.
- **Alternatives:** Localhost HTTP, WebSocket, clipboard polling, browser-specific API.
- **Trade-off:** Installer and extension ID are tightly coupled; store and sideload IDs differ.
- **Security effect:** No exposed listener; protocol/origin installation is security-critical.
- **Future extensibility:** Version handshake and opaque destination profile contract.
- **Confidence:** High mechanism confidence, medium product onboarding until E2E tests.
- **What changes it:** Repeated official browser incompatibility or a required cross-platform browser model.

## D05 — Browser permissions

- **Decision / recommendation:** Keep contextMenus, nativeMessaging, activeTab and scripting only if final code proves each is necessary; no broad host access.
- **Why:** Explicit user invocation and least privilege.
- **Evidence:** activeTab and permission docs R03-R05; current manifest uses these.
- **Alternatives:** persistent content scripts, all-URLs host permissions, toolbar-only flow.
- **Trade-off:** Restricted pages cannot be captured and shortcut may need a one-shot script.
- **Security effect:** Limits continuous visibility and page access.
- **Future extensibility:** New capture surfaces justify permission changes only with separate consent.
- **Confidence:** High.
- **What changes it:** Browser API tests show one permission is unnecessary or unavailable.

## D06 — Obsidian V1 integration

- **Decision / recommendation:** Compare direct create, official URI, and official CLI in a disposable vault; ship one tested CREATE_NEW path. Direct local create is the reference candidate, not a frozen conclusion.
- **Why:** Direct files work independently of app activation; URI/CLI may improve file watching/receipt semantics.
- **Evidence:** Current SafeVault create exists; official URI and CLI docs R11-R12; CLI requires Obsidian 1.12 installer and user enablement.
- **Alternatives:** Obsidian plugin, Advanced URI, local REST plugin.
- **Trade-off:** Direct writing bypasses in-app transaction API; URI/CLI impose app/version/encoding requirements; plugin adds install trust.
- **Security effect:** Fixed output and authorized local root; avoid user content in command lines or URI logs.
- **Future extensibility:** V1.x official plugin may add API-coordinated append.
- **Confidence:** Medium-low until F04.
- **What changes it:** Experiment shows a mechanism cannot meet open/closed, receipt, observation or privacy needs.

## D07 — Filesystem model

- **Decision / recommendation:** Local authorized NTFS create-new; revalidate root and folder identities for each write; reject unsupported reparse paths.
- **Why:** Current security controls and create semantics are strongest for bounded local path.
- **Evidence:** SafeVault source and tests; OneDrive/Cloud Files official behavior R23-R24.
- **Alternatives:** arbitrary path write, allow all reparse points, always delegate through Obsidian plugin.
- **Trade-off:** OneDrive placeholders are unsupported until tested; direct path race remains an open security question.
- **Security effect:** Prevent path traversal/overwrite, but requires TOCTOU proof.
- **Future extensibility:** Add narrow Cloud Files state support if proven, not general reparse acceptance.
- **Confidence:** Medium; TOCTOU experiment is blocking.
- **What changes it:** A path-swap exploit or proof of safe handle-relative strategy.

## D08 — Append-per-source

- **Decision / recommendation:** Disable in first private V1; defer until cross-process, crash/disk, edited-note, Sync and recovery work passes.
- **Why:** More conflict and recovery risk than create-new; current code says experimental.
- **Evidence:** Current STATUS append audit explicitly excludes crash, power loss, disk failure and cross-process race; Obsidian Vault.process offers coordinated mutation [R13].
- **Alternatives:** Enable current append, use plugin API, arbitrary edit.
- **Trade-off:** More notes and no dedupe in first private build.
- **Security effect:** Avoids destructive lost update and uncertain retry risks.
- **Future extensibility:** Can add plugin-coordinated append as optional capability.
- **Confidence:** High.
- **What changes it:** Complete independent append matrix with recovery and sync proof.

## D09 — Sync semantics

- **Decision / recommendation:** Local success and provider remote sync are distinct states; BeamKeep V1 does not claim remote success.
- **Why:** The writer has no provider receipt.
- **Evidence:** Obsidian Sync docs R15; OneDrive states R23; current adapter returns local result only.
- **Alternatives:** Assume file watcher/upload implies sync, reimplement cloud sync.
- **Trade-off:** Less polished “instant anywhere” claim.
- **Security effect:** Honest consent and avoids silent retries/conflict damage.
- **Future extensibility:** A provider-specific capability may report remote confirmation later.
- **Confidence:** High.
- **What changes it:** Provider exposes operation-correlated durable receipt.

## D10 — Configuration store

- **Decision / recommendation:** Versioned strict JSON with atomic replacement and bounded backup; no SQLite in V1.
- **Why:** Small user config, easy diff/migration and existing implementation.
- **Evidence:** ConfigurationStore 1 MiB cap/validation in repository.
- **Alternatives:** SQLite, registry-only settings, cloud config.
- **Trade-off:** Need write conflict/revision control for multiple settings processes.
- **Security effect:** Treat user file as untrusted; never put credentials or captures there.
- **Future extensibility:** Move to SQLite only if history/journal/transaction need measured.
- **Confidence:** High.
- **What changes it:** Queue/history requiring indexed transactional data.

## D11 — Routing

- **Decision / recommendation:** Deterministic ordered hostname rules, configured default, then visible chooser; no AI.
- **Why:** Explainable and safe for research capture.
- **Evidence:** Existing hostname-rule basis; user prompt; browser provides URL context [R04].
- **Alternatives:** Hidden specificity sort, arbitrary regex, AI classifier.
- **Trade-off:** Host-only rules cannot distinguish pages within one site.
- **Security effect:** Page content cannot choose filesystem path or adapter address.
- **Future extensibility:** Add bounded predicates or optional model after deterministic result and with provenance.
- **Confidence:** High.
- **What changes it:** User task study shows domains alone are inadequate.

## D12 — Destination-neutral contract

- **Decision / recommendation:** Core CaptureEnvelope/RoutingDecision/Outcome and opaque DestinationRef; one compiled Obsidian implementation; no marketplace.
- **Why:** Preserves future intent without abstracting features no second adapter uses.
- **Evidence:** Current implementation dispatches directly to SafeVault and only accepts obsidian; user requires core neutral [current source].
- **Alternatives:** Path as universal destination, fully generic plug-in ABI immediately.
- **Trade-off:** A seam must be extracted after first integration is selected; not all future operations fit one interface.
- **Security effect:** Dynamic code loading avoided; capture cannot supply target path.
- **Future extensibility:** Add a second adapter and derive contract from two real uses.
- **Confidence:** High.
- **What changes it:** A second concrete destination is approved.

## D13 — Installer

- **Decision / recommendation:** NSIS per-user private alpha; package identity path only if Share receive or Shell integration enters scope.
- **Why:** Current installer has lifecycle protection and no normal elevation.
- **Evidence:** current PACKAGING.md and lifecycle smoke; package identity refs R17-R20.
- **Alternatives:** MSI/WiX, MSIX, sparse MSIX.
- **Trade-off:** No identity-dependent Windows integrations; unsigned private UX.
- **Security effect:** Installer remains an elevated trust boundary; exact registration ownership and signing required.
- **Future extensibility:** Transition to sparse/package identity with migration plan if feature requires it.
- **Confidence:** High for private scope.
- **What changes it:** Windows Share target or Explorer command committed to roadmap.

## D14 — Diagnostics

- **Decision / recommendation:** Structured allowlist of safe event codes, durations, operation UUID and version; no content, URL, path or raw exception text.
- **Why:** Troubleshoot without collecting research material.
- **Evidence:** Product privacy invariants; current protocol already avoids body in normal response.
- **Alternatives:** verbose request/exception log, automatic cloud telemetry.
- **Trade-off:** Some failures take more user-assisted reproduction.
- **Security effect:** Reduces secondary leakage and secret exposure.
- **Future extensibility:** Explicit local diagnostic bundle with preview and redaction review.
- **Confidence:** High.
- **What changes it:** A specific diagnostic need can be met by opt-in scoped data.

## D15 — Future Windows capture

- **Decision / recommendation:** Browser first; later prefer explicit clipboard action then Windows Share; no universal selected-text or UI scraping promise.
- **Why:** Documented integrations are app/shell-specific; explicit clipboard read is user initiated.
- **Evidence:** RegisterHotKey/clipboard/Share/Explorer docs R17-R22.
- **Alternatives:** global UI injection, accessibility scraping, shell handler presented as universal.
- **Trade-off:** Not every Windows app can supply selected text.
- **Security effect:** No continuous capture or app surveillance.
- **Future extensibility:** Ingress adapters normalize to CaptureEnvelope.
- **Confidence:** High.
- **What changes it:** A documented OS API with broad supported-app coverage is found and tested.

## D16 — MV3 chooser lifetime

- **Decision / recommendation:** Replace service-worker-global timer as sole pending state; use live popup flow or privacy-reviewed short-lived persistent state.
- **Why:** Worker termination cancels durable assumptions; user can lose uncaptured text.
- **Evidence:** Chrome lifecycle docs R06 and source review in R37.
- **Alternatives:** Keep in global, persist indefinitely.
- **Trade-off:** Popup UX complexity or transient storage/privacy design.
- **Security effect:** Limits content retention while ensuring clear expiry.
- **Future extensibility:** Reuse state machine for other browser protocols.
- **Confidence:** High.
- **What changes it:** Real browser test disproves suspension/drop risk for supported runtime (still avoid timer promise).

## D17 — Design vocabulary (accepted by the owner 2026-11-16)

- **Decision / recommendation:** "Atomic" means all-or-nothing only (configuration replace, journal intent, compaction publish). The smallest reusable unit is a **primitive**; a closed, exhaustive table of primitives keyed by a stored ID is a **registry**; **composition** is putting primitives together at configuration time or at the composition root. Atomic Design's atom/molecule/organism terms may be used only inside the WPF settings app, labelled as UI vocabulary.
- **Why:** BeamKeep's note appends are deliberately not atomic and report Partial; "make the writer atomic" would otherwise be ambiguous between "smaller" and "all-or-nothing", and the second changes failure semantics.
- **Evidence:** the 2026-11-16 MolliKey composition redesign research report (session artifact `reports/MolliKey composition redesign for BeamKeep.md`, not tracked in git), "Atomic means uncuttable operations"; MolliKey uses "atomic" only transactionally.
- **Alternatives:** Adopt Atomic Design terms project-wide; no fixed vocabulary.
- **Trade-off:** Contributors familiar with Atomic Design must translate.
- **Security effect:** Removes a review ambiguity on high-consequence write paths.
- **Future extensibility:** Registry names give later phases one place to add a mode or adapter.
- **Confidence:** High.
- **What changes it:** Owner prefers different terms.

## D18 — Closed-world data-driven design (accepted by the owner 2026-11-16)

- **Decision / recommendation:** Configuration stores only stable IDs that select compiled registry entries. No expression language, templates, plugins or runtime schema interpreter. A JSON Schema, if added, is documentation and a build-time code source only.
- **Why:** Gives MolliKey's "behaviour from data" benefits while preserving I2 (captured data never becomes config, paths or markup) and DEPENDENCY_POLICY's no-runtime-interpreter rule.
- **Evidence:** Redesign report, "Everything is data versus no plugins"; MolliKey's sealed `Effect` + exhaustive `EffectSemantics`.
- **Alternatives:** User templates, plugin packs, open rule engine.
- **Trade-off:** New behaviour still requires a code change and release.
- **Security effect:** No injection channel from configuration into code paths.
- **Future extensibility:** New primitive = one registry entry plus "every X has Y" coverage checks.
- **Confidence:** High.
- **What changes it:** An owner-approved need that cannot be met by a compiled primitive.

## D19 — Fail-closed configuration (accepted by the owner 2026-11-16)

- **Decision / recommendation:** Unlike MolliKey, BeamKeep never falls back to `.previous` or an older configuration automatically; unreadable or invalid settings stop capture and editing until the user reloads or recovers.
- **Why:** Capturing to a stale route is a silent misdelivery; a keyboard degrading gracefully is safe, a capture router is not.
- **Evidence:** Current `ConfigurationEditor`/`ConfigurationStore` behaviour and C3 checks; redesign report, Conclusion.
- **Alternatives:** MolliKey's generation fallback chain.
- **Trade-off:** A corrupted file needs a user action to recover.
- **Security effect:** No capture under configuration the user did not last approve.
- **Future extensibility:** An explicit, user-confirmed "restore previous settings" action remains possible.
- **Confidence:** High.
- **What changes it:** Owner-approved recovery UX that keeps the user in the loop.

## D20 — Test-runner spike before new test dependencies (accepted by the owner 2026-11-16)

- **Decision / recommendation:** Keep the zero-dependency console `Check(bool, name)` harnesses until a spike shows xUnit v3 (or another runner) preserves every ledger-cited check name exactly. Mutation testing (Stryker.NET), snapshot tests (Verify) and property tests (FsCheck) wait on that spike; accepting a new snapshot counts as a reviewed re-baseline.
- **Why:** `check-ledger.ps1` cites check names as literals; a runner migration that renames or drops them would silently weaken oracles.
- **Evidence:** DEPENDENCY_POLICY row "Unit tests"; redesign report, "Assets, tools and skills".
- **Alternatives:** Migrate now; never migrate.
- **Trade-off:** Delays mutation-score baselines.
- **Security effect:** Preserves oracle integrity.
- **Future extensibility:** Spike output becomes the migration checklist.
- **Confidence:** Medium.
- **What changes it:** Spike result.

## D21 — Configuration schema v2 deferred (accepted by the owner 2026-11-17)

- **Decision / recommendation:** Keep configuration at schema v1 for the alpha (option C of [CONFIGURATION_SCHEMA_V2_PROPOSAL](CONFIGURATION_SCHEMA_V2_PROPOSAL.md)). Notes keep the full normalized source URL; the settings app's Home page says so.
- **Why:** v2 is the riskiest redesign item: a persisted-format change that a v1 host refuses under `Disallow`, coupling host and app upgrades and rollbacks, for features not needed in the alpha.
- **Evidence:** Proposal §3 (compatibility), §5 (threat notes); characterization goldens for v1 configuration bytes.
- **Alternatives:** A (all three v2 members), B (source-URL privacy setting only).
- **Trade-off:** Users cannot choose to omit query parameters from saved notes yet.
- **Security effect:** No new format surface; the privacy consequence is disclosed instead of configurable.
- **Future extensibility:** Option B remains the smallest next step; the proposal lists its order of work.
- **Confidence:** High.
- **What changes it:** A user need for the privacy setting, or another v2 member becoming necessary.
