# Benchmark plan

No product SLO is asserted before a baseline exists. The target is to make a capture feel immediate while remaining responsive; define numerical budgets only after sampling representative systems and user tasks.

## Measures

Capture event to extension message; native process cold startup; pipe roundtrip; schema validation; config load; URL normalization and routing; transformation; destination validation/open; create/write/flush/readback; receipt display; full action to visible feedback. Separate cold and warm values.

Also record p50/p95/p99/max, failure and timeout rate, CPU, working set/private bytes, disk I/O, installer size, startup time, process count, handles/threads across repeated captures. Do not log URL/text in benchmark output.

## Method

Use BenchmarkDotNet for isolated pure .NET operations. Use WPR/ETW plus WPA to inspect end-to-end cold/warm process activity, file I/O and CPU on Windows. ETW kernel profiling may require elevation; ordinary user-flow runs remain standard-user. Use stable test machine, pinned builds, at least 30 warm repetitions plus cold restarts, and repeat on a low-end supported device. [R33]

For repeated operation/leak test, perform 1,000 captures into disposable test vault with unique IDs, periodically sample process/handle counts and verify no body persists in logs. Report confidence/variance and instrumentation overhead.

## Decision thresholds

Set p95 budget after pilot user testing, then freeze it in a release gate. Any result with unknown commit, dropped chooser, growing handles/working set, or visible page-focus theft is a correctness/UX defect even if average latency is low.
