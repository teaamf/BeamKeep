# Independent append writer review

Date: 2026-09-08. Scope: SafeVault.cs, ManagedNoteFormat.cs, final NativeSession.cs append integration, and Core/SourceIdentity.cs. Supporting reads: ConfigurationStore, CapturePolicy/UrlNormalizer/RoutingEngine, and extension background delivery logic. No prior audit reports or author rationale were consulted. Production source was not modified.

## Findings

No reproducible security or correctness defect was found in the reviewed append path. There are no severity-ranked defects to report. This is a bounded review, not a release certification.

## Evidence

- Browser input supplies a destination identifier and capture fields. Strict JSON deserialization disallows unknown members, and NativeSession resolves locations from validated local configuration. Append derives a SHA-256 source key locally, using the frame URL when present and otherwise the page URL; unsupported frame URLs are rejected before file access. ManagedNoteFormat additionally requires exactly 64 lowercase hexadecimal key characters before the key enters a filename.
- SafeVault retains non-delete/non-write-shared handles to each directory component, rejects reparse points, checks configured root and destination identities, and requires NTFS. The append file is opened without sharing, using OPEN_ALWAYS rather than a truncating disposition. Reparse points and multiple hardlinks are rejected before content writes.
- Existing files are fully read and checked for the matching source header, block lengths, unique operation identifiers, hashes, suffixes, and complete consumption. Append writes start at the existing end after that read. Unrelated or altered content is refused; existing bytes are not rewritten.
- Independent isolated probe performed 400 parallel attempts across 20 rounds. Every result was confirmed or rejected/DESTINATION_BUSY. All 52 confirmed operation identifiers were retained exactly in the final parsed note. No automatic retry was used. The number confirmed can vary with scheduling.
- The same probe replayed an existing identifier, receiving unknown without changing bytes; appended unrelated text and verified the next request was rejected with identical bytes; and supplied traversal-like, non-hex, and uppercase source keys, all rejected.
- SafeVault marks exceptions after possible mutation partial, and verification mismatch unknown. NativeSession passes these statuses through. The extension issues one native request per send, clears pending capture state after the response, and reports connection loss or timeout as unknown without a retry loop. An explicit new user capture is a separate operation.

## Reproduction

From the repository root in PowerShell:

```powershell
& ./.tools/dotnet/dotnet.exe run --project docs/audits/append-probe/Probe.csproj
```

The probe links the actual SafeVault and ManagedNoteFormat source and supplies only configuration-record and exception stubs. It uses its own output directories and local fixtures; it does not build the original application projects. The recorded run printed: `PASS: 400 concurrent attempts across 20 rounds; 52 retained receipts; replay, unrelated edit and invalid source keys preserved.`

## Limits and remaining validation

No forced process termination, power loss, disk-full, device failure, malicious filesystem race, or cross-process concurrency injection was performed in this review. The parallel probe exercises independent handles within one process. Flush-and-read verification establishes the observed local receipt, not resilience to arbitrary later disk corruption or filesystem actors with equivalent local authority. Managed-note hashes detect alteration but do not authenticate authorship. The no-retry observation is static review of the extension; its lifecycle suite was not run by this reviewer. Native routing was statically reviewed after final integration; the isolated executable probes the lower-level writer only.

## Reviewed SHA-256

| File | SHA-256 |
| --- | --- |
| src/BeamKeep.Windows/SafeVault.cs | 1CBCD1FBABBF78D7E554020A4455F18E97CB5A601A8DDD6D8FB71E18CF6B22C3 |
| src/BeamKeep.Windows/ManagedNoteFormat.cs | 0ECF013A8631DBEED59E72C252239FC9B2BBA7331038DEB59B8DE9B46E9262A2 |
| src/BeamKeep.Windows/NativeSession.cs | 8DF3DD008D111E8073827D41211898D57C5FA16FD0B6C8F38124E1C7A36F3C56 |
| src/BeamKeep.Core/SourceIdentity.cs | 921A3ABDA8CC231B33E7EE1E4E43E69946803591D235AE59B803438F38CA68EC |
