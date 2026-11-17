# Configuration schema v2 — proposal for owner decision (2026-11-16)

**Status: DECIDED 2026-11-17 — option C (defer v2). Not implemented; configuration stays at schema v1** (owner choice; see DECISION_LOG D21). The text below is kept as the record of what was considered.

~~Status: PROPOSAL.~~ Changing the persisted configuration format needs explicit owner approval (CLAUDE.md). Nothing in this document has been built. It is redesign Phase 7, written so the owner can approve, amend or reject it in one reading.

## 1. Why v2 at all

[CONFIGURATION_ARCHITECTURE](CONFIGURATION_ARCHITECTURE.md) lists contents that v1 does not store:

| Planned content | In v1 today? |
|---|---|
| fixed transformation ID and minimal safe options | No — `QuoteRenderer` is the only renderer, chosen in code |
| privacy setting for retaining the full source URL in the note | No — the full normalized URL is always written |
| per-destination enabled state | No — a destination exists or is removed |
| per-destination authorization fingerprint | No — identity strings are stored, but no fingerprint of the authorization itself |

If none of these is needed for the alpha, **the recommended answer is to defer v2** (option C below). v1 is strict, tested and characterized; a format change is the riskiest single item in the redesign.

## 2. What v2 would add (option A)

All additions are optional members with defaults equal to today's behaviour, so a v1 file means exactly what it means today.

| Member | Type | Default (= v1 behaviour) | Closed set (D18) |
|---|---|---|---|
| `destinations[].enabled` | bool | `true` | — |
| `routing.transformationId` | string | `"QUOTE_WITH_SOURCE"` | a registry with one entry today |
| `routing.sourceUrlPolicy` | string | `"full"` | `"full"`, `"withoutQuery"`, `"hostOnly"` |

Deliberately **not** in v2: templates, free-text formats, expressions, per-rule transformations, anything captured from a page (D18; [UX_ARCHITECTURE](UX_ARCHITECTURE.md) "No regex or scripting in V1"). The authorization fingerprint is left out until a threat model shows what it would detect that the existing root and folder identity checks do not.

## 3. Compatibility — the hard part

Today `ConfigurationStore.JsonOptions` uses `UnmappedMemberHandling.Disallow`. Consequences:

1. **A v1 host refuses any v2 file** (unknown member → `INVALID_CONFIGURATION`). That is fail-closed and correct (D19), but it means an older host and a newer settings app must never share a configuration file. Installer upgrades must replace host and app together; a rollback must restore the v1 file (`.previous`) together with the v1 host.
2. **Downgrade is lossy by design.** Going back to v1 discards `enabled=false` destinations' state and any non-default `sourceUrlPolicy`. The proposal is: a v2 app never writes v2 members that equal their defaults, so a configuration that uses only defaults stays byte-for-byte v1 (`schemaVersion: 1`) and remains readable by the v1 host. Only a user who actually changes a v2 setting gets `schemaVersion: 2`.
3. **Golden checks that would change:** `golden configuration serialization is byte-stable` and `golden configuration bytes load back unchanged` pin v1 bytes. Under point 2 they stay valid for default-only files; new v2 goldens are added beside them, never replacing them (oracle integrity).

## 4. Migration

- Forward-only, pure function `MigrateV1ToV2(WindowsConfiguration) → WindowsConfiguration` that changes only `schemaVersion`; defaults supply every new member.
- Unknown future versions (`schemaVersion > 2`) fail closed, as today.
- Fixtures: checked-in sanitized v1 files (default-only, maximal: 100 destinations / 1000 rules, existing-note mode, legacy `obsidian` adapter alias), each loaded by v2 and re-saved; a default-only file must re-save byte-identical.

## 5. Threat notes per new member (STRIDE, short)

| Member | Main risk | Mitigation |
|---|---|---|
| `enabled` | Tampering: a disabled destination silently re-enabled by an edited file | Same-user threat model already accepts file edits; the host re-validates on every capture; UI shows state |
| `transformationId` | Elevation: an unknown ID selecting code | Closed registry lookup; unknown ID → `INVALID_CONFIGURATION`; no fallback renderer (D19) |
| `sourceUrlPolicy` | Information disclosure: a policy that strips less than the user chose | Closed set; golden rendering checks per policy; the policy never affects routing or source-grouping identity, only the rendered note |

`sourceUrlPolicy` interacts with **group-by-source** notes: `SourceIdentity` must stay derived from the full normalized URL so grouping and replay behaviour do not change; only the rendered `Source:` line changes. This needs its own golden checks before implementation.

## 6. Options for the owner

| Option | What happens | Cost / risk |
|---|---|---|
| **A. Approve v2 as above** | Implement behind a static release toggle (default off, with an expiry), golden fixtures first, then the three members | Highest: persisted-format change, installer and rollback coupling, new goldens for every source-URL policy |
| **B. Approve only `sourceUrlPolicy`** | The privacy setting that UX_ARCHITECTURE asks for at first run; the other members wait | Medium; still a format change with the same coupling |
| **C. Defer v2 (recommended for the alpha)** | Keep v1; record that full source URLs are always written, and say so in first-run text | None now; the privacy choice stays unavailable |

## 7. What approval would unlock, in order

1. v1 golden fixtures listed in §4 (additive; can be done even without approval).
2. Registry entries and validation for the approved members; unknown values refused.
3. Migration and toggle; tests in both toggle states.
4. Settings-app controls (Phase 5 commands pattern) and first-run wording.
5. Independent review, packaging smoke, upgrade and rollback test with the installer (needs owner approval to run the installer).
