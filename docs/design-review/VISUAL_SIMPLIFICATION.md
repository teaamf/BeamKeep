# BeamKeep visual interface revision

The 5 October revision addresses the user's criticism that the interface explained too much. The working model is selection → place → note. The desktop prepares places and website routes; the extension captures and reports the result. The native protocol, storage IDs, write modes and save authority are unchanged.

Pictures and spatial relationships now carry more of the interface. Short labels remain for ambiguity and critical save outcomes. A folder, paper, star, arrow, question mark and trash symbol do not establish universal comprehension. Ease of use for people who cannot read still needs representative human testing; no such claim is qualified by this work.

## Supplied tips reviewed for this revision

The earlier [550-item assessment](TIP_REVIEW.md) remains the complete ordered review of the four supplied documents. This revision revisits the tips most directly implicated by the feedback, one by one. These are design recommendations, not authority to expand the product or publish it.

| Tip | Decision | Concrete change |
|---|---|---|
| E011 focused design under stress | Agree | Put the result symbol, brief outcome and next action first. Unknown/partial guidance remains immediately visible. |
| E079 accurate mental models of trust | Agree | A check means an original local receipt. Sync stays unconfirmed. Unknown never uses the success symbol. |
| I062 reveal complexity progressively | Agree | Destination/rule forms appear when adding or editing; setup, preview, mode constraints and recovery detail expand on demand. |
| I063 consistent visual framework | Agree | Shared vector strokes, flow diagrams, route rows, icon buttons and disclosure controls replace page-specific explanatory layouts. |
| U005 affordance | Adapt | Familiar Windows controls, selected-mode check marks, visible focus, substantial targets and button borders accompany the icons. No assumption that an unfamiliar icon teaches itself. |
| U094 iconic representation | Adapt and correct the earlier overly textual implementation | Vector folder/note/source diagrams, stars, arrows and tool symbols now carry action meaning. Critical outcomes and ambiguous choices retain short labels, tooltips and full accessible names. |
| U116 mental model | Agree | Home shows a selected passage moving into a place and a note. Rules show a website pointing to its configured place. |
| U147 progressive disclosure | Agree | Full backend/session guidance remains verbatim under popup Details. Safe inspection advice for unknown/partial saves is visible before expanding. |
| U148 progressive subtraction | Agree | Remove repeated instructions, taglines, always-open add forms and long full paths from the primary view. Preserve the actual path in a tooltip. |
| U155 recognition over recall | Agree | Save modes use recognizable page pictures; destinations keep user-given names; a star marks the fallback route. |
| P014 easy-to-change design | Agree | Visual components live in Ui.Visuals; page modules retain task logic. A separate configuration-store constructor supports a real isolated review window. |
| P015 DRY | Adapt | Share actual icon/flow/action/disclosure behavior. Preserve existing shared WriteModes validation. Do not merge unrelated adapter and presentation responsibilities merely to reduce line count. |
| P044 decoupled code | Agree | Popup presentation is a small pure mapping; lifecycle, correlation, receipt lookup and no-resend logic remain in their existing modules. |
| P090 test early and automatically | Agree with evidence limits | Actual browser-rendered fixtures caught an SVG/control ID collision missed by mocked tests. Repair and duplicate-ID assertions cover it. UI screenshots and regression counts do not qualify production or low-literacy usability. |

## What changed

- Home, Places, Rules, Browser and Help replace longer navigation labels. Each has a vector symbol.
- Places use compact folder/note rows with star, check and remove actions. Several destinations fit on one screen. Add exposes three selectable pictures: New note, One note and By page. Append options retain visible Experimental labels.
- Rules use website → place rows, ordered controls and an expandable preview. Settings still save immediately, reject stale revisions and support Undo.
- The popup leads with a large state symbol and concise label. A retained operation offers Check last save; it does not expose a connection action that would replace the visible save outcome. Complete guidance is retained under Details. Browser session expiration and focused chooser preservation remain unchanged.
- Icon buttons have tooltips and automation names. Accessible names include visible labels for voice control, while icon-only actions retain their full purpose. Mode tiles remain native radio buttons; Tab/arrows/Space and a selected check mark support keyboard use. High-contrast colors are used for desktop symbols; the popup uses current-color SVG and forced-color styling.

## Evidence and limits

The Windows review app uses its own synthetic configuration directory and vault under artifacts/ui-review-2026-10-05. It does not replace the user's configuration. Real UI observations cover the five pages, first-run form, default change and Undo, name-based picker enabling and keyboard mode selection. The helper's reported focused element did not always match the visible keyboard focus; keyboard evidence uses visible focus and the resulting picker change. One clipboard-based typing attempt produced unintended text in the uncommitted synthetic field; it was replaced using direct value setting, with no capture or settings save. That intermediate screenshot is not included in the guide.

Popup images are actual browser renders of the built extension assets with synthetic state responses. Ten normal/forced-color fixtures check duplicate IDs, no horizontal overflow, full details, 44-pixel button targets and long destination labels. They do not exercise Native Messaging or stable Chrome/Edge. The full application regression suite and packaged-host smoke remain separate evidence.

