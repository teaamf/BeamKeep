# Journal compaction design (risk K17)

**Status (7 October 2026): stage 1 implemented with the owner's approval.**
- **What shipped:** the host reads sealed segments, and `OperationJournal.Compact()` exists. No shipped code calls `Compact()`.
- **Downgrade control:** see §6.
- **Review:** a fresh-context agent reviewed it (not external sign-off). Its findings F1–F7 are addressed in §4–§6.
- **Not changed:** protocol v1 wire values and the v1 live-record format.
- **Stage 2 (9 October 2026):** the indexed reader is proposed in §5a. It needs the owner's approval before any code is written.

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

## 5a. Indexed reader (stage 2 proposal, 9 October 2026; needs owner approval)

**Status:** design only. No code has changed. This section adds one new persisted file type, so it needs the owner's approval before any code is written. It cannot be built or tested in the cloud session that wrote it (no .NET SDK there), so the qualification below has to run on Windows.

### Problem with the stage-1 reader

`LoadSegments` reads every listed segment, hashes it with SHA-256 and builds an in-memory `Dictionary<Guid, byte[]>`. The cache in `segmentCache` only helps inside one process. A native host process starts for each browser connection, so at the 250,000 ceiling every connection reads and hashes about 200 MB and holds it in memory before answering. That is the full load that §5 says must be replaced before compaction is enabled.

### Proposed format: one index file per sealed segment

```text
segments\
  MANIFEST.json            unchanged
  seg-000001.jsonl         unchanged
  seg-000001.idx           new: authenticated index of seg-000001.jsonl
```

The segment and manifest formats do not change. `seg-NNNNNN.idx` is binary, little-endian, and bounded to 16 MiB:

| Field | Size | Meaning |
|---|---|---|
| magic | 8 | ASCII `BKIDX1\n\0` |
| segment name | 16 | ASCII `seg-NNNNNN.jsonl`, the segment this index describes |
| segment SHA-256 | 32 | must equal the manifest entry's `sha256` |
| segment length | 8 | exact byte length of the segment file |
| record count | 4 | must equal the manifest entry's `records` |
| entries | 28 × count | `operationId` (16 bytes, RFC 4122 byte order), `offset` (int64), `length` (int32, excluding the `\n`), sorted by `operationId` bytes, strictly increasing |
| MAC | 32 | HMAC-SHA256 with the journal key over `"beamkeep-segment-index-v1\n"` followed by every preceding byte |

Size is 100 + 28 × records bytes, so 250,000 records need about 7 MB of index, compared with about 200 MB of segments. Like the rest of the journal, the index holds IDs and byte positions only, never capture data.

### Reader rules

For a listed segment, the reader **uses** its index only if every one of these holds:
- the MAC verifies with the journal key
- the name, SHA-256 and record count match the authenticated manifest entry
- the segment file's current length equals the recorded length
- entries are strictly increasing
- every `(offset, length + 1)` lies inside the segment, and together they tile it exactly with no gap or overlap

If any of these fails, or the index is missing, the reader falls back to the stage-1 full load and hash for that segment. **The index is a cache, never an authority to report "not found".** An index can only exist with a valid MAC if it was built from bytes whose SHA-256 matched the manifest, so an ID missing from a valid index is genuinely missing from that segment.

Lookup for an operation ID:
1. Search every listed segment's index (binary search per segment; the ID ranges of different segments overlap because IDs are random).
2. **Two or more hits:** `unknown/JOURNAL_UNAVAILABLE`, as for duplicates today.
3. **One hit:** read exactly `length` bytes at `offset`, plus the following byte, which must be `\n`. Parse the `SegmentRecord` and require its `operationId` to equal the requested ID. Decode the record and pass it through the existing `ReadRecord` HMAC and field checks, then through the live-file comparison of §4. Any failure is `unknown/JOURNAL_UNAVAILABLE`. It does not fall back to a full load, which could only confirm the same damage.
4. **No hit in any segment:** not sealed. The live-file rules apply, as today.

Writing indexes:
- `Compact()` writes `seg-N.idx.tmp`, then renames it write-through to `seg-N.idx`. Both steps happen after the segment rename and before the manifest replace, so a listed segment normally has its index from the start.
- `Begin`, which holds the journal mutex, may rebuild a missing or invalid index, but only after the full load has verified that segment.
- `Status` never writes. It stays read-only, as today.

Cleanup in `Compact()`:
- It deletes `*.idx.tmp`.
- It deletes an `.idx` whose segment is unlisted, or is the unlisted next segment it is about to discard.
- Any other unexplained file still stops compaction.

### What changes in the guarantees (stated so the review can reject it)

- **Per lookup, unchanged.** For the operation being looked up, every failure that makes it `unknown` today still does: tampered record bytes, a record moved to another ID, a transplanted segment (different key), a truncated or extended segment (length check), a deleted record (its index entry now points at the wrong bytes), a duplicate ID, and a missing key or manifest.
- **Global, narrower.** Today *any* damage inside *any* segment makes *every* lookup `unknown` and stops all new deliveries, because each process hashes everything. With the index, damage that keeps a segment's length and leaves the index valid is detected only when an affected operation is looked up, or at the next compaction, which still hashes everything it reads. Unaffected operations keep working. This is a deliberate change of fail-closed scope from journal-wide to per-operation. The owner should approve it explicitly or reject it. A rejected alternative is to keep a full hash per process, which keeps the 200 MB cost.
- **Unchanged and still outside the threat model:** rollback, deletion or restore by the user or same-user software. An index from an older journal state can only describe a segment with the same name, hash and length. Such a segment is the same immutable segment.

