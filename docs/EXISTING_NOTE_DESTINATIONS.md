# Existing Markdown note destinations

The `append-existing` write mode allows local Markdown destinations, including Obsidian vaults, to target a user-selected existing note. It is separate from managed `append` mode, which groups by source and validates an owned note format.

## Configuration and routing

`DestinationLocation.noteFileName` is an optional single `.md` filename alongside the existing pinned root/folder identities. Only `append-existing` may have this field, and the field is mandatory for that mode. Legacy configurations without it load unchanged. Browser requests still supply only a configured destination ID. No browser-provided filename or path is accepted, and response summaries still expose only labels and IDs.

Windows settings offers a vault picker followed by a Markdown file picker. Authorization verifies containment, NTFS, pinned directory ancestry, an existing ordinary file with one link, bounded size and UTF-8 text. Destination checks open and validate that file without writing it. Routing rules and defaults work for this mode without adapter-specific changes.

## Delivery and replay

Delivery holds the existing directory handle chain and opens the selected note with `OPEN_EXISTING`, `FILE_FLAG_OPEN_REPARSE_POINT` and exclusive sharing. It checks file attributes and link count on that handle, reads at most 16 MiB, validates UTF-8, and constructs a separated quote/provenance block. Original bytes are never rewritten. Empty notes and UTF-8 BOMs are supported. UTF-16, invalid UTF-8 and NUL-bearing files are rejected without mutation. Appending must keep the total size within 16 MiB.

After all note preflight checks, `OperationReservations` creates and flushes a unique operation receipt under the guarded configuration directory. File creation is exclusive across processes. Only after this flush does delivery append, flush and read back the complete note to compare the unchanged prefix and new block. A confirmed response means that local verification passed. Failures after writing begins produce partial/unknown outcomes, with no automatic rollback or retry.

The receipt is deliberately a reservation, rather than a claim that the capture completed. An interrupted attempt might have written none, some or all of its block. An existing reservation produces UNKNOWN without another append, including after the user removes the captured text. Receipts contain no note content or paths and are kept indefinitely. They depend on retaining the local state directory; deleting or restoring stale state can remove replay protection. This provides conservative crash/retry behavior, not an absolute physical power-loss guarantee.

The file path is authorized within pinned directories rather than pinning the note's file ID. This supports editors that save by replacing the file. Each write rechecks the replacement through its actual opened handle. A missing file is refused, and unsafe replacements are refused. The exclusive handle prevents ordinary editing/replacement while the append is in progress; a reader/editor holding an incompatible handle causes a busy rejection. A later editor save from stale memory can overwrite an already confirmed capture, as with other external changes to a note. No sync delivery is claimed.

## Verification

The Windows integration suite covers original byte preservation, BOM/frontmatter/Unicode/CRLF, two source rules targeting one note, user edits, editor file replacement, fresh-session replay, an empty interrupted reservation, note locks, concurrent task writers, independent process writers, competing processes using one operation, replay into another note, unavailable receipt storage, missing notes, hardlinks, invalid encodings, empty notes, pinned-folder identity, size bounds, unsafe filenames and legacy configuration compatibility.

This is a developer feature. Physical power loss, device failure and disk-full fault injection, malicious filesystem races, full accessibility qualification and Obsidian Sync/OneDrive compatibility remain outside the automated evidence.
