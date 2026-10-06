# Routing specification

## V1 predicate

V1 rules match normalized page hostname only. Each rule contains enabled, visible order, match host, include-subdomains, destinationProfileId, and optional user label. Do not match on arbitrary regular expressions, path/query, page title, or page body in the first release.

## Normalization and matching

1. Parse absolute URI using a strict URI parser.
2. Permit HTTP and HTTPS only; reject credentials in URL, unsupported schemes, invalid IDN labels and malformed hosts.
3. Convert hostname to canonical IDNA ASCII, lowercase invariantly, remove one terminal dot for comparison, and exclude port.
4. Keep original URL separately as provenance; do not rewrite its query/fragment in the note except through a later user-visible privacy option.
5. Exact-host rule matches only the canonical host. Include-subdomains matches that host and descendants at label boundaries: example.com matches a.example.com, not notexample.com.
6. No public-suffix or registrable-domain inference. Users specify the host they intend.

## Order and conflict resolution

The visible ordered list is the only precedence. The first enabled matching rule wins. Do not silently apply hidden specificity ranking or rely on dictionary order. Exact and include-subdomain rules may overlap; the rule editor moves them visibly, and the route explanation states the rule ID/label. Duplicate identical predicates are rejected at save, unless a future reasoned design supports an explicit tie-break.

Resolution is:

1. First enabled matching rule.
2. Configured default destination if enabled and valid.
3. NEEDS_DESTINATION chooser.
4. REJECTED only for invalid capture/configuration; never silently drop.

This answers the earlier shorthand “explicit rule, default, chooser” while making rule order explicit and reviewable.

## Safe profiles and explanation

Routing targets profile IDs from validated local configuration. URL/title/text cannot introduce a new target. Each decision includes reason code: RULE_MATCH, DEFAULT, NEEDS_CHOICE, INVALID_URL, UNKNOWN_PROFILE, or CONFIG_INVALID. User UI gives a short explanation, for example “Matched your arxiv.org rule” or “Using default Research destination.”

## Data-driven configuration

Use versioned JSON for the small local config initially: stable schema, atomic replacement, strict validation, 1 MiB cap inherited from current implementation. Keep ordered lists in arrays. Avoid SQLite until measured need for many profiles, local indexed history, or transactionally coordinated queue/history arises. JSON is editable by the current user, so treat it as untrusted and revalidate every load.

## Future predicates

Add path pattern or source-kind predicates only after user testing. Any future regex must be bounded, timeout-protected or replaced by a simple documented pattern language. AI/model routing is an optional strategy after deterministic decision, never a required dependency and never authoritative metadata.
