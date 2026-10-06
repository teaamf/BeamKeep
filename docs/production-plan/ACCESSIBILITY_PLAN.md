# Accessibility plan

Use current Microsoft Windows accessibility guidance and Windows UI Automation expectations, not a generic “WCAG checked” statement. Standard WPF controls expose established UIA providers, but custom controls, labels, focus order, keyboard behavior and runtime rendering still need verification. [R25]

## Required interaction coverage

- Every settings and onboarding action is keyboard reachable; visible focus and logical tab order.
- Screen reader receives control name, role, value, state and validation error; dynamic save/result state is announced without repeated noise.
- Ordered route list can move rules using keyboard controls; drag-and-drop is not the only reorder mechanism.
- Destination chooser supports arrow/Tab navigation, Enter, Escape and clear selected state.
- Browser command is discoverable and configurable through the browser's command settings; context-menu action remains available.
- No success feedback depends on color alone; icons have accessible names.
- Error copy states what happened and what the user can do, particularly for unknown commit and expired chooser.

## Visual and input verification

Test 100%-200% display scaling, mixed-DPI monitor move, keyboard-only, high contrast, light/dark system setting, reduced motion if any animation is introduced, long localized strings, and constrained window size. Avoid custom controls unless a concrete UX need justifies UIA provider/testing work.

## Test method and gate

Use keyboard walkthrough and narrator/manual assistive technology review for core first-run and capture recovery flows. Automate high-value WPF smoke through Microsoft UI Automation; FlaUI may be used after a small reliability/license/tooling evaluation. Accessibility issues that block destination setup, route editing or recovery block private release. Record OS build, display configuration and test operator.
