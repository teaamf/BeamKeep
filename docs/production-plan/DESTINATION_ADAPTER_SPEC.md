# Destination adapter specification

## Scope

The goal is destination-neutral domain contracts, not a generic plugin framework. The 2026-10-02 rebuild defaults destination profiles to markdown and preserves obsidian as a compatible alias. [LocalMarkdownAdapter](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs) owns rendering, source grouping and SafeVault delivery; NativeSession owns protocol validation and route selection. It is a single compile-time implementation, not a dynamic plugin framework. Refactor behind one internal boundary only when the interface is exercised by the first Obsidian implementation. Do not build dynamic third-party loading or marketplace support.

## Narrow contract

~~~csharp
public interface IDestinationAdapter
{
    string AdapterId { get; }
    DestinationCapabilities DescribeCapabilities();
    DestinationValidation Validate(DestinationRef destination);
    DeliveryOutcome Deliver(DestinationRequest request);
}
~~~

Adapter may be asynchronous if the selected URI/CLI mechanism demonstrates a need; synchronous local write is acceptable for direct filesystem create. Host controls cancellation and transaction deadline. Validation reports safe issues, not secret/path detail to the extension. All operations are optional capabilities, not mandatory methods.

## Capability model

Use typed capability records or small operation-specific interfaces rather than a dozen disconnected booleans. Minimum V1 metadata: CREATE, content kinds, supported format, LOCAL or REMOTE, OFFLINE_CAPABLE, AUTH_REQUIRED, and whether the adapter can return a reliable receipt. Future optional contracts can add Append, Update, Delete, Undo, HealthCheck, BrowseDestination, and Attachment support. “REMOTE” does not imply remote confirmation.

## Addressing

DestinationRef contains adapterId, profileId, an opaque adapter-owned target ID and validated policy/configuration reference. Obsidian adapter resolves authorized vault identity plus relative folder. A future Notion adapter can resolve workspace/database; OneNote notebook/section; Joplin notebook. The core never assumes a path. Capture data cannot provide or modify these fields.

## Delivery semantics

Deliver accepts one operation ID and returns honest local/remote state, safe receipt metadata and stable error code. Adapter implements destination-specific idempotency only when available. Core must not retry unknown commit. For V1 create-new, only local create and readback are in scope; sync is not an adapter capability of BeamKeep.

## Evolution gate

Keep one implementation and compile-time registration in V1. Do not load arbitrary assemblies. Add a second destination only after its UX, authentication, failure semantics, security review and tests exist; then extract a shared adapter interface from the two concrete needs and run contract tests against both. This avoids false abstraction while preserving a destination-neutral CaptureEnvelope and RoutingDecision now.
