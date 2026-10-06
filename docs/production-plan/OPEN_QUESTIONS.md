# Open questions

Settled direction (Windows desktop, browser-first, Obsidian-first, future destination-neutral core) is not an open question and should not be asked again.

| ID | Question | Owner | Resolution evidence / stage |
|---|---|---|---|
| OQ01 | What incremental task value makes BeamKeep worth installing beside Obsidian Web Clipper? | Product/UX | F01 task comparison; Stage 0 |
| OQ02 | Which create mechanism is best: direct file, official URI, or official CLI? | Obsidian/Destination | F04 open/closed, receipt, observation, encoding, privacy measurements |
| OQ03 | Should V1 retain full URL query/fragment in saved provenance by default? | Product/Privacy | Choose default after query-sensitivity task study; document opt-in and tests |
| OQ04 | Should an unmatched capture invoke a popup chooser or require a default destination first? | UX/Browser | F03 stable worker-suspension experiment and task usability |
| OQ05 | What operation history is needed to recover UNKNOWN without storing captured content? | Domain/UX | Protocol state design; validate receipt metadata suffices |
| OQ06 | Does V1 support Sync/OneDrive-backed vaults or describe them as unverified? | QA/Filesystem Security | Separate F05 reports; compatibility claim per state |
| OQ07 | Is safe handle-relative creation feasible with current supported Windows APIs and current-user permissions? | Filesystem Security | Race probe and API experiment; blocks writer security approval |
| OQ08 | When is APPEND_PER_SOURCE valuable enough to pay for journal/recovery/plugin complexity? | Product/Obsidian | C09 outcomes plus user task comparison |
| OQ09 | What is the first second destination that justifies a formal adapter extraction? | Product/Domain | User demand and a funded destination spike; not Stage 3 prerequisite |
| OQ10 | Should a later Windows Share target justify sparse package identity or a full MSIX transition? | Windows Architecture/Release | Only after Share is prioritized and source-app coverage demonstrated |
| OQ11 | Which extension distribution channel and exact stable IDs will be used for private/public builds? | Release/Browser | Store/publisher decision; exact origin end-to-end proof |
| OQ12 | What numeric p95 capture budget fits user perception on target hardware? | Performance/UX | Q03 baseline plus user study; do not guess beforehand |
| OQ13 | What tested Windows editions/build range will private testers use? | QA | Clean environment matrix and supported OS inventory |
| OQ14 | Which settings should be portable/exportable, and how should destination authorization be re-established on another PC? | UX/Privacy | Import/export design; future network/cloud work only |

Each answer records owner, evidence, decision date, and a link to its ADR. These questions concern implementation choices and compatibility, not the already-settled desktop product format.
