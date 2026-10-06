# Transformation specification

## V1 transformation: QUOTE_WITH_SOURCE v1

The transformation consumes a typed CaptureEnvelope and produces Markdown text plus a format identifier. It has no destination I/O, config access, network access, or template evaluation.

Output structure:

~~~markdown
# Captured research

> First selected line
> Second selected line

Source: Example title
URL: https://example.org/article
Captured: 2026-09-24T12:34:56Z
~~~

The exact title, filename policy, source link format, and whether full URLs with query parameters are retained are user-visible choices to settle in the Obsidian spike. Do not include YAML frontmatter in V1. Create a readable safe note title but do not use it for filesystem identity.

## Content safety

- Normalize line endings to LF and reject or replace disallowed control characters with visible replacement markers.
- Escape Markdown metacharacters and raw HTML in captured text before block-quoting; prefix every output line as a quote. Do not allow embedded links, images, HTML blocks, Obsidian embeds, callouts, or commands to activate from the source text in the V1 transform.
- Produce source URL only after strict URI parse and HTTP(S) scheme check. Escape or percent-encode parentheses, whitespace and other Markdown-sensitive characters; test unusual Unicode and query strings.
- Use a fixed formatter, not an executable or user-supplied template language.
- Bound transformed output below destination and protocol limits. Never truncate silently: reject with TOO_LARGE and explain recapture with a smaller selection.
- Avoid injecting captured values into file paths, YAML, settings JSON, shell arguments, or CLI command syntax.

## Future transformation contracts

Possible IDs are RAW, REFERENCE, APPEND_TO_DAILY_NOTE, CUSTOM_TEMPLATE and AI_SUMMARY. Each is versioned and capability-checked. Custom templates must be declarative and sandboxed; they cannot call code, access secrets, or choose arbitrary paths. AI output is clearly marked as generated and does not change provenance labels.

## Verification

Golden tests cover blank text, multiline quote, Unicode, RTL, combining characters, backticks, brackets, raw HTML, Markdown links, Obsidian wikilink syntax, very long lines, NUL/control input, and malformed URLs. Property tests assert output contains no raw untrusted HTML and no source text can alter filesystem destination or protocol fields.
