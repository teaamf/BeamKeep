## Why
<!-- Problem or requirement (reference docs/REQUIREMENTS_LEDGER.md ID if applicable) -->

## Scope & Consequence
- [ ] Protocol / Filesystem / Journal / Configuration change (`READY_FOR_REQUIRED_REVIEW` until independent review)
- [ ] Extension / WPF UI / Packaging / Docs only

## Verification
- [ ] `.\build.ps1` (0 warnings/errors)
- [ ] `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\test.ps1` (includes `check-ledger.ps1` & `check-error-inventory.ps1`)
- [ ] `powershell.exe -NoLogo -NoProfile -File .\scripts\test-installer-helpers.ps1`
- [ ] `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\smoke-native-host.ps1`
- [ ] `.\.tools\pwsh\pwsh.exe -NoLogo -NoProfile -File .\scripts\check-uia-names.ps1` (`configured` & `empty`) / `BeamKeep.E2E.UiaTests`
- [ ] `node .\scripts\smoke-browser-session.mjs` (if extension touched)
- [ ] Updated `docs/STATUS.md`, `README.md`, `docs/USER_GUIDE.md`, and `docs/REQUIREMENTS_LEDGER.md` as applicable
