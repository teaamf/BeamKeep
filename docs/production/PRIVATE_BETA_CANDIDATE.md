# Private Beta Candidate qualification build

This is the next engineering milestone, not a declaration of beta readiness. The 5 October UI refactor produces an unsigned local candidate. Current promotion stays at alpha artifact inspection. The independent 3 October audits are historical evidence for their recorded source hashes; they do not certify the changed interface or all production behavior.

## Promotion conditions

Every claim must link to reproducible evidence and the exact candidate hashes. Stable Chrome and Edge must pass their actual extension and Native Messaging flows. Create-new must pass the filesystem adversary/fault campaign. Obsidian editor experiments must either qualify append or leave it experimental and outside promoted claims. Clean standard-user installer lifecycle and private-beta privacy, accessibility, support and dependency gates must pass. No unresolved Critical/High finding may affect a promoted path. A blocked append/provider path does not freeze unrelated local-create work.

The machine gate requirements remain in [release gates](RELEASE_GATES.md). Test counts, checksums, synthetic UI fixtures and independent agent audits do not substitute for these conditions. Signing, real publisher IDs, store acceptance and public-channel downloaded-artifact checks remain subsequent RC/production requirements.

## Ordered empirical work

1. **Filesystem and faults:** namespace replacement, partial/torn writes, disk-full at each durability boundary, quota, journal restoration/rollback, process termination, and practical power interruption. Preserve unknown wherever observations cannot distinguish results. The earlier service-blocked race campaign supplies no qualification.
2. **Stable browsers:** installed stable Chrome and Edge, actual allowed extension IDs/registration, both triggers, navigation, browser/worker restart, upgrades, refusal/malformed frames and receipt lookup. Chrome for Testing remains regression infrastructure.
3. **Obsidian editor:** create-new first; then open/dirty notes, rapid editing, rename/move, restart and competing saves. Compare note bytes after editor actions, not just the host's receipt. If normal editing erases a confirmed append, put that workflow behind an Obsidian plugin/API strategy before promoting it.
4. **Private beta:** clean install/upgrade/rollback/uninstall, Narrator/keyboard/DPI/contrast, privacy, performance/soak, SBOM/licenses, and recovery beyond the current browser session.
5. **Providers:** separate real multi-device Obsidian Sync and OneDrive experiments. Local receipts do not prove remote synchronization. Cloud reparse vaults remain unsupported.
6. **Public distribution:** signing resources, real store identities and approved listings, trusted downloads and post-distribution smoke against distributed files.

## Journal steady state and rollback risk

The 50,000-operation ceiling stops new deliveries. It preserves replay protection in the current alpha but does not provide a production steady state. **No expiry, deletion or safe compaction is implemented.** Existing-record status lookup remains available when the journal is full.

Compaction/rebasing requires a versioned design and adversarial proof that an old operation ID never becomes deliverable again. Design constraints include migrations, concurrent old/new readers, interruption during compaction, missing/transplanted records, restored snapshots and quota exhaustion. Finite retention must not silently turn absent historical evidence into a new operation. Rollback/deletion of trusted state remains outside the protection the current journal can provide; do not imply that HMAC prevents it. Candidate compaction designs must address their trust/rollback boundary explicitly before implementation.

## Recording evidence

A recording is useful UI/browser evidence and does not block engineering. A replacement needs a controlled origin with an unmistakable page/title/body marker, browser/extension verification of the active URL, then explicit capture → note mutation → Check last save. Use real receipt and file comparisons, preserve settings with a revision guard, record restored revision/hash, and reload the visible WPF instance. No new live browser/Obsidian recording was produced in the 5 October UI task. A controlled page does not permit bypassing a tool's URL-policy stop.
