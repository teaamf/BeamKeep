# BeamKeep Windows production plan

Status: architecture direction accepted; implementation plan is evidence-backed but not ready to freeze at the provider-compatibility boundary.

This plan applies the user's settled product direction: BeamKeep is an installed Windows desktop application; browser research is the first capture workflow; Obsidian is the first deep destination; capture, routing, and delivery contracts must not be named after Obsidian; and future network destinations belong behind destination adapters. “Local” describes the first write mechanism, not the product's permanent boundary. Obsidian Sync and OneDrive remain external services whose behavior must be tested independently.

The current repository is an unsigned private alpha, not a production-ready product. It already has a WPF settings application, a TypeScript Manifest V3 extension, a per-user Native Messaging host, a strict bounded JSON protocol, local NTFS create-new delivery, experimental append, and a hardened per-user installer. The current implementation remains Obsidian-only in configuration and directly dispatches into SafeVault. These are facts about the slice, not claims of a finished adapter architecture. See [current-state evidence](../STATUS.md), [protocol evidence](../SLICE_CONTRACT.md), and [packaging evidence](../PACKAGING.md).

## Corrected product definition

BeamKeep is a user-controlled knowledge-routing system installed on Windows. A user invokes an explicit capture action in a browser, BeamKeep receives the selected passage and browser-observed source context, applies deterministic user-authored routing and a safe transformation, and delivers it to an authorized external knowledge destination. It reports local or remote delivery only to the extent the destination can prove it. The browser extension is one ingress adapter; WPF is the settings and authorization surface; the native host is the short-lived execution bridge; Obsidian is the first destination.

The user remains in the source browser after capture. The first supported workflow is selected text, page URL and title, a browser context-menu command or browser shortcut, deterministic routing, and one local Markdown note. No browsing history collection, continuous DOM monitoring, clipboard polling, AI, BeamKeep cloud, or universal Windows context-menu promise is included.

## Settled decisions

| Decision | Plan |
|---|---|
| Product host | Windows 11 x64, C#/.NET 10 LTS, WPF settings app, standard-user per-user install. Recheck supported SDK patch when implementation starts. |
| First ingress | Chrome and Edge stable, Manifest V3, explicit context-menu capture and one browser command, then Native Messaging. |
| Process shape | WPF settings process is normally closed after configuration. Browser launches a short-lived Native Messaging host for each connected session. No broker, service, localhost server, or driver absent evidence. |
| First destination | Obsidian vault via an authorized local Markdown target. Compare official Obsidian URI and CLI paths in the feasibility experiment before freezing delivery details. |
| Routing | Deterministic, ordered, data-driven rules; explicit rule, then configured default, then chooser. Never silently discard an unmatched capture. |
| Sync | BeamKeep's confirmed local write is separate from Obsidian Sync/OneDrive remote completion. No remote-success claim without a provider signal. |
| Security | Browser sends only an explicit capture; configuration is not writable over Native Messaging; capture values never become paths or executable templates; bounded framing and strict schemas; diagnostics omit capture body and URL. |
| Extensibility | Stable domain contracts, one coherent Obsidian writer in V1. Do not build a plugin marketplace or pretend that the current SafeVault dispatch is a general adapter framework. Add a real adapter boundary when an independently useful second destination is selected. |

## Assumptions deliberately rejected

The earlier supplied research report's Android-first MVP is superseded by the user's Windows decision. Local-only is not the product boundary. A universal right-click option in arbitrary Windows programs is not supported by a documented general API. A successful local write does not prove synchronization. “Exactly once” is not a truthful general guarantee. An abstract adapter with every operation is not a useful V1 deliverable. Append-per-source is not production-safe merely because same-process tests and a bounded blind audit passed. Obsidian Web Clipper already covers much of the browser clipping workflow, so BeamKeep's incremental value must be measured instead of assumed.

## Research and rationale

The browser is the first workflow because the value proposition starts where research happens, and Chromium provides explicit context-menu, command, active-tab, and Native Messaging primitives. That does not imply persistent page access. Native Messaging is a real install and release-coupling cost: the host manifest, registry registration, and exact extension origin must agree for Chrome and Edge. The short-lived host is simpler than a permanently running broker but means delivery feedback must be designed around a request/response transaction.

