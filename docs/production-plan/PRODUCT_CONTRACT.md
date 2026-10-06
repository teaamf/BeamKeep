# Product contract

## Promise

BeamKeep helps a user move an explicitly selected piece of information from its source into an authorized knowledge destination, preserving useful provenance and applying understandable routing rules. Its first complete journey is browser research to an Obsidian vault on Windows.

## Product boundaries

- BeamKeep is the installed Windows application and routing system.
- The browser extension is a thin, user-invoked capture adapter, not the product.
- Windows is the first host platform, not a promise that data must always remain only local.
- Obsidian is the first deeply supported destination, not a domain-model dependency.
- Obsidian Sync and OneDrive are external sync environments. BeamKeep initially reports its local delivery result only.
- Future API destinations are adapter work. A BeamKeep cloud backend is not a prerequisite.

## First milestone

Supported environment: Windows 11 x64, standard user, Chrome and Edge stable, current pinned .NET 10 LTS SDK, WPF settings app, MV3 extension. User chooses and authorizes a vault location. The extension offers context-menu selected-text capture and one configurable browser command. It sends text, current page URL, title, and UTC capture time only after invocation. BeamKeep routes with ordered host rules, configured default, then an explicit chooser; renders a fixed quote-with-source note; creates one new file under an authorized folder; returns a sanitized local result.

V1 shall default to CREATE_NEW. Append is not enabled for private users until its separate crash, cross-process, user-edit, and sync gates pass. The current append implementation is experimental and is not equivalent to an approved product guarantee.

## Invariants

1. No background browsing history, continuous DOM collection, or clipboard listener.
2. Captured text and URLs are data, never paths, config, templates, or commands.
3. Native messages are bounded, versioned, strictly validated, and tied to the invoking extension origin.
4. Browser capture cannot change destinations, authorization, or rules.
5. A destination is selected from settings-owned profile IDs; browser content cannot invent its address.
6. No data leaves the device through BeamKeep V1.
7. No normal diagnostic includes captured text, URL query, title, or rendered Markdown.
8. Unknown commit is not automatically retried.
9. “Saved” means local destination evidence only; remote sync status is a distinct outcome.
10. The app runs as the current standard user without elevation.

## Explicitly out of scope

AI or remote LLM, BeamKeep account/cloud, automatic background retries, arbitrary note update/delete, broad UI scraping, universal right-click injection, clipboard monitoring, service/driver/local server, Firefox/ARM64/Windows 10, network destinations, generic marketplace, public distribution, auto-update service, and collaboration.

## Success and product validation

Technical acceptance is defined in [RELEASE_GATES.md](RELEASE_GATES.md). Product acceptance also requires a short task comparison against the official Obsidian Web Clipper: install/setup effort, number of user actions, routing clarity, capture fidelity, error recovery, and whether a user can state a BeamKeep advantage. If no incremental value is observed, preserve the user's Windows host preference but reconsider whether the product should ship as a standalone tool or as an integration.

## Terminology

Use “capture” for the explicit source action, “destination profile” for a settings-owned target, “route” for the deterministic selection, “local write confirmed” for a verified local mutation, and “remote sync confirmed” only when a sync provider supplies positive evidence. Avoid “teleport succeeded” as an ambiguous status.
