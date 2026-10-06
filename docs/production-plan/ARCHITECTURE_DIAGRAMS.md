# Architecture and sequence diagrams

These diagrams show the recommended V1 topology, not a claim that all boundaries are implemented today.

## Component topology

~~~mermaid
flowchart LR
  subgraph UserSession[Windows user session]
    WPF[BeamKeep WPF settings app]
    Config[(Versioned local configuration)]
    subgraph Browser[Chrome or Edge]
      Extension[MV3 extension<br/>explicit capture adapter]
      Worker[Ephemeral service worker]
    end
    Host[Short-lived Native Messaging host]
    Core[BeamKeep Core<br/>validate normalize route transform]
    ObsidianAdapter[Obsidian local Markdown adapter]
    Vault[(Authorized local vault folder)]
    Sync[Optional Obsidian Sync or OneDrive]
  end
  User -->|configure and authorize| WPF
  WPF --> Config
  Extension --> Worker
  Worker -->|bounded versioned request| Host
  Host --> Core
  Core -->|read profile and rules| Config
  Core --> ObsidianAdapter
  ObsidianAdapter -->|local write only| Vault
  Vault -. later external sync .-> Sync
  Host -->|sanitized outcome| Worker
  Worker -->|badge or popup feedback| Extension
~~~

There is no BeamKeep broker or service in the first slice. WPF is a separate settings/authorization UI; the native host is launched by the browser and executes a bounded transaction. Shared code can live in libraries without forcing a process boundary. See [WINDOWS_ARCHITECTURE.md](WINDOWS_ARCHITECTURE.md) and [BROWSER_ARCHITECTURE.md](BROWSER_ARCHITECTURE.md).

## Browser capture sequence

~~~mermaid
sequenceDiagram
  actor User
  participant Page as Browser page
  participant Ext as MV3 extension
  participant Host as Native host process
  participant Core as Core pipeline
  participant Vault as Authorized vault
  User->>Page: Select passage
  User->>Ext: Invoke context menu or command
  Ext->>Ext: Read explicit selection and permitted tab context
  Ext->>Host: Framed v1 capture request
  Host->>Host: Validate origin, schema, bounds and request id
  Host->>Core: Normalize and classify provenance
  Core->>Core: Route, explain decision, render safe Markdown
  Core->>Vault: Create new uniquely named file
  Vault-->>Core: Local write/readback result
  Core-->>Host: CONFIRMED_LOCAL_SUCCESS or honest failure
  Host-->>Ext: Bounded response with matching request id
  Ext-->>User: Sanitized destination/status feedback
  Note over Core,Vault: Sync upload is not part of this transaction.
~~~

## Unmatched route and chooser

~~~mermaid
sequenceDiagram
  actor User
  participant Ext as Extension UI
  participant Host as Native host
  participant Core as Router
  User->>Ext: Invoke capture
  Ext->>Host: Explicit capture
  Host->>Core: Normalize and route
  Core-->>Host: NEEDS_DESTINATION plus safe configured destination list
  Host-->>Ext: Response, no write
  Ext-->>User: Show transient destination chooser
  User->>Ext: Select configured destination id
  Ext->>Host: New request with same operation id and chosen profile id
  Host->>Core: Revalidate profile and deliver
  Core-->>Host: Outcome
  Host-->>Ext: Sanitized receipt
  Note over Ext: Worker lifetime is not guaranteed; chooser storage and recovery must be proven before this flow ships.
~~~

The chooser must not hold its only state in a service-worker global plus timer. Chrome may stop an idle worker and cancel timers. Prefer a user-visible popup that owns the live choice, or a bounded local store only after privacy review. Reopening the popup should never silently create a second operation.

## Outcome boundary

~~~mermaid
flowchart TB
  Start[Explicit capture] --> Validate{Valid and authorized?}
  Validate -->|no| Known[KNOWN_FAILURE_BEFORE_WRITE]
  Validate -->|yes| Route{Destination resolved?}
  Route -->|no| Choose[NEEDS_DESTINATION; no write]
  Route -->|yes| Write[Destination transaction]
  Write -->|confirmed local file and readback| Local[CONFIRMED_LOCAL_SUCCESS]
  Write -->|failed before mutation| Known
  Write -->|mutation started, incomplete| Partial[PARTIAL_WRITE]
  Write -->|commit may have occurred| Unknown[UNKNOWN_COMMIT]
  Local -. separate provider process .-> Sync[REMOTE_SYNC_CONFIRMED only with provider evidence]
~~~

## Future Windows ingress

~~~mermaid
flowchart LR
  Browser[Browser explicit selection]
  Clipboard[Explicit clipboard capture]
  Share[Windows Share target]
  File[Explicit file capture]
  App[Application-specific adapter]
  Envelope[Common CaptureEnvelope]
  Browser --> Envelope
  Clipboard -. later .-> Envelope
  Share -. later .-> Envelope
  File -. later .-> Envelope
  App -. later .-> Envelope
  Envelope --> Route[Deterministic router]
  Route --> Destination[Destination capability]
~~~

Only the browser route is in scope for the first feature. Windows Share receiving requires package identity; File Explorer integration is shell-specific; neither means universal selected text. See [PLATFORM_FEASIBILITY.md](PLATFORM_FEASIBILITY.md).
