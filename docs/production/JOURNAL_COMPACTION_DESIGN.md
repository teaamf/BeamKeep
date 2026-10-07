# Journal compaction design (risk K17)

**Status (7 October 2026): stage 1 implemented with the owner's approval.**
- **What shipped:** the host reads sealed segments, and `OperationJournal.Compact()` exists. No shipped code calls `Compact()`.
- **Downgrade control:** see §6.
- **Review:** a fresh-context agent reviewed it (not external sign-off). Its findings F1–F7 are addressed in §4–§6.
- **Not changed:** protocol v1 wire values and the v1 live-record format.

## 1. Problem

`OperationJournal` keeps one HMAC-authenticated file per operation (`operations-v1\<id>.jsonl`): an intent line, then a terminal line. `Begin` counts the files and refuses new deliveries with `JOURNAL_FULL` at 50,000. Records never expire, by design: an absent record would make an old operation ID look new, and a resend could then write twice (invariant D5). So a long-lived install eventually stops saving. Per-operation files also make the quota check (`EnumerateFiles`) slower as the journal grows.

## 2. Goals and non-goals

Goals:
- Remove the practical ceiling while keeping **every** operation ID's replay protection. Nothing is forgotten.
- Keep `status` lookups for every recorded operation, with the same result values.
- Make every interruption point safe. A crash at any step leaves each operation readable as exactly its prior result, or as `unknown`, never as "not found".
- Keep the no-capture-data property: records hold IDs, fingerprints, destination IDs, modes, results and times only.

Non-goals:
- **Time-based expiry.** This was rejected. Expiry needs the host to refuse old captures by browser-supplied timestamps, and it turns absent history into new operations, which the beta plan forbids.
- Protection against rollback, deletion or restore of `%LOCALAPPDATA%\BeamKeep` by the user or by software running as the user. This is unchanged and stays outside the threat model. The design must not claim otherwise.
- Any change to protocol v1.

## 3. Proposed format: sealed segments (journal v2)

```text
operations-v1\
  <id>.jsonl                 live operations (unchanged v1 format)
  key.dpapi                  unchanged
  segments\
    MANIFEST.json            {"journalVersion":2,"segments":[{"name":"seg-000001.jsonl","records":N,"sha256":"…"}],"mac":"…"}
    seg-000001.jsonl         one line per compacted operation
```

Each segment line is `{"operationId":"…","record":"<base64 of the exact v1 file bytes>"}`, so the existing per-record HMACs keep authenticating each record unchanged. The manifest is HMAC'd with the journal key over its canonical JSON, and it pins each segment's SHA-256 and record count. A segment is immutable once listed.

Only operations with a valid terminal record are compacted. Operations with only an intent (in flight, or interrupted, so `unknown`) stay as live files.

## 4. Compaction algorithm

It runs under the existing `Journal` named mutex, so it is serialized with `Begin` across native processes. It is triggered by `Begin` when the live-file count crosses a threshold (for example 5,000), or by the settings app.

1. Select live files with a valid intent and terminal, ordered by operation ID, up to a batch size (for example 10,000).
2. Write `seg-<n+1>.jsonl.tmp`, flush it to disk, then rename it to `seg-<n+1>.jsonl`.
3. Write `MANIFEST.json.tmp` listing the new segment, flush, then replace `MANIFEST.json` with `MoveFileEx(REPLACE_EXISTING | WRITE_THROUGH)`. Step 2 also renames write-through, so the manifest is durable before any live record is deleted.
4. Delete the compacted live files one by one.

| Crash after step | State on restart | Reader result |
|---|---|---|
| 1 or during 2 | Orphan `.tmp` | Ignored. Live files are still authoritative. The next compaction deletes `.tmp` files |
| 2 | Segment present but not in the manifest | With a manifest: ignored. Without one (the first compaction): every reader reports `unknown/JOURNAL_UNAVAILABLE` until the next compaction proves every record in that segment is still live and identical, then deletes it. Any other unexplained file stops compaction |
| 3 | Operation in both the segment and a live file | Reader requires byte-identical records; on mismatch → `unknown/JOURNAL_UNAVAILABLE` |
| During 4 | Some live files remain as duplicates | Same as above. The next compaction finishes the deletes |

## 5. Reader rules

`Begin` and `Status` look up an ID in the live file first, then in the segment index. The index is a sorted in-memory map built from the manifest-listed segments and verified against their SHA-256 on first use per process. Any of the following makes the operation `unknown/JOURNAL_UNAVAILABLE`, never "not found": a manifest MAC failure, a segment hash mismatch, a listed segment that is missing, or a duplicate ID with different bytes. If the journal is unreadable, `Begin` keeps refusing new deliveries, as `JOURNAL_UNAVAILABLE` does today.

The quota becomes a total-records ceiling of 250,000. A sealed record measures about 780 bytes (base64 of the v1 file), so that is about 200 MB. Each host process loads and hashes every segment on first use. **Before compaction is enabled, an indexed reader must replace the full load**, and the ceiling must be re-measured. A missing manifest with sealed files present is also `unknown`, never "not found".

## 6. Downgrade hazard (needs an owner decision)

A v1 host that sees no live file for a compacted ID treats the ID as new. **Downgrading after compaction would therefore re-open replay for every compacted operation.** Options:

- **A.** Make the installer refuse to downgrade across journal v2.
  - Weakness: it does not stop a manually copied old host.
- **B.** Before the first compaction, ship an interim v1.x host that refuses to run while `segments\MANIFEST.json` exists.
  - This needs one release cycle in which every installed host is at least v1.x.
- **C.** Leave a 0-byte tombstone file per compacted ID.
  - This defeats the purpose: the file count stays.

Recommendation: **B**, implemented in a stronger form. The interim host *reads* segments rather than refusing to run, so a rollback to it stays correct. This release is that interim host, and it never compacts.

Still required before a release enables compaction:
- every install must already run this release or later
- option A should also be added to the installer

Nothing in the code can enforce that a host older than this release is never reinstalled.

## 7. Qualification plan (before promotion)

- **Fault injection** at every step boundary in §4, using child-process kills as in the existing `actual process kill after *` checks. After each kill, every operation must return its prior result or `unknown`.
- **Concurrency:** compaction racing `Begin` and `Status` from separate processes, with no lost or duplicated delivery.
- **Tampering:** edited segment, edited manifest, swapped segments, a transplanted segment from another install (different key), a deleted segment, and a duplicate ID with different bytes.
- **Migration:** a v1 journal with 50,000 records compacts, all statuses are unchanged, and `JOURNAL_FULL` clears.
- **Downgrade:** the chosen §6 control is verified.
- **Ledger:** new rows under D5 and K17. `PRIVATE_BETA_CANDIDATE.md` is updated only after independent review.
