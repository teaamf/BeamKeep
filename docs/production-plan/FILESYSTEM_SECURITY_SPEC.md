# Filesystem security and concurrency specification

## Authorization model

The user explicitly chooses a vault root and relative destination folder in WPF. Persist root volume/file identity, authorized subfolder identity, and normalized relative folder; labels are cosmetic. On every delivery, re-open and validate the full chain, ensure it remains within the authorized root, and compare identities. Browser data supplies neither root nor path component.

## Current implementation facts and gap

The current [SafeVault implementation](../../src/BeamKeep.Windows/SafeVault.cs) limits destinations to local drive-letter NTFS paths, rejects UNC, colons/ADS, invalid/reserved components and all reparse ancestors, opens directory handles without following reparse points, captures root/folder identities, opens and deletes test notes relative to the pinned destination folder handle via `NtCreateFile` (`SafeVault.OpenChild`, preventing post-authorization junction swaps), checks hard-link count, creates unique files with `CREATE_NEW`, flushes, and reads back. It deliberately rejects cloud reparse behavior. Append (`append` and `append-existing`) remains experimental.

These controls now include handle-relative `NtCreateFile` opens (`SafeVault.OpenChild`), `SafeVault.OpenDataFile` (`OpenReparsePoint` + `\\?\` long-path support), `SafeVault.DeleteTestNote` (restricted to synthetic `BeamKeep test capture` notes via handle-relative disposition), and an adversarial namespace-replacement race campaign in `BeamKeep.Windows.Tests`. Remaining open gaps: journal and reservation files inside `%LOCALAPPDATA%\BeamKeep` are still opened by path inside `GuardDirectory`, and physical fault injection, an external adversary campaign, and OneDrive placeholder qualification remain open before release.

## Create-new transaction

1. Validate config and the captured operation UUID.
2. Open the authorized root and each relative ancestor without following reparse points; verify directory type, volume/file identity and containment.
3. Create a filename derived only from operation UUID using exclusive CREATE_NEW semantics; never overwrite or derive the name from capture content.
4. Obtain file information from the opened handle; verify expected file type and single hard link.
5. Write bounded UTF-8, flush file buffers, reread from the same handle, compare bytes and size, then return local confirmation.
6. If failure occurs before mutation, report known failure. If mutation begins but verification fails, report PARTIAL or UNKNOWN depending on whether commit may exist. Never delete or overwrite a possibly user-edited file as rollback.

Use a file name no longer than necessary; avoid timestamps or titles as security identity. Ensure file creation preserves intended default ACL and does not weaken vault permissions.

## Threat cases to test

Traversal and device paths; drive-relative path; UNC and extended path prefixes; ADS; dot and dot-dot; trailing spaces/dots; reserved device names; junction/symlink; mount point; arbitrary reparse point; hardlink; parent replacement; root replacement; rename; permissions revoked; long path; disk full; quota; lock; concurrent writer; file watcher/sync rename; crash at every write boundary; encoding and length confusion; duplicate operation.

## Concurrency

V1 CREATE_NEW avoids shared-file append races by assigning one file per operation. Same operation replay collides; classify as UNKNOWN/duplicate until receipt lookup can prove outcome. Distinct captures should never overwrite each other. Settings configuration can be replaced atomically; host reads one validated snapshot per transaction.

Append requires cross-process exclusion, a lock timeout, same-handle parse/write, bounded note size, operation-digest verification, durable flush, recovery journal or defensible failure mapping, and safe behavior if the user edits the note. Current single-process stress and append review do not cover these. Keep disabled.

## OneDrive policy

Current blanket reparse rejection remains. Cloud Files placeholders are not all symbolic links, so do not blanket-classify them as malicious; instead keep them unsupported until exact provider state, tag and containment have been tested. A narrowly allowlisted state must still prove that the opened destination handle is inside the authorized root and that hydration or provider action cannot redirect the write. See [ONEDRIVE_COMPATIBILITY_PLAN.md](ONEDRIVE_COMPATIBILITY_PLAN.md).
