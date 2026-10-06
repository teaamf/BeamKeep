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

The illustrated [current UI guide](../../output/ui/BeamKeep-Visual-Guide.html) complements the historical 2 October full feature guide. Current machine evidence and source hashes are under artifacts/ui-review-2026-10-05. No new live browser/Obsidian recording, representative usability study, Narrator qualification, clean installer lifecycle, filesystem race campaign or provider experiment is claimed. The [private beta milestone](../production/PRIVATE_BETA_CANDIDATE.md) records the empirical promotion conditions and journal steady-state risk.