The illustrated [current UI guide](../../output/ui/BeamKeep-Visual-Guide.html) complements the historical 2 October full feature guide. Historical 5 October machine evidence and source hashes are under `artifacts/ui-review-2026-10-05`, while the 6-page November–December 2026 rendered captures and popup fixture evidence live under `artifacts/ui-review-2026-12-01`. No new live browser/Obsidian recording, representative usability study, Narrator qualification, clean installer lifecycle, filesystem race campaign or provider experiment is claimed. The [private beta milestone](../production/PRIVATE_BETA_CANDIDATE.md) records the empirical promotion conditions and journal steady-state risk.

## 6-Page UI & Journey Addendum (Nov–Dec 2026)

Cross-references: [UX architecture](../production-plan/UX_ARCHITECTURE.md) and [Visual interface candidate status](../production/UI_CANDIDATE_STATUS.md).

### `§U1` Journey Outcomes (6-Page Nov–Dec 2026 Additions)

- **Capture (`Quick capture`, `Ctrl+2`):** Explicit desktop save without a browser; clipboard text is read solely when clicking **Paste from clipboard** (`I1`). Blank **Source URL** writes clean local desktop provenance while valid HTTP/HTTPS URLs apply `RoutingEngine`. `I8` clears drafts unconditionally on `Confirmed` even if the user navigates off-page, and `P-A3` `quickCaptureInFlight` locks all 7 interactive controls while saving.
- **Browser (`Check browser setup`, `Ctrl+5`):** Read-only HKCU + host handshake verification via `BrowserSetupChecker` (**Check browser setup**), context-aware **Setup steps · Installed app** (`Extension\`) vs **Setup steps · Developer build** (`extension\dist`), and clipboard-busy guarded **Copy extension path**.
- **Places (`Last checked`, `Send test capture` / `Remove test note`, `Ctrl+3`):** **Check destination** persists `Last checked` timestamps in `destination-checks.json` without mutating `configuration.json`. **Send test capture** + **Remove test note** exercises real/removable test file creation for **New note** and **By page** (**One note** intentionally omits test writes). `P-A3` `settingsEpoch` + destination-existence fencing prevents deleted-destination resurrection.
- **Help (`Recovery files`, `Ctrl+6`):** Displays the settings directory, `.previous` snapshot inspection, explicit **Restore previous settings**, **Archive unreadable settings & reset** (`configuration.json.corrupt-*`), and clipboard-guarded **Copy diagnostic summary** (`DiagnosticLog.BuildSanitizedSummary` with `>= 80%` / `>= 100%` journal ceiling warnings).
- **Startup Corrupt Banners (`P-A2`):** **Home**, **Capture**, **Places**, and **Rules** all render `AddCorruptSettingsBanner()` (`"Saved settings could not be read"` + **Open Help and recovery** + **Reload**) when `editor.LoadError is not null`, while **Help** auto-expands **Recovery files**. Mid-session disk corruption preserves `LoadError == null` and fails closed via `CONFIGURATION_UNREADABLE`.

### `§U3` / `§V1` Screen, Route & State Matrix

| Surface | Covered Views & States | Key Controls & Invariants |
|---|---|---|
| WPF Desktop (6 pages) | `Home`, `Capture`, `Places`, `Rules`, `Browser`, `Help` across `empty`, `configured`, `in-flight`, `corrupt`, and `840x620` compact | `Ctrl+1`–`Ctrl+6`, `F5` Reload, `Ctrl+Z` Undo (outside text boxes), `Tag`-based focus preservation, startup corrupt banners (`P-A2`), window-level async/epoch fencing (`P-A3`) |
| MV3 Extension Popup | `ready`, `needsDestination` (`chooser`), `saving`/`checking`, `confirmed`, `rejected`, `unknown`, `partial`, `unavailable` (normal + `forcedColors: active`) | `<details>` auto-expanded on `rejected`/`unknown`/`partial`/`unavailable`; `#check` (`Connect`) visible on `ready`/`confirmed`/`rejected` (and visible-disabled on `unavailable`), hidden on `needsDestination`/`unknown`/`partial`/`saving`/`checking`; 44px+ targets, no horizontal overflow |

### `§U4:47` Inapplicable-State Rationales

- **`offline` / network-sync state:** `NOT_APPLICABLE` — BeamKeep V1 is strictly local-only (`I6`, `D03`, zero cloud backend or network client); `"Saved locally"` reflects verified local write evidence only (`I9`, `D6`).
- **Remote `loading` skeleton state:** `NOT_APPLICABLE` — `ConfigurationStore.Load()` reads bounded (`<= 1 MiB`) local JSON synchronously; only user-triggered probes/writes enter explicit `in-flight` text states (`Checking…`, `Checking browser setup…`, `Writing test note…`, `Saving locally…`).
- **Multi-user / cloud-account / history-browser states:** `NOT_APPLICABLE` — single-user local app (`I10`, `D10`); `operations-v1` is metadata-only replay protection, not user-browsable history; AI/LLM behavior is out of scope (`§U9`).

### `§U5` / `Q2` Boundary

Synthetic `RUNTIME_TOOL` screenshots (`artifacts/ui-review-2026-12-01/` and [BeamKeep-Visual-Guide.html](../../output/ui/BeamKeep-Visual-Guide.html)) and automated UIA checks (`check-uia-names.ps1`, `BeamKeep.E2E.UiaTests`) verify semantic/outcome/rendered layout at 96 DPI, but do **not** close manual `Q2` (Narrator screen-reader wording, real Windows High Contrast themes, 100–200% DPI scaling) or `Q1` (live stable Chrome/Edge qualification).
