<!-- markdownlint-disable-file -->
# Light design: add deduplicated test traffic samples to the replay, masked values replaced (#558)

## Context

- Catalogue: the replay of a proposed version (`PrepareVersionReplays`, FR-302) and the « Changements » page that shows it (`ReadApiChanges`, `WriteChangesContext`, NFR-02, NFR-03). The replay pull request already writes the verified examples of the version in force; it now also writes traffic samples of each touched operation.
- Test design (upstream, published API): the equivalence classes of observed calls (`traffic.dedup v1`, E2.16) and the replacement of the values a sender masked (E2.15), already built for the traffic candidates; and the traffic counts every replica keeps in the shared store (EP-001-S09), already read by the catalogue through `IDesignOperationTraffic`.
- Traffic observation: the exchanges a replica keeps in memory, with when each was received (`IObservedExchanges.ReceivedAfter`).

## Use cases

- `PrepareVersionReplays` (Command, changed): for each replay it opens or rewrites, it reads through a new Catalogue port `IReplayTraffic` (new, in-process, no `Gateway` suffix), for the version in force and its owner team, the traffic of the staleness window ending at the pass: for each operation, the calls counted by every replica in the shared store, and the samples of its equivalence classes, their masked values replaced. The domain (`ReplayTraffic` (new), `OperationSamples` (new), Catalogue) keeps, for each operation the comparison touches and does not remove, at most 5 samples, the classes of the most calls first, then in their order of appearance, named `traffic-sample-1`…; an operation of no call counted has none: « pas de trafic observé ». `ReplayedExamples` carries the samples beside the verified examples; `ReplaySelection` keeps, names and numbers only, the samples by operation and the calls they represent, dated by the pass (`SampledAt`). The import check waits for the samples too.
- Test design published query `IDesignTrafficSamples` (new, `TrafficSamplesOfDesign`): for a team space and an API, the classes of the calls received since a moment, one sample each with the calls of its class and `traffic.dedup v1`, each body value the sender masked replaced by the chain of PRD §9 (`ObservedCases.Unmasked`); a sample that still holds a masked value (no seed, no rank resolves it, or a masked path or query parameter) is left out, never written.
- `ForgeReplayPullRequests` (adapter, changed): the samples are written in the same APIExamples file, under their operation, after the verified examples; the body of the replay pull request lists each sample with its operation, its calls and the algorithm that produced it, `traffic.dedup v1`.
- `ReadApiChanges` (Query, changed): each operation of a comparison with a replay carries `Samples` (new `TrafficSamplesViewModel`: samples, calls represented, sampled at), none for an operation the replay did not sample (removed, or no replay). `WriteChangesContext` (Query, changed): the same counts under each operation, never a value. Web UI « Changements »: one line under the operation, « 5 échantillons de trafic · 1 240 appels représentés · le 2026-12-09 » or « pas de trafic observé ».

## Scenario groups

1. AC-01, AC-04 (samples in the replay pull request, no sample for an operation without traffic): `PrepareVersionReplays` with the real Test design sampler over an in-memory log and the real forge adapter.
2. AC-02 (masked IBAN replaced, `amount` kept, no mask in git): the same, reading the file written.
3. AC-03, AC-04, AC-05 (counts on the page and in its Markdown, dated, no value): `ReadApiChanges` then `WriteChangesContext`; then the HTTP entry point and the web UI.

## Assumptions

- Q1 (validated): the review of the replay pull request by the owner team is enough; no review step in Foundry.
- Q2 (validated, with a limit): the calls represented are the calls of the operation counted by every replica in the shared store over the window (the union of the replicas). The values of the samples exist only in the memory of the replica that received them (the shared store keeps no value, NFR-02, EP-001-S09): the samples are the classes of the traffic the replica running the pass keeps. Sharing the samples themselves between replicas would keep traffic values in the shared store, which the counts rule forbids: left open.
- Q3 (validated): at most 5 samples per touched operation, over the staleness window of the instance (`foundry.catalogue.stale-after`, 7 days by default). With 6 classes, the 5 of the most calls are written; the example of AC-01 (6 classes) therefore shows 5 samples.
- Q4 (validated): the dependency on the persisted traffic counts is declared (delivered).
- A sample that still holds a masked value is not written (AC-02: « **** » never reaches git); masked path or query parameters keep their value in phase 1, so such a sample is left out.
- The samples are taken when the replay pull request is opened or rewritten (Q2 of the replay); their date is that pass.
