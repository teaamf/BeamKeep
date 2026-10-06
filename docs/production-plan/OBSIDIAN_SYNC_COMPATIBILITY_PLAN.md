# Obsidian Sync compatibility plan

Status: not tested. No compatibility claim is approved.

Obsidian Sync is an independent vault synchronization service. BeamKeep writes locally; Obsidian Sync's encryption and upload lifecycle are outside the BeamKeep transaction. A local file readback can justify only CONFIRMED_LOCAL_SUCCESS. Sync completion may be reported only by a future explicit provider signal that can be correlated to the operation; absent that signal, UI says “BeamKeep saved locally; Sync status is managed by Obsidian.”

## Disposable-vault matrix

Run every row independently and record Obsidian build, Sync version/settings, OS, BeamKeep build, vault location, event timeline, local hashes, visible Obsidian result, remote-device result, and conflicts.

| Case | Setup/action | Observe |
|---|---|---|
| Baseline | Ordinary local vault, Obsidian closed, create a capture, then open vault | File bytes, note render/indexing, no unexpected overwrite |
| Open watcher | Obsidian open at vault, create capture, observe file explorer and active view | UI refresh/metadata indexing, duplicate event behavior |
| Sync idle | Sync-connected vault, one device online, create capture | Local confirmation versus remote upload separately |
| Remote device | Same vault on second device; wait for Sync completion | Note appears once, content and source stable |
| Offline | Disconnect network before and after local write; reconnect | Local write persists, queue behavior belongs to Obsidian, BeamKeep does not retry |
| Concurrent user edit | Edit same target externally/inside Obsidian while capture occurs | Conflict resolution, user bytes preserved |
| Concurrent capture | Two host processes write distinct files and same future append target | No overwrite/duplication; current create-only should remain unique |
| Conflict copy | Force provider conflict according to documented test procedure | BeamKeep never deletes or merges conflict copy; report only local state |
| Rename/move | Rename vault folder or note while Sync active | Root identity refusal or new explicit authorization; no escape |
| Shutdown/crash | Terminate process around create and inspect file/version history | Known, partial, or unknown mapping justified by observed state |

Do not perform destructive conflict tests on a user's real vault. Use two disposable devices/accounts permitted by test environment and document Sync encryption mode. Obsidian's version history and conflict behavior are evidence about Obsidian, not a warranty for BeamKeep's specific write path. [R15]

## Gate

For initial local-create-only private testing, a successful ordinary-vault result and transparent “local only” wording may be sufficient if users are told Sync is unverified. For a stated compatibility claim, require repeated create while Sync is online/offline, remote-device confirmation, concurrent-edit preservation, conflict-copy behavior, and no destructive merge or disappearance. Any later append support requires the full matrix and an app-coordinated write strategy or explicit risk acceptance.