The strongest product objection is feature overlap: Obsidian Web Clipper already supports toolbar, hotkey and context-menu entry; selection/highlights; templates and URL/schema-based template triggers; vault/folder selection; create, existing-note append and daily-note behavior. BeamKeep remains justified only if its Windows settings and routing policy are meaningfully better for the user's intended workflow, especially when it grows to independent destinations. This is an explicit validation risk, not a reason to reopen the user's settled host choice. [Official capture](https://obsidian.md/help/web-clipper/capture), [templates](https://obsidian.md/help/web-clipper/templates).

For V1, keep a small WPF app and direct local create-only writer as the reference path while running an Obsidian integration spike comparing direct filesystem create, official URI, and the newly documented Obsidian CLI. The CLI now exists but requires the Obsidian 1.12 installer and explicit enablement; it may improve live-app integration while imposing a runtime/version dependency. Do not select append as a default until conflict, multi-process, crash, disk-full, Sync, and OneDrive evidence is complete. [Obsidian CLI](https://obsidian.md/help/cli), [URI](https://help.obsidian.md/Extending%2BObsidian/Obsidian%2BURI).

## Architecture map

See [architecture diagrams](ARCHITECTURE_DIAGRAMS.md), [Windows architecture](WINDOWS_ARCHITECTURE.md), [browser architecture](BROWSER_ARCHITECTURE.md), and [destination contract](DESTINATION_ADAPTER_SPEC.md). Domain data is independent from any destination path. A destination profile resolves to a user-authorized opaque reference; only the destination implementation converts that into a path or API address.

## Implementation order

1. Close feasibility blockers below and compare BeamKeep with the user's normal Web Clipper task.
2. Freeze product contract, versioned domain schema, native protocol, and create-only delivery semantics.
3. Fix the service-worker chooser lifetime before promising an interactive fallback.
4. Implement the create-only browser-to-Obsidian vertical slice with fresh operation IDs and no automatic retry after an unknown result.
5. Finish WPF onboarding, deterministic rule editor, destination validation, actionable feedback, and accessibility.
6. Independently review file/path security, protocol, privacy, installer, and failure outcomes; run fuzz, failure-injection, and concurrency suites.
7. Complete private install/e2e tests and assess only for private testing. Public distribution, signing, browser-store publication, update infrastructure, and provider compatibility are separate later gates.

The task dependency graph and per-task contracts are in [IMPLEMENTATION_TASK_GRAPH.md](IMPLEMENTATION_TASK_GRAPH.md); the stage plan is in [PHASED_ROADMAP.md](PHASED_ROADMAP.md).

## Full report in the requested order

The detailed report is split into reviewable documents. Read these sections in this order:

1. Corrected product definition — [PRODUCT_CONTRACT.md](PRODUCT_CONTRACT.md)
2. Settled decisions — this plan, followed by [DECISION_LOG.md](DECISION_LOG.md)
3. Rejected assumptions — this plan and [RISK_REGISTER.md](RISK_REGISTER.md)
4. Research findings — [RESEARCH_LEDGER.md](RESEARCH_LEDGER.md) and [SOURCE_VERSION_MATRIX.md](SOURCE_VERSION_MATRIX.md)
5. Browser-first rationale — [PRODUCT_CONTRACT.md](PRODUCT_CONTRACT.md) and [OBSIDIAN_INTEGRATION_REPORT.md](OBSIDIAN_INTEGRATION_REPORT.md)
6. Windows desktop architecture — [WINDOWS_ARCHITECTURE.md](WINDOWS_ARCHITECTURE.md)
7. Browser-extension architecture — [BROWSER_ARCHITECTURE.md](BROWSER_ARCHITECTURE.md)
8. Windows-to-browser bridge — [NATIVE_MESSAGING_PROTOCOL.md](NATIVE_MESSAGING_PROTOCOL.md)
9. Obsidian integration — [OBSIDIAN_INTEGRATION_REPORT.md](OBSIDIAN_INTEGRATION_REPORT.md)
10. Obsidian Sync — [OBSIDIAN_SYNC_COMPATIBILITY_PLAN.md](OBSIDIAN_SYNC_COMPATIBILITY_PLAN.md)
11. OneDrive — [ONEDRIVE_COMPATIBILITY_PLAN.md](ONEDRIVE_COMPATIBILITY_PLAN.md)
12. Domain contracts — [DOMAIN_MODEL.md](DOMAIN_MODEL.md)
13. Routing — [ROUTING_SPEC.md](ROUTING_SPEC.md)
14. Transformation — [TRANSFORMATION_SPEC.md](TRANSFORMATION_SPEC.md)
15. Destination architecture — [DESTINATION_ADAPTER_SPEC.md](DESTINATION_ADAPTER_SPEC.md)
16. Filesystem and concurrency — [FILESYSTEM_SECURITY_SPEC.md](FILESYSTEM_SECURITY_SPEC.md)
17. Security — [THREAT_MODEL.md](THREAT_MODEL.md) and [RELEASE_GATES.md](RELEASE_GATES.md)
18. Privacy — [PRIVACY_DATA_FLOW.md](PRIVACY_DATA_FLOW.md)
19. UX — [UX_ARCHITECTURE.md](UX_ARCHITECTURE.md)
20. Accessibility — [ACCESSIBILITY_PLAN.md](ACCESSIBILITY_PLAN.md)
21. Testing — [TEST_STRATEGY.md](TEST_STRATEGY.md)
22. Fuzzing and adversarial testing — [FUZZING_PLAN.md](FUZZING_PLAN.md)
23. Benchmarking — [BENCHMARK_PLAN.md](BENCHMARK_PLAN.md)
24. Toolchain and dependencies — [DEPENDENCY_POLICY.md](DEPENDENCY_POLICY.md) and [SBOM_PLAN.md](SBOM_PLAN.md)
25. Packaging and updates — [PACKAGING_PLAN.md](PACKAGING_PLAN.md)
26. Agent/team architecture — [PHASED_ROADMAP.md](PHASED_ROADMAP.md)
27. Development workflow — [PHASED_ROADMAP.md](PHASED_ROADMAP.md)
28. Architecture gates — [RELEASE_GATES.md](RELEASE_GATES.md)
29. Implementation task graph — [IMPLEMENTATION_TASK_GRAPH.md](IMPLEMENTATION_TASK_GRAPH.md)
30. Private-release acceptance — [RELEASE_GATES.md](RELEASE_GATES.md)
31. Future Windows ingress — explicit clipboard, Windows Share, Explorer files, and application adapters are staged in [PLATFORM_FEASIBILITY.md](PLATFORM_FEASIBILITY.md); universal selection scraping is rejected.
32. Future destinations — Notion, OneNote, Joplin, Logseq, Markdown folders and HTTP APIs remain future compiled adapters; see [DESTINATION_ADAPTER_SPEC.md](DESTINATION_ADAPTER_SPEC.md).
33. Deferred capabilities — [PRODUCT_CONTRACT.md](PRODUCT_CONTRACT.md)
34. Risk register — [RISK_REGISTER.md](RISK_REGISTER.md)
35. Decision log — [DECISION_LOG.md](DECISION_LOG.md)
36. Concrete implementation sequence — [IMPLEMENTATION_TASK_GRAPH.md](IMPLEMENTATION_TASK_GRAPH.md) and [PHASED_ROADMAP.md](PHASED_ROADMAP.md)

## Blocking feasibility experiments

Before architecture freeze and the full implementation program, complete and record:

1. Packaged-extension end-to-end capture in current stable Chrome: context-menu selection and browser command, exact installed extension origin, host launch/response, browser restart, and no automatic resend on lost response.
2. Repeat the same flow independently in current stable Edge, including the actual installed Edge origin and registry view/fallback behavior.
3. Force MV3 service-worker suspension after an unmatched capture and prove the chooser remains correct without silently dropping content; choose a transient popup or an explicitly privacy-reviewed short-lived store and test restart/expiry semantics.
4. In a disposable Obsidian vault, compare direct create, Obsidian URI, and official CLI for app open/closed behavior, create and append capability, Unicode/percent encoding, receipt evidence, Obsidian file observation, and conflict outcomes. Select one create-only V1 path from results.
5. Test that chosen local writes are observed by Obsidian when open and closed; then separately test Obsidian Sync active/offline/concurrent-edit/conflict conditions. Record local success separately from Sync completion.
6. Test OneDrive-backed vaults separately for locally available, always-available, and online-only placeholder states, offline capture, hydration behavior, concurrent sync, conflict copy, reparse tag/state, and retry/unknown outcome. Do not relax the blanket reparse refusal until positive identity/containment tests prove a precise policy.
7. Run the verified unsigned installer as a standard user on a clean supported Windows profile, install/enable each unpacked extension, validate onboarding and registration, then uninstall and verify settings/vault preservation.

## Release recommendation

The plan is deliberately not ready for architecture freeze yet because the seven experiments listed above can change the Obsidian write mechanism, scope of sync compatibility, safe OneDrive policy, and chooser UX. Non-provider work (contract cleanup, code review, benchmark harness, and UI/accessibility inventory) may be prepared, but the product's delivery architecture and any compatibility claim must remain provisional until those experiments close. No other item is treated as an implementation blocker.

PLAN NOT READY — REQUIRED EXPERIMENTS REMAIN
