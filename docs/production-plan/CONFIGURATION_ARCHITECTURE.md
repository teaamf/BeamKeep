# Configuration architecture

## Storage choice

Use a versioned JSON file in the current user's LocalAppData for V1. The existing [ConfigurationStore](../../src/BeamKeep.Windows/ConfigurationStore.cs) limits the serialized file to 1 MiB, validates destination IDs/rules and atomically saves a complete validated object. This data volume and access pattern do not justify SQLite. Use SQLite later only for a demonstrated operation journal/history or multi-profile transaction need, not as speculative future-proofing.

## Configuration contents

- schemaVersion and monotonically increasing revision
- destination profiles: opaque stable ID, adapter ID, safe label, adapter-owned target data, authorization fingerprint, enabled state
- ordered route rules: ID, enabled, hostname predicate, include-subdomains, destination profile ID
- default destination profile ID
- fixed transformation ID and minimal safe options
- privacy setting for retaining full source URL in note
- extension channel/version diagnostics that do not contain capture body

No captured text, browsing history, credentials, arbitrary templates, or logs in settings JSON. Future OAuth secrets reference a credential-store key; secret bytes do not enter the file.

## Write and recovery

WPF validates the complete new document before write. Write to a sibling temporary file opened exclusively; flush; atomically replace the previous file; preserve one bounded backup. Host reads one snapshot, checks file size and schema, validates IDs and all destinations, then uses that immutable snapshot for the whole transaction. Unknown schema fails closed and offers restore/export. The extension cannot write config.

## Destination authorization

Persist normalized full root path for display, volume and root file identity, relative destination folder, and folder file identity. Re-check on every operation. Store user labels separate from location. Never trust path string alone after vault rename/replacement. Settings can remove an authorization; removing it does not delete vault data.

## Concurrency and locking

One writer per configuration file. Use an interprocess lock or compare revision before replacement so two WPF instances cannot lose updates. Browser host is read-only. A host transaction uses the revision captured at load; if profile authorization changes mid-transaction, the delivery adapter must validate its own target identity before write.

## Secret storage

V1 has no network credential. For future OAuth, use current-user Windows Credential Manager or DPAPI-backed secret protection as a storage primitive, with clear threat model: same-user malware can generally use credentials while running as the user. Never send secrets to the extension, include them in diagnostic events, or put them in URIs, command lines, or config exports. Follow RFC 8252 and RFC 9700 for a future native public client. [R27,R28]

## Migration

Each schema migration is deterministic and tested against checked-in sanitized fixtures. Keep backup until migrated config can be loaded and saved. Never auto-coerce unknown future fields or adapter IDs. Include explicit configuration export/import later with secret stripping and path reauthorization.