### Rollback and downgrade

- **Stage-1 hosts (this release):** `IsSegmentName` matches only `seg-\d{6}.jsonl`, so `LoadSegments` and `ReadKey` ignore `.idx` files and keep doing the full load. Rolling back from an index-writing host to a stage-1 host stays correct, only slower.
- **Stage-1 `Compact()`:** an unexplained `.idx` file makes it throw `JOURNAL_UNAVAILABLE`, so it refuses rather than compacts. The shipped stage-1 host never calls it.
- **Order:** the indexed reader must ship before, or in the same release as, the first host that compacts. Option A (installer downgrade refusal, §6) is still needed, because a pre-stage-1 host ignores segments entirely.

### Stage-1 baseline (measured 10 October 2026 under Wine, not Windows)

`scripts/measure-journal-ceiling.ps1` (on Windows) and the `--journal-ceiling-benchmark` probe fill a new journal and time cold processes. The first run was under Wine 9.0 on Linux, so its times are not Windows times. Memory comes mostly from the reader's own data structures.

| Sealed records | Sealed size | Cold `Status` / `Begin` (operation only) | Peak working set |
|---|---|---|---|
| 2,000 | 1.5 MiB | 240–330 ms | 90 MiB |
| 30,000 | 21.8 MiB | 800–1,060 ms | 195 MiB |

Growth is about 23 µs and 3.8 KB per sealed record. Extrapolated to 250,000, each host process would need about 6 s and about 1 GB before answering. That confirms the full load is not acceptable at the ceiling. A run at 249,000 records on Windows is still required.

### Ceiling

Leave `MaximumCompactedOperations` at 250,000 until the indexed reader is measured on Windows at that size, as a cold host process running `Begin` and `Status`. Other limits that still apply:
- 64 MiB per segment
- 1 MiB for the manifest, about 8,000 entries
- 16 MiB per index
- the live-file `EnumerateFiles` count of up to 50,000 files

### Qualification (Windows, before stage 2 is promoted)

- **Equivalence:** for a journal compacted into several segments, each status with indexes present equals the status with every `.idx` deleted, and equals the status before compaction.
- **Index tampering:** edited MAC, an edited entry, a reordered entry, a dropped entry, an index for another segment, an index from another install (different key), an index whose recorded length is wrong, and a truncated index. Each must fall back to the full load with unchanged results. None may report "not found" for a sealed ID.
- **Segment damage with a valid index:** one record's bytes edited (same length) makes that operation `unknown`. An edited neighbouring record does not change this operation's result. A truncated segment makes every lookup in that segment fall back, then `unknown`.
- **Crash points:** a stop after `idx.tmp`, after the idx rename and before the manifest, and during cleanup must give the same results as the §4 table.
- **Rollback:** a journal with indexes, read by the stage-1 reader code path, gives identical statuses.
- **Cost:** with 250,000 sealed records, measure the time and peak working set of a cold process for `Begin` and for `Status`, against the stage-1 full load. Record both in STATUS before the ceiling changes.
- **Ledger:** new checks are cited under D7.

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

**Option A, added 9 October 2026 (not yet run on Windows):**
- **Check:** `installer/BeamKeep.nsi` `BeamKeepCheckJournalReadable` runs first in `.onInit`, before any other check or change. If `%LOCALAPPDATA%\BeamKeep\operations-v1\segments\MANIFEST.json` exists, setup requires its first 20 bytes to be exactly `{"journalVersion":2,` (case-sensitive). That is the compact form this host writes and the only version it reads.
- **Refusal:** anything else, including an unreadable, empty, reformatted or newer manifest, stops setup with exit code 14 and changes nothing.
- **No manifest:** a missing manifest is allowed, because this host already reports unlisted segments as `unknown`.
- **Limits:**
  - The check protects only installers built from now on. The 7 October alpha installers (`f96d1b3c…` from `749b71a`, which ignores segments, and `2145c81e…` from `22953c4`, which reads them) do not have it.
  - It cannot stop a host that is copied by hand.
  - A later journal v3 host must keep writing the manifest at the same path with a different version, so that this installer refuses it.
- **Evidence:** `scripts/smoke-installer.ps1` `Test-JournalVersionRefusal` (Windows). The same cases ran under Wine with NSIS 3.09 (see STATUS, 9 October).

## 7. Qualification plan (before promotion)

- **Fault injection** at every step boundary in §4, using child-process kills as in the existing `actual process kill after *` checks. After each kill, every operation must return its prior result or `unknown`.
- **Concurrency:** compaction racing `Begin` and `Status` from separate processes, with no lost or duplicated delivery.
- **Tampering:** edited segment, edited manifest, swapped segments, a transplanted segment from another install (different key), a deleted segment, and a duplicate ID with different bytes.
- **Migration:** a v1 journal with 50,000 records compacts, all statuses are unchanged, and `JOURNAL_FULL` clears.
- **Downgrade:** the chosen §6 control is verified.
- **Ledger:** new rows under D5 and K17. `PRIVATE_BETA_CANDIDATE.md` is updated only after independent review.
