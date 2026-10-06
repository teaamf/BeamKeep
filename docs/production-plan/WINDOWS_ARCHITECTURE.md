# Windows architecture

## Process topology

| Process | Lifetime | Responsibility | Must not do |
|---|---|---|---|
| BeamKeep WPF settings app | User starts it for setup/configuration; may exit after save | Add and validate destinations, edit rules, install guidance, local test, diagnostics | Stay resident merely to serve browser requests |
| Native Messaging host | Browser launches for a connected session; exits on disconnect | Validate framed request and caller origin, load validated local config, execute one capture transaction, return sanitized response | Expose a listening port, run as service, mutate config from browser input, retry unknown delivery |
| Browser extension worker/UI | Browser-managed, ephemeral | Capture after explicit user action, communicate with host, display status/chooser | Persist browsing data or assume worker globals/timers are durable |
| BeamKeep Core library | In-process code | Versioned contracts, normalization, deterministic routing, transformations, outcome mapping | Depend on WPF, Chrome APIs, or Obsidian naming |

Use one shared .NET library boundary and direct host execution in V1. The WPF app and host share the configuration schema and validation code, not mutable in-process state. A named-pipe broker is unnecessary until a concrete feature requires cross-request queues, global hotkeys, Share activation, or reliable background notifications. There is no localhost server, Windows service, driver, or account system.

## Transaction flow

1. Browser launches the registered host and passes the caller's exact extension origin through the platform-provided argument.
2. Host verifies origin against compiled/installed allowlist, reads one bounded frame, and validates protocol version, UUID, operation, field set, UTF-8 and size caps.
3. Host loads configuration from the current user's application-data directory, applies the same schema and destination authorization checks used by WPF, and rejects invalid/revision-mismatched settings.
4. Core normalizes source metadata, runs deterministic rules, builds a safe destination request, and calls the one Obsidian delivery mechanism selected by the spike.
5. Adapter reports pre-write rejection, confirmed local commit, partial mutation, or unknown commit. Host emits no capture content to stdout/stderr/diagnostic sinks.
6. Extension checks response version/request ID, reports the destination label and local outcome, and never replays automatically after disconnect/timeout.

## Trust boundaries

- Browser page content is untrusted, including selected text, title, URL and schema values.
- Browser extension is installed code but is not allowed to edit trusted configuration.
- Native Messaging provides caller origin and transport isolation, not a cryptographic identity for arbitrary JSON content.
- Configuration is user-writable but must be strictly schema-checked and destination-authorized at each transaction.
- Vault contents and sync-provider state can change concurrently after a settings test.
- Obsidian/OneDrive sync are not controlled by the BeamKeep transaction.

## Startup and UX

WPF opens only on user intent: Start-menu launch, first-run onboarding, a settings command, or an actionable host error. Browser capture should not foreground a settings window on every success. The native host should return a compact receipt within a bounded time. If expensive integration requires showing Obsidian or waiting for a plugin, present that as an explicit alternative rather than silently blocking browser capture.

## Configuration and instance identity

Store app configuration under current-user LocalAppData with restrictive inherited per-user ACLs, atomic replacement, bounded size, schema version, and recovery policy. Store authorized root identity and relative folder separately from labels. Revalidate volume/file identity and root containment on every write; settings-time validation is not permanent authorization. See [CONFIGURATION_ARCHITECTURE.md](CONFIGURATION_ARCHITECTURE.md) and [FILESYSTEM_SECURITY_SPEC.md](FILESYSTEM_SECURITY_SPEC.md).

## Future broker decision gate

Add an optional single-instance per-user broker only if a measured requirement cannot be met by browser-launched sessions. Before adopting it, document process lifetime, shutdown, multi-session serialization, config migration, IPC authentication, crash recovery, and installer rollback. A Windows service is explicitly rejected: no machine-wide work, privileged operation, or service-only trigger exists.
