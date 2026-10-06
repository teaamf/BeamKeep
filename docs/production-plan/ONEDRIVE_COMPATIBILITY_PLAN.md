# OneDrive compatibility plan

Status: not tested; current SafeVault deliberately refuses all reparse-point ancestors and therefore cannot support common Files On-Demand paths as presently written.

OneDrive is a local sync environment, not a BeamKeep network adapter. Online-only placeholders, hydrated local files and “always keep on this device” have different states. Cloud Files uses reparse points; not every reparse point is a symlink, but allowing reparse paths indiscriminately would defeat current containment protections. Support requires identifying exact placeholder state/tag and proving authorized-root containment using opened handles. [R23,R24]

## Test matrix

Use a disposable OneDrive account and vault. Record Windows build, OneDrive client version, Files On-Demand policy, state transition, reparse attributes/tag, file IDs/volume IDs, BeamKeep result, hashes, cloud state on a second endpoint, and provider conflict artifacts.

| Case | State and action | Required observation |
|---|---|---|
| Ordinary NTFS control | Vault outside OneDrive; create note | Existing local behavior remains baseline |
| Locally available | Hydrated file/folder in sync root; capture | Whether selected create path is safe; local confirmation only |
| Always available | Pin test vault locally; capture then sync | Provider observation and remote presence without BeamKeep claiming upload |
| Online-only folder/root | Select or reauthorize a placeholder path | Current behavior should fail safely; no implicit hydration until an explicit policy exists |
| Online-only target | Target file/folder placeholder, attempt capture | Do not overwrite/hydrate or follow blindly; record API errors and state |
| Offline | Network disabled, locally available root; capture | Local write outcome and deferred provider status |
| Hydration race | Change state during authorization and write | Refuse if identity/placeholder state changes; no outside write |
| Concurrent sync | Capture while provider upload/change occurs | No partial/unexpected file; inspect conflict copies |
| Conflict | Edit same note on second device, cause conflict | Preserve both user versions; never merge or delete unknown copies |
| Reparse attack controls | Symlink, junction, arbitrary cloud-style reparse fixture | Only exact recognized provider state may ever be considered; attacks remain rejected |
| Root replacement | Replace selected root/ancestor between setup and capture | File/volume identity mismatch blocks write |

## Policy recommendation

Keep blanket reparse rejection for the first create-only local NTFS release. Document OneDrive as unsupported/unverified until a positive proof of exact placeholder identity and path containment exists. If support is added, use an allowlist of provider-specific, validated Cloud Files states and still reject arbitrary reparse types. Do not create cloud placeholders or use undocumented OneDrive internals. Require local-only success terminology and a separate remote confirmation source.

## Gate

Every supported state must pass positive capture plus containment, root replacement, offline, hydration, and conflict tests, while symlink/junction/control reparse cases remain refused. A result from “always available” does not establish online-only support. Keep OneDrive separate from Obsidian Sync; never combine both in one test and infer either result.
