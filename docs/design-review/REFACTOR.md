# Design and code refactor - 2 October 2026

## Assessment

All 550 numbered advice items from the four supplied documents were assessed in source order. [TIP_REVIEW.md](TIP_REVIEW.md) includes the supplied advice and agentic interpretation, a distinct rationale, decision, and related source files for every item. Counts: 228 applied/reinforced, 147 adapted with limits, 61 preserved, 20 deferred, 94 not applicable. Documents are recommendations, not authorization for delegation or unrelated product work.

## Result

The settings app now follows the researcher workflow through Overview, Destinations, Website rules, Browser setup, and Help and recovery. A shared palette, typography, action styles, labeled native fields, accessible choice names, focus indicators and live feedback replace the previous scattered presentation. Conditional mode guidance explains separate notes, an editable existing note and experimental managed source notes. Native pickers identify both steps. New pages start at the top; a populated destination filter remains available after its list becomes shorter.

Rules now support inline editing, pausing, ordered movement and a no-write preview showing the actual matched rule or fallback. Forms require valid input and an explicit destination, explain errors inline and preserve drafts across page navigation. Destination checks describe what was inspected without implying a write test or sync. Removal prompts preserve notes and default to No.

ConfigurationEditor separates persistence and state from the UI. It retains up to 20 successful settings snapshots for guarded undo. Failed saves, broken configuration and stale revisions preserve disk/current state. Reload clears the local undo history. SettingsWindow is split into page files; Ui and Theme.xaml centralize controls and styling. A shared WriteModes catalog keeps stable IDs, validation and descriptions consistent. Core routing exposes matched-rule provenance for the preview and accepts normalized pasted HTTP(S) addresses when editing a rule. Native file-delivery safeguards remain in their existing modules.

The extension popup shares the restrained visual style, semantic groups, visible focus and clear capture instructions. Its existing session recovery, chooser expiry and receipt behaviour are preserved. No cloud sync, global Windows capture, clipboard monitoring, agent platform or telemetry was introduced.

## Validation and documentation

The automated suite passed 43 core checks, 121 Windows integration checks, 23 extension tests and two release-promotion assertions. Coverage added for domain parsing, rule-match provenance, guarded settings edits, undo/conflicts, bounded history and invalid configuration. Publishing and extension compilation passed. Final package/installer verification is recorded in artifacts/design-review; this is an unsigned alpha, not a public release.

Live native checks covered the overview, mode-dependent destination form, destination check, ordered rules, inline edit/cancel, a subdomain routing preview, setup/help, focus and page navigation. One synthetic selection travelled through the real Chrome for Testing extension and packaged host to a verified note. Five other synthetic examples used real NativeSession delivery. The new guide vault's existing log was opened in Obsidian and showed original text plus X/Y captures. Earlier walkthrough notes/video were preserved. Original app destinations/rules were restored using the configuration revision guard; the guide notes remain in their dedicated vault.

The 16-page searchable PDF and matching self-contained HTML describe built features, dependencies, setup, use and recovery with 12 actual screenshots. The PDF has section bookmarks; every rendered page was inspected. A diagram layout issue was fixed, and final pixel comparisons verified the other 15 pages were unchanged. The web guide passed image decoding, screenshot zoom, anchor navigation and width checks at 1200, 720 and 390 pixels. Source: feature-guide.json; builder: scripts/build-feature-guide.py. Output: output/pdf/BeamKeep-Feature-Guide.pdf and .html.

Comprehensive accessibility/usability/performance studies, stable Chrome/Edge, external sync, power-loss/disk-full and adversarial filesystem-race qualification remain open. The guide explicitly separates supported behaviour from future integrations and unqualified compatibility.
