# Flow binding

Each flow a team space observes, the traffic of one service as its Collector names it (`service.name`), is compared with one contract only: the contract it is bound to (E2.4). Foundry binds a flow by its name first, then by the correspondence a team declared, in Microcks (labels of the API's APIMetadata: its service name, its host, its version) or, without Microcks, in its `.foundry/mappings.yaml`; a flow it cannot bind is listed as unmatched traffic, with the line a person adds to bind it. When a contract lives both in Microcks and in the team's repository, the team's configuration designates the primary source, the only one Foundry ever proposes to change; the other, secondary, is compared with it and never changed.

Contexts: [Traffic observation](../traffic.md) (the flow of each exchange), [Test design](../design.md) (the binding, the candidates of a bound flow), [Team context](../teamcontext.md) (the declared correspondences, the primary source), [Contract governance](../contract.md) (the sources of each contract, the comparison of the secondary, the correction of the primary only). Tactical design: [traffic.md](../../../architecture/traffic.md), [design.md](../../../architecture/design.md) § Flow binding, [teamcontext.md](../../../architecture/teamcontext.md), [contract.md](../../../architecture/contract.md) § Contract sources. PRD: E2.4, §10 (`config.yaml`: primary and secondary sources; `mappings.yaml`: flow → contract), §14 (flow → contract mapping), §11 Isolation, §19 (Sources, zone 2; Contract vs traffic, zones 1, 4 and 5).

```mermaid
timeline
  title Flow binding
  section Command
    KeepQueuedTraces : each exchange keeps the service.name, service.version and host of its span
  section Event
    TrafficReceived : unchanged, its exchanges now carry their flow
  section Query
    BindTrafficFlows : Test design, the flows of a team space and their contract
    ListContractSources : Contract governance, the primary and secondary source of each API
    CorrectContract : refused on a secondary source
  section Read Model
    TrafficFlowBindings : Sources zone 2 traffic mapping, Divergences zone 5 unmatched traffic
    ContractSourceList : Sources zone 2 primary and secondary, Divergences zone 4 secondary sources
```

## Keep the flow of each exchange

Context: Traffic observation. Trigger: `KeepQueuedTraces` and `ImportHarFile`, as in [Traffic reception](../traffic-reception/README.md) and [HAR import](../har-import/README.md).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Gateway | `ITraceReaderGateway` | each span's attributes, now with the `service.name` and the `service.version` of its resource |
| State change | Domain Event | `TrafficReceived` (unchanged) | each `Exchange` with its `Flow` (`Release: ServiceRelease` of `Name: ServiceName?` and `Version: ServiceVersion?`, `Host: HostName?`) |
| Outcome | Read Model | `ObservedExchange` (open host service `ListObservedExchanges`) | `Service: optional text`, `Host: optional text`, `Version: optional text`, beside its other fields |

Rules:

- The service of a span is the `service.name` attribute of its resource (`ResourceSpans.Resource`), as OpenTelemetry SDKs set it; a span that carries its own `service.name` keeps it. The resource's other attributes are skipped, each counted against the bounds of the export like a span's attribute.
- The version is the `service.version` attribute of the same resource, given to each of its spans; a span that carries its own keeps it, and a span that names another service than its resource does not take the version of the resource.
- The host is the span's `server.address` (HTTP semantic conventions). A HAR call names no service, and HAR has no field for the version of a service: it belongs to no flow, and no label binds it.
- Untrusted text (§11 Données): a `service.name` or a `service.version` blank or longer than 255 characters, and a host blank or longer than 253, read as absent, never cut; their characters count in the traffic a team space keeps like the other fields.
- An exchange a Collector exported without a service is unnamed: unless a label declares its host, no rule binds it, it reaches no contract and the unmatched traffic counts it (`Unnamed`) until its Collector names the service. A call of an imported HAR file matches every contract by its path.

## Bind each flow to its contract

Context: Test design. Trigger: the person opens the Sources screen (zone 2) or the tab « Traffic coverage » of Quality (zone 5); Test design also binds before it lists the candidates of each API.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `BindTrafficFlows` (`Foundry.Application.Design`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListObservedExchanges` (Traffic observation) | the exchanges kept, each with its service, version and host |
| Reads | Query | `ListTeamContracts` (Test design), `IOwnedApis` | the contracts of the team space, each with its owner; the Microcks labels of each API |
| Reads | Query | `ITeamSpaceMappings.TrafficOf` (Team context) | `MappedFlows`: `Flows: list of MappedFlow` (`Service: text`, `ApiName: text`, `ApiVersion: text`) |
| Outcome | Read Model | `TrafficFlowBindings` | `Apis: list of ApiCorrespondenceView` (`ApiName`, `ApiVersion`, `Correspondences: list of (Rule, Name)`, `Flows: list of BoundFlowView (Service, Rule, Exchanges: count)`), `Unmatched: list of UnmatchedFlowView` (`Service`, `Host: optional text`, `Exchanges: count`, one per service and host), `Unlisted: count`, `Unnamed: count`, `Unreached: list of text` |

Rules (E2.4, §14), in this order, the first that names exactly one API binding the flow:

1. `service-name`: the service name is the API's name. Both are compared as written in lower case, every run of characters other than letters and digits read as one `-`: `api-pastry` names API Pastry, and so do `API_Pastry` and `api pastry`.
2. `microcks-label`: the API's Microcks labels (the `metadata.labels` its APIMetadata sets, read through the API's service) hold `foundry-service-name` with the service name (`foundry-service-name: orders-svc` names Order API 1.3), compared the same way. The key has no dot: Microcks keeps labels as MongoDB map keys and refuses an APIMetadata whose label key holds one, so `foundry.service-name` could never be set. Two more labels tell apart the APIs whose traffic comes under one name, `foundry-service-host` and `foundry-service-version`: see [By host and by version](#by-host-and-by-version).
3. `team-mapping`: an entry of the section `traffic` of the team space's `.foundry/mappings.yaml` names the service and the API by its name and version:

   ```yaml
   traffic:
     - service: orders-svc
       api: Order API
       version: "1.3"
   ```

- A rule that names two APIs or more binds nothing (two versions of API Pastry for `api-pastry`): the next rule decides, and a label or a mapping line names the version. A flow no rule binds is unmatched.
- §11 Isolation, API ownership: a flow is bound only to a contract its team space owns. Another team's API, or one without owner, is never a correspondence: its name, its labels and a mapping line naming it bind nothing, and the flow is listed unmatched.
- The APIs are those `ListTeamContracts` reads (Microcks and the team's repository); an API in both is one API. A source that did not answer is listed in `Unreached`: a flow its labels would bind is unmatched until it answers.
- Each API lists its correspondences: its name as a service name, then its `foundry-service-name` label (or, once it declares a host or a version, what its labels ask for together and not its name: `microcks-label`, `microcks-host`, `microcks-version`), then each mapping line naming it, so the Sources screen shows them even before any traffic; and the flows bound to it, with the rule that bound them and their exchanges, at most 100, the others counted in `Unlisted`. The table is indexed by what each rule declares: binding a flow is at most eight lookups per rule, whatever the number of APIs, and each distinct service, host and version is bound once.
- Exchanges are grouped into flows by the key of their service (`Orders_Svc` and `orders-svc` are one flow, named as first observed); the calls of one service that labels send to several APIs are listed under each, those left unmatched apart. Unmatched flows are listed by service and by host, one row for each host (compared in lower case and without port), in the order they first appeared, the first host of each service before the further ones, so that a person sees which host to label and a service on many hosts never hides the others; at most 100, the others counted in `Unlisted`. An unnamed exchange (no `service.name`) is listed under its host when a label binds it; otherwise it is no flow: it is counted in `Unnamed`, never listed.
- Observed values are compared after this lower-casing, as text; no pattern of a contract and no expression of the team is ever run on them. A `.foundry/mappings.yaml` that cannot be read, is larger than 1 MiB, or whose real path leaves the team space's folder reads as no mapping, logged; an entry without service, API or version is skipped alone, the others still bind; a version is read as written (an unquoted `1.10` stays `1.10`). A mapping line naming an API the team may not bind to (another team's, or one Foundry does not know) binds nothing, and the unmatched flow says so: « mappings.yaml names Shop API 1.0: unknown API ». A label or a mapping value longer than 255 characters names nothing. One exchange never fails the list of a team space.
- The candidates of an API ([Traffic reception](../traffic-reception/README.md) § List the candidates of each API) take the exchanges of the flows bound to it; a flow bound to another API gives it no candidate. A call of an imported HAR file is matched by its path against every contract (E2.17). An unmatched flow, or an exchange exported without a service, reaches no contract: its paths may match several, so a person decides which contract it belongs to by binding it (decided by the PO, 2026-12-07); the unmatched list tells the team which flows to bind.

### By host and by version

Several services may send their traffic under one `service.name`: two versions of an API, or all the APIs behind a gateway. The APIMetadata of an API then says which calls are its own, with one, two or three labels:

```yaml
apiVersion: mocks.microcks.io/v1alpha1
kind: APIMetadata
metadata:
  name: API Commande
  version: "1.3"
  labels:
    foundry-service-name: gateway                  # service.name
    foundry-service-host: orders.recette.example   # server.address
    foundry-service-version: "1.3.0"               # service.version
```

What identifies a call is its service, its host and its version (`FlowIdentity`); a flow stays the traffic of one service, whose calls may go to several contracts.

- **Everything declared matches.** A call that lacks a declared host or version, or carries another, is not bound to the API, neither by its labels nor by the name of the API. A line of `.foundry/mappings.yaml` still binds it: a person wrote it.
- A host alone binds every service on that host, and a call exported without `service.name` too. A version alone is that of the service named as the API: `2.0.0` is shared by many services. Beside `foundry-service-name`, it is that of the service named.
- Hosts are compared in lower case, without port (`Orders.Recette.Example:8443` is `orders.recette.example`) nor final dot; the port is a number, and an IPv6 address has one only after its brackets (`[2001:db8::1]:8443`). A value that holds a `/`, a URL (`https://orders.recette.example`) or a path, is no host: the label is ignored, as if it were not set, and the API keeps its name or its other labels; the Sources screen then lists no host for it. Versions are compared as written: `v2.0.0` is not `2.0.0`. Quote the value in YAML. No pattern: one host and one version per API.
- A label that asks for the host or the version of a call goes before the names of the APIs: with API Paiement 2.0 declaring `2.0.0`, the calls of `api-paiement` in `2.0.0` go to it.
- An API that declares a host or a version still counts when Foundry tests whether a name is unique. When API Paiement 1.0 then declares nothing: the calls in `2.0.1`, in `1.0.0` or without `service.version` may be of either version, so they stay in the unmatched traffic. The team labels both versions, or a line of `mappings.yaml` binds the calls that remain.
- **Never guessed.** When the labels of two APIs match a call, even one by its service alone and the other by its service and its host, the call stays in the unmatched traffic until a person decides: they correct a label, or add a line to `mappings.yaml`. That line names a service only: it binds every call of the service the labels leave.
- Without `foundry-service-host` nor `foundry-service-version`, nothing changes: the name, then the label, then the line, whatever the host and the version. A blank label declares nothing; beside a host or a version, a label longer than 255 characters leaves the API bound by none of them.
- While Microcks does not answer, what the labels ask for is unknown: an API the repository also holds is bound by its name alone until Microcks answers again. The [traffic counts](../traffic-counts/README.md) bind by the labels read last.
- A call of an imported HAR file is matched by its path as before, whatever the labels say.

The contract consolidated from the traffic of a flow ([Contract from traffic](../contract-from-traffic/README.md)) reads only its unmatched calls; it is refused when every call is bound.

Observed: `TrafficFlowBindings` (`GET /api/traffic/bindings`): API Pastry 2.0 ← `api-pastry` (`service-name`), Order API 1.3 ← `orders-svc` (`microcks-label`, or `team-mapping` without Microcks), `loyalty-svc` unmatched with host `loyalty.preprod.local`.

## Designate the primary source

Context: Team context. Trigger: Contract governance, before it lists the sources of the contracts or corrects one.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpacePrimarySources` (`Foundry.Application.TeamSpace.Published`) | `TeamSpaceId` |
| Reads | Gateway | `ITeamContractSourcesGateway` | the key `sources.primary` of `.foundry/config.yaml`: `microcks` or `git` whatever their case; any other value keeps the repository primary, logged once per team space and value, sanitized |
| Outcome | Read Model | `PrimarySource` (shared kernel) | `microcks` or `git` |

Rules (E2.4, §10):

- `sources: {primary: microcks}` designates Microcks, `sources: {primary: git}` the team's repository. Nothing, or any other value, designates the repository: the default that the audit already applied (PO default: until `config.yaml` names it, the primary source is the repository, which Foundry changes through a pull request).
- The designation matters only for an API version both sources hold, by its name and version (the audit's rule): its copy in the designated source is primary, the other secondary, and only that secondary's correction is refused. A contract whose version only one source holds is its own primary source and stays correctable, whatever other version the other source holds; every version is its own row, none dropped.

## List the sources of each contract

Context: Contract governance. Trigger: the person opens the Sources screen (zone 2) or the tab « Traffic coverage » of Quality (zone 4).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListContractSources` (`Foundry.Application.ContractAudits`) | `TeamSpaceId` |
| Reads | Query | `ListTeamContracts` (Test design), `ITeamSpacePrimarySources` (Team context) | as above |
| Reads | Gateway | `IContractOutlines` | the API of each text |
| Reads | Query | `ClassifyCompatibility` | the primary's text as current, the secondary's as proposed |
| Outcome | Read Model | `ContractSourceList` | `Apis: list of ContractSourcesView` (`ApiName`, `ApiVersion`, `Primary: SourceView (Source, Artifact, Key)`, `Secondary: optional SourceView`, `Comparison: in-sync \| differs \| not-compared`, `Operations: count`), `Unreached: list of text` |

Rules:

- One row per API name the team space owns or shares (API ownership: another team's API is not listed, §11 Isolation), its version that of its primary copy.
- The secondary is compared with the primary by `diff.classifier v1` ([Contract compatibility](../contract-compatibility/README.md)): `in-sync` when their shapes are the same, `differs` with the number of operations one of its changes names otherwise, `not-compared` when either text cannot be classified (too large, unreadable) and for an API without secondary. Reported only: nothing is written anywhere, the secondary is never changed (E2.4).
- A contract Foundry cannot outline is left out, as in the audit.

Observed: `ContractSourceList` (`GET /api/contracts/sources`): Order API 1.3, primary Microcks `Order API-1.3.yaml`, secondary git `openapi.yaml`, `differs` on 1 operation.

## Correct only the primary source

Context: Contract governance. Trigger: the person asks for the corrected version of an audited contract (Audit, zone 4), as in [Contract correction](../contract-correction/README.md).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `CorrectContract` | as before |
| Reads | Query | `RetrieveContractAudit` and the audits of the team space, `ITeamSpacePrimarySources` | the part the contract's source plays among the sources of its API |
| Outcome | Read Model | `ContractCorrection` | unchanged, for a primary source |

Rules:

- A contract whose audit shows it `secondary` is never corrected: `ContractIsSecondarySource` (`Contract: text`, `Primary: text`, the key of the primary copy, HTTP 409, « Order API 1.3 is a secondary source: Foundry compares it with its primary source microcks:Order API-1.3.yaml and never changes it »). Its preview and its pull request are refused alike, before any forge is asked.
- The primary is corrected as before: a git primary through a pull request, a Microcks primary previewed and downloaded, never written (Foundry never writes to Microcks).
- The Quality screen shows the part of each source as the designation makes it (`git · secondary` once Microcks is primary) and offers no correction for a secondary.

## List the unmatched traffic

Context: Test design. Trigger: the person opens the tab « Traffic coverage » of Quality (zone 5).

Read Model: `TrafficFlowBindings.Unmatched` and `.Unlisted`, as above.

Rules: each row shows the service name and one host of the flow (a service called on several hosts has one row for each), and the action « Add mapping »: it writes, for the API the person picks among her own, the entry to add to the section `traffic` of `.foundry/mappings.yaml` (or the label `foundry-service-name` to set on the API's APIMetadata in Microcks, with `foundry-service-host` and `foundry-service-version` when several APIs share the name); the entry binds every remaining call of the service, on every host and in every version, and the screen says so; Foundry never writes the team folder nor Microcks itself (E5.3, principle 5). The next list binds the flow once the entry is merged.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Keep the flow of each exchange | #41 AC-01, AC-02, AC-04 (the service name and host the binding reads) |
| Bind each flow to its contract | #41 AC-01 (`service.name` = API name), AC-02 (APIMetadata label, `.foundry/mappings.yaml`), zone 2 of the Sources mock-up (traffic mapping); #1129 AC-01 (by host), AC-02 (by version), AC-03 (everything declared matches), AC-04 (never guessed), AC-05 (nothing changes without these labels) |
| Designate the primary source | #41 AC-03 (Microcks designated primary) |
| List the sources of each contract | #41 AC-03 (the secondary compared), zone 2 of the Sources mock-up, zone 4 of the Contract vs traffic mock-up |
| Correct only the primary source | #41 AC-03 (only the primary source targeted, the secondary never changed) |
| List the unmatched traffic | #41 AC-04, zone 5 of the Contract vs traffic mock-up |
