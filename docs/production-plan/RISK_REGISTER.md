# Risk register

Initial severity is a planning estimate. Re-score after experiments. “High” affecting the shipped scenario blocks private release unless fixed or explicitly accepted with bounded impact and mitigation.

| ID | Risk | Likelihood / impact | Mitigation and trigger | Owner |
|---|---|---|---|---|
| K01 | BeamKeep duplicates much of Obsidian Web Clipper without enough incremental value | Medium / High | Run F01; do not justify standalone install with future destinations alone; trigger if testers prefer existing clipper for all tasks | Product/UX |
| K02 | Current chooser loses capture on MV3 worker suspension | High / High | Fix to live popup or privacy-reviewed transient state; trigger on worker stop/restart | Browser |
| K03 | Native Messaging origin/install friction causes first-run failure | Medium / High | Chrome and Edge exact-ID end-to-end tests, generated registration, setup diagnosis | Browser/Release |
| K04 | Direct filesystem final open races replaced parent path | Medium / Critical | Adversarial path-swap harness; safe relative-handle creation; stop ship if outside sentinel changes | Filesystem Security |
| K05 | Obsidian Sync conflicts or misses external direct writes | Medium / High | Separate disposable-vault test; local-only language; consider official plugin transaction | Obsidian/QA |
| K06 | OneDrive online-only path cannot be safely written/hydrated | High / High | Keep reparse rejection and mark unsupported until exact-state proof | Filesystem Security |
| K07 | Append causes lost edits, duplicate content or irrecoverable partial note | Medium / High | Disable in V1; complete C09 matrix and plugin approach first | Obsidian/Filesystem |
| K08 | Browser timeout after local commit creates duplicate if user retries | Medium / High | UNKNOWN state, no auto retry, create-new operation ID, inspect path guidance | Core/UX |
| K09 | URL query parameters leak private research/account identifiers into notes | Medium / Medium | Decide explicit default, preview settings, omit from diagnostics | Product/Privacy |
| K10 | Unsigned/private installer creates SmartScreen confusion or malicious-package exposure | High / High outside private test | Keep private; sign and validate channel before public use | Release |
| K11 | User-editable JSON config is malformed/tampered and routes to wrong profile | Medium / High | Strict schema, profile allowlist, atomic versioned migration, tamper tests | Windows/Core |
| K12 | Performance cold host launch makes capture feel slow | Medium / Medium | Measure p95 and low-end device; broker only if data supports it | Performance |
| K13 | Edge's separate ID or API behavior is inferred from Chrome | Medium / High | Independent Edge tests and source version record | Browser/QA |
| K14 | Toolchain pin ages beyond security support | Low / High | Support-policy check at each release and scheduled dependency update | Release |
| K15 | Diagnostics disclose content through exceptions or crash artifacts | Medium / High | Safe allowlist, canary scan, no automatic crash upload | Security/Privacy |
| K16 | Package identity migration for later Share/Explorer causes upgrade break | Low / Medium | Defer those features; design migration experiment before commitment | Windows/Release |
| K17 | The recovery journal reaches 50,000 operations; restoring or deleting state can erase replay history | Certain eventually / High for production availability and replay claims | No expiry/deletion workaround. Keep alpha ceiling; design compaction/rebase and rollback boundary, then adversarially qualify migration, concurrency and interruption. Production steady state remains unqualified. | Recovery/Filesystem Security |

## Risk acceptance

Accepting a risk does not remove its owner, evidence or expiry. Any accepted High risk records exact affected scenarios, detection mechanism, user disclosure and expiry/review release. Critical risks are not accepted for private release.
