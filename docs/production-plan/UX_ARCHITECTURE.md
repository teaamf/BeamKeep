# UX architecture

## First run

1. Explain BeamKeep as an installed Windows app with a browser extension.
2. Offer “Choose Obsidian vault” and local Markdown destination setup. Explain that BeamKeep writes locally and does not verify Sync or OneDrive upload.
3. Ask whether to retain the full source URL in saved notes because query parameters can identify searches or accounts.
4. Offer a test destination check that does not write a note, then a clearly labeled test capture the user can remove.
5. Guide Chrome and Edge extension loading/enablement for private alpha; verify host handshake in-app and report which browser is ready.
6. Start with a default destination or no default. Explain rule precedence and show a preview of a sample route.

## Browser capture

Right-click selected text and choose BeamKeep. A browser command invokes the same pipeline. On success, show brief badge feedback without stealing focus: destination label and “Saved locally.” On failure, popup explains a single corrective action. On unknown commit, say the save may have happened and guide the user to inspect rather than recapture automatically.

No route: show configured destination choices with labels and current routing reason. Don't let page title or content populate a destination name. The chooser must survive worker suspension as specified in [BROWSER_ARCHITECTURE.md](BROWSER_ARCHITECTURE.md); otherwise capture is refused or visibly expires.

## Rules

Non-programmer editor: ordered list, enabled checkbox, match hostname, include-subdomains checkbox, destination dropdown, move up/down controls, explanation preview, test against example URL. No regex or scripting in V1. Warn on overlapping predicates and show which earlier rule wins. Rule order should be keyboard accessible.

## Destination authorization

Destination page shows safe display name, selected vault and relative folder, validation time/state, and local write capability. Never imply that a “check” verified Sync, write permissions, or future file identity beyond what the test actually performed. Removing a profile removes configuration only and never deletes notes.

## Status, error and recovery language

Use separate state labels: Ready, Needs destination, Saved locally, Rejected before write, Partial write, Outcome unknown. Error details use safe error codes plus user action; hide exception text and full paths by default. Host missing, wrong extension origin and unsupported page have separate setup guidance.

## Product comparison

Run comparable research tasks in BeamKeep and Obsidian Web Clipper. Record setup burden, actions, route transparency, note quality and recoverability. Do not claim a time-saving advantage from aspiration alone.

## Quick capture, recovery and inapplicable states

The current six-page desktop interface adds **Capture** (`Quick capture`), **Browser → Check browser setup**, **Places → Send test capture / Remove test note**, **Help → Recovery files**, and startup corrupt-settings banners (`P-A2`) across **Home**, **Capture**, **Places**, and **Rules**. See the [visual simplification addendum](../design-review/VISUAL_SIMPLIFICATION.md) and the [illustrated visual guide](../../output/ui/BeamKeep-Visual-Guide.html).

Inapplicable UI states (`§U4:47`): `offline`/network-sync states are not applicable because V1 is strictly local-only (`I6`/`D03`); remote `loading` skeletons are not applicable because bounded (`<= 1 MiB`) local JSON loads synchronously while async probes/saves show explicit `in-flight` text; multi-user/cloud-account and history-browser states are not applicable (`I10`/`D10`, `operations-v1` is replay protection only).
