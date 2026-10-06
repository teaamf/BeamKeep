# Obsidian integration report

## Integration comparison

| Mechanism | Official support / strengths | Limits and risks | Plan |
|---|---|---|---|
| Direct Markdown create | Does not require Obsidian to be running; portable Markdown; current SafeVault has a local NTFS create-new path, bounded payload, handle identity checks, no-reparse policy and readback. | External write observation, file naming, sync races and metadata behavior require live tests; direct write does not use Obsidian's file transaction APIs. | Reference V1 candidate for CREATE_NEW after the experiment. Never describe as remote-synced. |
| Obsidian URI | Official protocol can open/create/append and supports callback parameters. It routes through registered protocol handler and can give useful app interaction. | URI encoding and result semantics need proof; requires Obsidian installed/registered and may foreground app; broad text in URI risks command-line/log exposure; callback proves request-level outcome only as docs support. | Compare for create-only. Keep out of protocol strings/logs; do not assume exactly-once. |
| Obsidian CLI | Now officially documented for scripting, automation, and integration; can address vault files by exact path or resolved name. | Requires Obsidian 1.12 installer (docs state 1.12.7+) and explicit CLI enablement; behavior when app closed, output/errors, version rollout and standard-user PATH/registration need tests. | Spike alongside direct and URI. A strong V1.x option if explicit dependency and version floor are acceptable. |
| Official Obsidian plugin API | In-process app APIs; Vault.process supports safe read/modify coordination and richer notes, daily notes, metadata. | User installs and trusts plugin; requires Obsidian to run; adds plugin lifecycle/version/test/security work. | V1.x for richer append/daily note only if tests show user value or direct write conflicts. |
| Advanced URI community plugin | More commands for users who already choose that third-party plugin. | Third-party compatibility and trust; not part of Obsidian core; extra setup and support dependency. | Do not make it a required dependency. |
| Local REST API style plugin | Can offer local authenticated API, richer transaction surface. | Adds local listener, secret key, TLS/port/config exposure and plugin dependency; unnecessary for one Markdown create. | Reject as V1. Revisit only for a concrete API feature. |
| Obsidian Web Clipper | Official browser extension already supplies toolbar, hotkey, context menu, selection/highlights, custom templates, URL/schema routing, vault/folder chooser, create/append/daily-note flows. | It targets Obsidian; it does not establish BeamKeep's cross-destination routing goal. | Product baseline/control. Measure BeamKeep's incremental benefit. |

Sources: [R10-R15](RESEARCH_LEDGER.md). These sources establish mechanism availability, not BeamKeep integration success.

## Recommendation by release

**V1:** one local CREATE_NEW Markdown operation per capture, after the direct/URI/CLI spike chooses the tested transport. Keep note rendering fixed and safe. Do not require a community plugin. Do not enable APPEND_PER_SOURCE for private testers at the start.

**V1.x:** official plugin integration may add API-coordinated append, daily note, existing-note selection, or richer Obsidian state if users need it. Add only a small first-party plugin with disclosed network/data behavior (prefer none), a versioned local protocol, and tests with Obsidian running. Consider CLI after establishing version availability.

**V2:** more advanced templates, attachments, user-selected update/delete, or destination profiles beyond Obsidian only after a second real destination and product validation. Avoid turning all features into a generic plugin platform.

## Capture file semantics

CREATE_NEW uses an opaque BeamKeep operation identifier for collision-resistant naming, not captured title or URL. The note contains a Markdown quote, human-readable source label, original source URL if the user has enabled it, and UTC timestamp. The URL is escaped for Markdown and is never used as a filesystem path. Never overwrite an existing file. On collision, generate a new operation only after confirming no uncertain write occurred; if uncertain, report UNKNOWN and direct user to inspect the known candidate.

APPEND_PER_SOURCE remains an experimental future mode. The current SourceIdentity v1 preserves scheme, path case, query value/order and ignores only fragment; this can split equivalent pages or retain tracking IDs. The managed format detects edits but is not cryptographic authentication. Before enabling: define redirect/title/URL migration semantics, ownership boundaries, cross-process lock strategy, crash journal/recovery, and user-edit behavior. Obsidian Vault.process may be safer than external append when Obsidian runs, but that path needs a plugin.

## Product differentiation experiment

Use the same 5-10 research tasks in BeamKeep and Web Clipper. Compare setup, action count, route visibility, note output, and error recovery. Ask users to state which tool they would use for which task. If BeamKeep wins only on multi-destination aspiration without a second destination, record that as unresolved rather than claiming differentiation.
