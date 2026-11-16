# Redesign plan reconciled with existing design documents (2026-11-16)

The MolliKey-inspired redesign plan (eight phases, session artifact `reports/MolliKey composition redesign for BeamKeep.md`, not tracked) was written without reading five project documents. This note checks the plan against them and records what changes. Decisions D17–D20 were accepted by the owner on 2026-11-16.

Documents read: [DOMAIN_MODEL](DOMAIN_MODEL.md), [WINDOWS_ARCHITECTURE](WINDOWS_ARCHITECTURE.md), [UX_ARCHITECTURE](UX_ARCHITECTURE.md), [REFACTOR_PLAN_2026-10-06](../REFACTOR_PLAN_2026-10-06.md), [HARDENING_PLAN_2026-10-06](../HARDENING_PLAN_2026-10-06.md).

## Conflicts and how the plan changes

| # | Redesign plan said | Existing document says | Resolution |
|---|---|---|---|
| 1 | Phase 3: "one `ConfigurationValidator`" replacing `RoutingEngine.Resolve`'s checks and `ConfigurationStore.Validate` | REFACTOR_PLAN "Deliberately not changed": the two validators stay separate because re-validating at the routing boundary is **defense in depth** | **Keep both validation points.** Phase 3 may share rule *primitives* (host validity, ID uniqueness) between them, but `RoutingEngine.Resolve` keeps validating its own input. Merging the call sites is dropped from the plan. A shared primitive is a common-mode risk (one bug weakens both validators, as `ConfigurationStore` already calling `RoutingEngine.ValidHost` shows), so every shared primitive must stay covered by the per-validator characterization check `both configuration validators agree on shared rules and the store is stricter on adapter, mode and limits`. Any change to which codes they return, or in which order, still needs owner approval. |
| 2 | Phase 2: new `WriteModeRegistry` | `WriteModes` already is a closed table of stored ID + label + description (`WriteModes.cs`), and REFACTOR_PLAN A2/A3 already created `ProtocolStatus` and `Limits` catalogs in Core | **Extend, don't add.** `WriteModes` *is* the write-mode registry under D17's vocabulary; Phase 2 adds nothing parallel to it. The error-code catalog follows the existing `ProtocolStatus`/`Limits` pattern (static class of constants). |
| 3 | Phase 5: settings-app composition (view models, DataTemplates, page registry) | REFACTOR_PLAN: UI code was left alone because it was validated by live observation; changing it invalidates that evidence | Phase 5's exit criteria must **re-earn** the UI evidence: re-run the UIA audit and the grouped hands-on scenarios from [APP_SCENARIOS_2026-10-16](../audits/APP_SCENARIOS_2026-10-16.md) (untracked) on the changed app, not only automated checks. |
| 4 | D20: test-runner spike before migration | REFACTOR_PLAN: migrating to xUnit "would be an oracle change"; the harness has process-level probes | Consistent. D20 stands; the spike must show the crash/race probes (`--status-probe`, compaction step seams) survive. |
| 5 | Phase 4: split `SafeVault` and `OperationJournal` | HARDENING_PLAN added internal test seams (`NativeSession` deliver delegate, `SafeVault.BeforeChildOpen`, `OperationJournal.CompactionStep`) and handle-relative opens (G3) | Phase 4 must keep every seam and the `NtCreateFile` handle-relative open path; the junction and swap campaigns are part of its exit criteria. |

## Agreements (plan unchanged, now with a citation)

- **Closed-world configuration (D18)** matches UX_ARCHITECTURE "No regex or scripting in V1" and DOMAIN_MODEL's strict, versioned contracts.
- **Fail closed (D19)** matches DOMAIN_MODEL "unknown future versions fail closed with backup-preserving diagnostics" and "migrations are pure, tested functions" (Phase 7).
- **Shared validation code, not shared state**: WINDOWS_ARCHITECTURE says the app and host share schema and validation code; resolution 1 keeps that.
- **Adapter owns paths**: DOMAIN_MODEL "only the adapter may reference a vault path or note naming" supports Phase 4's split of `SafeVault` into adapter-owned writers.
- **Registries the domain model already names**: `TransformationPlan` (`QUOTE_WITH_SOURCE`), `DestinationCapabilities` and `DiagnosticEvent` map onto the Transformation, Adapter and ErrorCatalog registries. Provenance (`MetadataValue`) is not in the redesign plan and stays a separate, later domain change.
- **No broker or service**: unchanged; nothing in the redesign adds a process.

## Not reconciled

`CONFIGURATION_ARCHITECTURE`, `FAILURE_SEMANTICS` and `ROUTING_SPEC` were cited by the plan but not re-read for this note.
