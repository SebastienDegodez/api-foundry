# The .NET solution

`Foundry.slnx`, at the repository root, holds the layers `Foundry.Domain` (no package), `Foundry.Application`,
`Foundry.Infrastructure`, and two Native AOT entry points, `Foundry.Api` and `Foundry.Cli`, which reference Infrastructure only (Skraft V2 clean-architecture-dotnet). `Foundry.Analyzers` holds the Roslyn analyzers of the domain. The overview is [ARCHITECTURE.md](../../ARCHITECTURE.md); this page holds the details.

| Goal | Command (from the repository root) |
| --- | --- |
| Build | `dotnet build Foundry.slnx -c Release` |
| Test | `dotnet test --solution Foundry.slnx -c Release` (global.json at the root selects the test platform) |
| Format | `dotnet format Foundry.slnx` |
| Native AOT gate | `bash scripts/aot-check.sh` |
| Mutation (Domain and Application, 90 %) | `bash scripts/mutation/mutation.sh since origin/main` (changed files), `bash scripts/mutation/mutation.sh full` (everything) |
| Mutation from the API tests (Domain and Application, gate in mutation-api.yml rising to 80 %, needs Docker) | `bash scripts/mutation/mutation.sh api` |

A runnable sample (Keycloak, Microcks, web page, smoke test) is in `samples/docker-compose/README.md`.

Production projects are `IsAotCompatible` and every warning is an error, so a dependency that is not
trim or AOT safe fails the build.

## Tests

Two test projects, as Skraft V2 `clean-architecture-testing` prescribes (exactly two per bounded context, never one per layer):

| Project | What it proves | How |
| --- | --- | --- |
| `Foundry.UnitTest` | Use cases through Gherkin; the Roslyn analyzers | Reqnroll (`Reqnroll.xunit.v3`, Microsoft Testing Platform), one folder per feature (`TeamSpace/`: bindings, in-memory fake, `.feature`). `Analyzers/` holds the analyzer tests (`Microsoft.CodeAnalysis.CSharp.Analyzer.Testing`, compiled against the reference assemblies of the target framework). Analyzer tests stay in this project because the skill forbids a third test project; they need no container and no host. |
| `Foundry.IntegrationTest` | Entry points, real infrastructure, architecture | `Api/` (in-process host, `WebApplicationFactory`), `Cli/`, `Containers/` (Testcontainers.NET) and `Architecture/` (NetArchTest, a CI gate). No Gherkin here. Needs a Docker daemon. |

`reqnroll.json` sets `missingOrPendingStepsOutcome` to `Error`: a step without binding, or left pending, fails its scenario.
The two `team-space` scenarios not delivered yet (S2, S3) are the only exceptions, excluded **explicitly and visibly**: `TeamSpace/PendingScenarios.cs` lists their exact names (`pending-scenarios`), a `BeforeScenario` hook reports exactly those as *skipped* with the reason, and `PendingScenariosTest` refuses a name no scenario carries. A scenario leaves the list when its story delivers it. (This narrows the skill's "never exclude a scenario": the list is by exact name, S1 can never be on it, and nothing else can pass undefined.)

### Containers: one per run, not one per class

`SharedInfrastructure` (an xUnit v3 assembly fixture) starts ONE Microcks (uber image) and ONE Keycloak (images pinned in `SharedInfrastructure`, network alias `keycloak` on a shared network so the `microcks` realm's front-end URL `http://keycloak:8080` resolves; it imports `microcks-realm.json` and `foundry-realm.json`) once per run, on first use (a test class that needs them declares `IClassFixture<StartedContainers>`), and removes both even if one fails to. This deliberately deviates from the skill's one container per test class: the cloud machine crashed with about 20 containers. The simulation artefacts are in `tests/Resources/`.

### Architecture rules (NetArchTest)

`Foundry.IntegrationTest/Architecture` holds the rules, with the allow-list of the skill. Assemblies load through the marker interfaces (`IDomainMarker`, `IApplicationMarker`, `IInfrastructureMarker`, `IApiMarker`, `ICliMarker`), never by name. Each rule has a counter-example test (`CounterExampleTests`, fixture types that break it) proving it can fail.

- Project references: Domain none; Application Domain; Infrastructure Application; Api and Cli Infrastructure only (a Roslyn analyzer reference is no dependency)
- Domain depends only on itself and `System`, minus `System.IO`, `System.Net`, `System.Data`; no other layer, no `Microsoft.*`
- Application depends only on itself, Domain and `System` (same minus); no adapter, entry point, `Microsoft.AspNetCore`, `Microsoft.Extensions`, `System.Net.Http`, `System.IO`
- Infrastructure uses neither Api nor Cli
- Application features use no other feature but `Shared`, and `Shared` uses no feature
- Domain contexts use no other context but the shared kernel, which uses no context
- Only the Propose use cases run the example generation
- The core uses no `System.Random` nor `RandomNumberGenerator`: randomness goes through a domain interface
- The core formats no user-facing text: no `System.Resources`, no `CompositeFormat`, no call to `string.Format` (Cecil scan of the method bodies)
- No abbreviation (a fixed list) in a Domain type, field, property or method name
- Domain classes are sealed
- Layout: Domain exceptions in the `Exceptions/` folder of their context; each Application use case in a folder named after it; an Application interface that reaches the outside ends with `Gateway`
- The command line uses no other entry point (`Foundry.Api`): with the project reference rule, `Foundry.Cli` reaches the core through Infrastructure only

Run them alone (the assembly fixture still starts the shared containers):
`dotnet test --project tests/Foundry.IntegrationTest -c Release --filter-namespace "Foundry.IntegrationTest.Architecture"`.

Rules deliberately not enforced:

| Rule | Why not |
| --- | --- |
| Discovery of extension algorithms only in Infrastructure | There is no type scan in Native AOT: algorithms are registered (`Plugin/RegisteredAlgorithmDeclarations`), composed only in `Foundry.Api`/`Foundry.Cli` through Infrastructure. |
| Entry points take their dependencies through their constructor | There is no field injection: minimal API endpoints and use cases receive services as parameters or primary-constructor arguments; the compiler offers nothing else for AOT. |
| Domain classes hold at most two instance fields | Already a compile error on the Domain through analyzer FA001 (below), with its own tests, so no second guard. |

### Foundry.Analyzers

Roslyn analyzers (netstandard2.0, targeting the compiler of the SDK) referenced as an analyzer by `Foundry.Domain` only; a
violation is a build error there.

| Id | Rule |
| --- | --- |
| FA001 | At most 2 instance fields per class, record or struct (auto-property backing fields, positional record components and field-like events count; static and constant members do not). |
| FA002 | No `else`. |
| FA003 | One level of indentation per method: a control statement (`if`, loops, `switch`, `try`, `using`, `lock`) holds no other one. A lambda is part of the body that holds it, so a control statement in a lambda inside a loop or an `if` is nested; a local function is a body of its own. |

Run the heavy parts from the repository root, one at a time on a shared machine:
`flock /home/user/wt/heavy.lock dotnet test --project tests/Foundry.IntegrationTest -c Release`.

### Contract compatibility (EP-010-S03)

`contract-compatibility.feature` is bound: its nine scenarios run through `PreviewContractCorrectionUseCase` of Proposal (EP-011-S13, bindings `ContractCompatibility/ContractCompatibilitySteps`, shapes `OrderShapes`); S8 opens the pull request of the preview through `OpenContractCorrectionPullRequestUseCase`. `contract-correction.feature` runs its sixteen scenarios likewise (`ContractCorrection/ContractCorrectionSteps`, doubles `CorrectionSources`, forge included, and `DecisionJournal/InMemoryContractChangeJournal`): the preview, the pull request (`Proposal/OpenContractCorrectionPullRequest`: `CorrectionPullRequests`, `ContractChangeTrace`, port `IContractChangeJournalGateway`) and its refusals. Domain `Foundry.Domain/Contract` (`CompatibilityClassifier`, `ChangeIndex`, `FacetKind`, `FactPlace`…), `Foundry.Application/Shared/Contract` (`ClassifyCompatibilityUseCase`, `CorrectContractUseCase`, `IContractShapes`; the refusal is the audit's `ContractNotReadableException`), `Foundry.Infrastructure/ContractCompatibility/YamlContractShapes` (the shape reader, built on the audit's event-based `YamlTree`). The reference datasets (`tests/Resources/reference/`) are checked by `ContractCompatibilityReferenceTests`.

### Traffic reception (EP-012-S01)

`traffic-reception.feature` and `reception-without-hindrance.feature` are bound in `Foundry.UnitTest/TrafficReception` with the doubles `InMemoryTraffic`, `InMemoryTrafficQueue`, `ObservedSpans`. All seventeen scenarios run; S4, S5, S8 and S9 of `traffic-reception.feature` open traffic candidates through Test design's `ListTrafficCandidatesUseCase` and `ProposeTrafficExamplesUseCase` (see below). Domain `Foundry.Domain/Traffic` (spans, exchanges, credentials of a recording, queue capacity, retention, team token), `Foundry.Application/Traffic` (`IngestTracesUseCase`, `KeepQueuedTracesUseCase`, `ForgetExpiredTrafficUseCase`, `ImportHarFileUseCase`, `SummarizeTrafficReceptionUseCase`, the ports `ITraceReaderGateway`, `IRecordingReaderGateway`, `ITrafficQueue`, `ITrafficTokensGateway`, `IApiHosts`) and its open host service in `Foundry.Application/Shared/Traffic` (`ListObservedExchangesUseCase`, `RetrieveObservationWindowUseCase`, `IExchangeLog`, `ITeamTrafficSettingsGateway`). Payloads are `ReadOnlyMemory<byte>` (no `System.IO` in the core). The domain tests are in `Foundry.UnitTest/Traffic`.

### Traffic candidates proposed (EP-012)

`traffic-deduplication.feature` (`Foundry.UnitTest/TrafficDeduplication`) and `unstable-and-masked-fields.feature` (`Foundry.UnitTest/UnstableAndMaskedFields`) run through `Foundry.Application/Design/ListTrafficCandidates/ListTrafficCandidatesUseCase` and `Design/ProposeTrafficExamples/ProposeTrafficExamplesUseCase` (refusal `TrafficCandidatesNotFoundException`, `ApiOwnedByAnotherTeamException` for another team's API): the candidates of `TrafficCandidates` (one per class of calls, E2.16), their unstable response fields as Microcks expressions (E2.14), their masked body values resolved by the value chain of PRD §9 when the team space has a seed (`RetrieveGenerationSettingsUseCase.RetrieveIfSeeded`), kept and noted `MaskedValueToComplete` otherwise, the proposal then noted `MaskedValuesWithoutSeed` (E2.15), submitted through `SubmitProposalUseCase` and read back through `RetrieveProposalUseCase`. Doubles: `InMemoryObservedCalls` (exchange log, settings, clock), `TrafficProposalWiring` (the candidates wired as the composition root wires them), `WrittenExamples` (the `IApiExamplesWriterGateway` that keeps the written `ExampleSet`), `PaymentsContract`. `confidence-score.feature` S11 reuses these steps. No scenario is pending any more.

### Workflows from correlated traffic (EP-012)

`traffic-workflows.feature` (`Foundry.UnitTest/TrafficWorkflows`) runs through Test design's open host service `Shared/Design/ComposeTrafficWorkflows/ComposeTrafficWorkflowsUseCase` (published language `CorrelationView`, read model `TrafficWorkflows`) and Proposal's `PreviewTrafficWorkflowsUseCase` and `DownloadTrafficWorkflowUseCase` (refusal `ScenarioWorkflowOutdatedException`, delivery `WorkflowDelivery`, as for a scenario's workflow). The domain `JourneyFinder` groups the `2xx` calls into sessions by the correlation header (request, else response), by the trace id when the team falls back (§14 H9), and `WorkflowComposer` grounds the sequence most sessions follow. Doubles: `CorrelatedTraffic` (exchange log that remembers every value it carries, so S3 proves none reaches the file), with the `ScenarioWorkflows/` doubles for the contract, links and writer. `JourneyFinderTests` and `TrafficWorkflowEdgesTests` cover the bounds and edges the Gherkin leaves open. The REST endpoint (`POST /api/workflows/traffic`) is not wired yet.

### HAR import (EP-012-S02)

`Foundry.Infrastructure/HarImport/HarRecordings` reads a HAR file for `ImportHarFileUseCase` (`IRecordingReaderGateway`) with its bounds and refusals (`RecordingTooLarge`, `RecordingNotReadable`, `RecordingFieldRepeated`), token by token over `Utf8JsonReader` (`HarJson`), its URLs read by `System.Uri` and its base64 bodies by `Convert.FromBase64String`. `HarImport/HarRecordingsTests` runs on the `pastry-session-har` reference files. `har-import.feature` runs through `HarImport/HarImportSteps`, `IApiHosts` composed from Test design's open host service `Shared/Design/ListServedHostsUseCase` (port `IContractServers`, an in-memory double in the tests); S6 and S11 read the traffic candidates and propose them through `ProposeTrafficExamplesUseCase`.

### OTLP adapters (EP-012-S03)

`Foundry.Infrastructure/Traffic`: `OtlpTraces` (the `ITraceReaderGateway`) over `OtlpProtobufTraces` and `OtlpJsonTraces` (see `docs/architecture/pitfalls.md`), `InMemoryTrafficQueue`, `InMemoryExchangeLog` (one lock), `ConfiguredTrafficTokens`. The JSON reader walks `Utf8JsonReader` (UTF-8, a byte order mark skipped); a double attribute is written `double.ToString("R")` by both readers. The OpenTelemetry protos are vendored in `Foundry.UnitTest/Traffic/Protos` (Apache 2.0, `NOTICE.txt`) and compiled by Grpc.Tools into the `OpenTelemetry.Proto.*` messages that build the test payloads; the production readers never build them. `SystemTrafficClock` has no port: the core takes `TimeProvider` (S01), so the host registers `TimeProvider.System`. `ITeamTrafficSettingsGateway` is implemented by `FileSystemTeamFolder` (see below). The adapter tests are in `Foundry.UnitTest/Traffic` (no container), on `pastry-session.otlp.json`.

### OTLP receiver (EP-012-S04)

`Foundry.Api/Traffic` is the OTLP receiver: `OtlpReceiver`, an `IHostedService` that runs a Kestrel of its own (apart from the web host) with `POST /v1/traces` on `foundry.otlp.http.port` (4318, HTTP/1.1, protobuf or JSON, plain or gzip) and `TraceService/Export` on `foundry.otlp.grpc.port` (4317, HTTP/2 by prior knowledge, HTTP/1.1 answered 415: `Http2PriorKnowledge`). Statuses, reason phrases, `Retry-After`, gRPC codes, Trailers-Only refusals and `RetryInfo` come from `OtlpAnswer`, bounds (`OtlpLimits`, settings `foundry.otlp.http.*`), slots (`OtlpSlots`), connections (`OtlpConnections`, `ConnectionCount`). gRPC is read by hand, not through Grpc.AspNetCore, which reads the whole message before a service runs (see `docs/architecture/pitfalls.md`). `TrafficComposition` wires the receiver: tokens file (`foundry.traffic.tokens-path`), queue (`foundry.traffic.queue-spans`, 4 096, below 1 stops the start), exchange log bounds, `TimeProvider.System`, keeping each queued export, forgetting expired traffic every ten minutes. Settings are read under their `foundry.*` name (`foundry:otlp:http:port`) or the matching environment variable (`FOUNDRY_OTLP_HTTP_PORT`). Each team's traffic settings come from its `.foundry/config.yaml` under `foundry.team-spaces.directory` (default `team-spaces`), read by `FileSystemTeamFolder`. The traffic routes (`/api/traffic/...`) are M5.

Tests (`Foundry.IntegrationTest/Traffic`, one shared host, collection `otlp-receiver`, run one after the other): reception, encodings, a full queue, innocuity (OpenTelemetry .NET SDK exporting in gRPC), a walking skeleton, a Collector export, answers, connection count and queue start-up; what is received is read from the exchange log, and the host reads the test team folders (`tests/Resources/team-spaces`: payments-team's `response_body` alias, paused-team switched off) through `FileSystemTeamFolder`. The latency guards (`TrafficQueueFullTest`, `ReceptionInnocuityTest`) carry the trait `Category=Timing`. `CollectorExportTest` starts one `otel/opentelemetry-collector:0.115.0` that reaches the host through Docker's host gateway (`host.testcontainers.internal`), no other container. The OTLP protos come from `Foundry.UnitTest/Traffic/Protos`; production builds no OTLP message.

### Team folder file adapter (EP-012-S05)

`Foundry.Infrastructure/TeamContext/FileSystemTeamFolder` implements `ITeamTrafficSettingsGateway`: `<directory>/<team space>/.foundry/config.yaml`, read only when it is a regular file whose real path stays in its team space's folder (`TeamFiles`: every link of the path resolved with `FileInfo.LinkTarget`, a file with content, so a named pipe, a device or a link to another team's file reads as absent), `traffic.bodyAliases`, `traffic.retentionDays` (a whole number from 1 to 30, else 7) and `traffic.enabled: false`. The YAML is read by `TeamYaml` over YamlDotNet's parser into its representation model (no reflection serializer): strict UTF-8, first document only, YAML 1.2 core schema scalars, aliases resolved, last value of a key written twice, at most 1 Mi characters and 64 nested collections. The team context's other interfaces build on the same helpers. Tests: `Foundry.UnitTest/TeamContext/FileSystemTeamFolderTest` (traffic and isolation) and `TeamYamlTest`.

### OpenAPI consolidated from traffic (EP-012, E2.4)

`contract-from-traffic.feature` is bound in `Foundry.UnitTest/ContractFromTraffic` and its eleven scenarios run (`ContractFromTrafficSteps`, doubles `OrdersTraffic`, `InMemoryProposedContractStore`, the path decisions of `PathPatternDecisions/InMemoryPathDecisions`, Microcks as `CorrectionSources`). Domain `Design/Services/TrafficConsolidation` (with `OperationCalls`, `QueryTally`, `PatternedCall`, `ConsolidatedDocument`, `ConsolidatedOperation`, `ConsolidationReport`) over the existing `SchemaInferenceV1`. Test design publishes the consolidation as `Shared/Design/ITrafficContractConsolidation` (query, `ConsolidatedContractViewModel`, `TrafficFlowBoundException`, `TrafficFlowNotFoundException`), implemented by `Design/ConsolidateTrafficContract/ConsolidateTrafficContractUseCase`; Proposal's `PreviewTrafficContractUseCase` and `DownloadTrafficContractUseCase` read only that interface and keep the proposed contract through `IProposedContractRepository` (`FileProposedContractStore`, see [proposal.md](proposal.md#repository)). The document is written by `Foundry.Infrastructure/GeneratedDocuments/YamlGeneratedDocuments` (YamlDotNet emitter) and the scenarios read it back with YamlDotNet (`FlatYaml`). The `/api/traffic/contracts` routes come with M5.

### Field divergences and their follow-up (EP-012)

`field-divergences.feature` (`Foundry.UnitTest/FieldDivergences`, doubles `DivergenceTraffic`, `OrderContracts`) runs its nine scenarios through `Design/ListFieldDivergences/ListFieldDivergencesUseCase` (`FieldDivergenceListViewModel`), which reads the calls of each contract through `TrafficCalls` and compares them with the domain's `ComparedCalls` (`OperationComparison`, `CallComparison` over the existing traffic table of `diff.classifier v1`). `divergence-follow-up.feature` (`Foundry.UnitTest/DivergenceFollowUps`, doubles `FollowUpDoubles`) runs its fourteen scenarios (outline examples counted) through `Design/DecideDivergence`, `ListDivergenceFollowUps`, `ProposeMicrocksTest` (shared reading `FollowedDivergences`; ports `IDivergenceDecisionJournalGateway`, `ITeamDivergenceSettingsGateway`, `IMicrocksServicesGateway`, the clock is `TimeProvider`) and Proposal's `PreviewContractUpdate` and `OpenContractUpdatePullRequest`, which reuse the correction preview and pull request (`CorrectionPreviews`, `CorrectionPullRequests`) over Contract governance's `Shared/Contract/UpdateContractToTraffic` (domain `TrafficCorrector`, `TrafficCorrectionPlan`). The departures are Test design's open host service `Shared/Design/IContractDepartures`, implemented by `Design/RetrieveContractDeparturesUseCase`. No `PendingScenarios` entry. The journal file, the `divergences` block of `config.yaml`, the Microcks services reader and the `/api/traffic/divergences` routes are not part of these stories.

### Command line (EP-015-S01)

`Foundry.Cli` is the `foundry` Native AOT executable. System.CommandLine reads the command line; `FoundryCli.Run(args, output, errors, variables, workingDirectory)` is the entry point and composition root (`Program.Main` only gives it the process), `CommandModel` declares `foundry`, `foundry audit`, `foundry review` (with `list`, `accept`, `correct`, `reject`, `approve`, `download`, `describe`, `preview`), `traffic`, `divergences`, `workflows`, `correction` and `pr`, `UsageHelp` lays the help out, `Refusals` turns what stopped a run into its message and exit code (`0` valid, `1` the run cannot happen, `2` a finding is an error, `64` a command line it does not accept). `foundry audit` takes `--contract <file|microcks:<API name>:<version>>`, `--sarif`, `--lang|--language`, `--microcks-url`, `--microcks-client-id`, `--microcks-client-secret-file`, `--microcks-token-url` (each defaulting to its `FOUNDRY_MICROCKS_*` variable, the language to `LANG`), reads the contract with `ContractFiles` or the Microcks reader (`RetrieveImportedContractUseCase`) and audits it with the use case of the Audit screen. The commands of the shared Foundry instance (EP-015-S02) call it through `Foundry.Infrastructure/FoundryInstances/FoundryInstance` (`--foundry-url`/`FOUNDRY_URL`, `FOUNDRY_TOKEN`, `--team-space-id`), whose exchanges the tests replay against the instance simulated by Microcks (`Cli/InstanceGoldenTests`, goldens in `tests/Resources/cli/golden/cli/instance`). `foundry generate` (`GenerateCommand`, `GenerationPipeline`, `PipelineReport`, `DeliveryFiles`) runs the pipeline of the web page on a contract file or a Microcks API (`--contract`, `--out files|zip`, `--output-directory`, `--team-space`, `--technique`, `--review-page-url`, the Microcks options): the coverage per operation and the checks are printed, the checked files are written, exit code `0`, or `2` with nothing written when a check failed. Its tests are `Foundry.IntegrationTest/Cli` (golden console, SARIF, help, usage errors) and `Cli/GenerateCommandTests` and `Containers/MicrocksGenerateTests` (the generation on the reference datasets and against Microcks) and `Containers/MicrocksAuditTests` (the `microcks:` source against Microcks, protected or not); `scripts/aot-check.sh` also runs the published binary on the golden contracts, `foundry generate` on the reference Order API 1.0, the help of the instance commands and an unreachable instance.

### Coverage (EP-013-S10, #293 AC-01)

`coverage.feature` is bound in `Foundry.UnitTest/Coverage` and runs its four scenarios through the use cases of Proposal (`CoverageSteps`): the producer's submission (`SubmitProposalUseCase`), `RejectItemUseCase`, then `RetrieveSourceContractUseCase`, `ReportOperationCoverageUseCase` and `ReportScenarioTracesUseCase`. The last two queries and `ScenarioTraces` (the listener that counts the scenarios read and those traced to an example that would leave) are in `Foundry.Application/Proposal` (`ReportScenarioTraces/`, `RetrieveSourceContract/`). The doubles are the ones of the other features (`InMemoryProposalRepository`, `InMemoryDecisionJournal`, `FixedDecisionClock`). No `PendingScenarios` entry.

### Decision journal (EP-013-S03)

`decision-journal.feature` is bound in `Foundry.UnitTest/DecisionJournal` and its four scenarios run through the real use cases of Proposal (`DecisionJournalSteps`: `SubmitProposalUseCase`, `AcceptItemUseCase`, `RejectItemUseCase`, `ApproveProposalUseCase`, `ListDecisionsUseCase`, `DownloadExamplesArchiveUseCase`), with `InMemoryProposalRepository`, `InMemoryDecisionJournal`, `FixedDecisionClock`, the delivery gate of `DeliveryPreview` and the test's own `LineRejectionFilter`. The read side is `Foundry.Application/Proposal/ListDecisions` (`ListDecisionsQuery` with `Of`/`On`, `ListDecisionsUseCase`, `DecisionHistoryViewModel`, `DecisionEntry`): it reads the journal, most recent first, and the delivery of each proposal once approved.

### Automatic merge and automatic acceptance (EP-013-S05, EP-013-S08)

`automatic-acceptance.feature` and `automatic-merge.feature` are bound in `Foundry.UnitTest/AutomaticAcceptance` and `Foundry.UnitTest/AutomaticMerge`; all their scenarios run, none in `PendingScenarios`. The submission is followed by the team's rule (`Proposal/AcceptAutomatically/AcceptAutomaticallyUseCase`, rules read by Team context's `Shared/TeamContext/RetrieveAutomaticAcceptanceUseCase` from an in-memory `config.yaml`); a cancellation goes through `Proposal/CancelAutomaticAcceptance`; the pull request opened is handed to `Proposal/MergeAutomatically/MergeAutomaticallyUseCase` (`Schedule`, `Handle`, `RetryAwaiting`; `MergeEligibility`; the log line goes through `IAutomaticMergeLog`), read back by `Proposal/RetrieveAutomaticMerge`. Shared at the feature root: `ProposalLocks` (one lock per proposal, shared by the merge and the cancellation), `IAutomaticMerges`, `IPullRequestMergesGateway` with `ForgePullRequestStatus`, `MergeReadiness`, `ForgeMergeResult`, `ForgeMergeOutcome`. The forge double is `AutomaticMerge/ScriptedForge`. A step with an optional regex group is bound twice (Reqnroll binds only the groups that matched), and a `[Given]` step used after `When` also carries `[When]`. `ProposalLocksTests` and `TeamContext/AutomaticAcceptanceSettingTests` are the unit tests. The forge adapters and the `/automatic-merge` route are not part of these stories.

### GitHub and Azure DevOps forge adapters (EP-013-S04)

`Foundry.Infrastructure/GitHub` (`GitHubAccess`, the GitHub App: `GitHubAppKey` signs its RS256 token with `System.Security.Cryptography` only, PKCS#1 or PKCS#8 PEM) and `Foundry.Infrastructure/AzureDevOps` (`AzureDevOpsAccess`, a PAT or bearer token file read at each exchange) implement `IRepositoryContractsGateway`, `IRepositoryContractFilesGateway`, `IPullRequestForgeGateway` and `IPullRequestMergesGateway`; `Foundry.Infrastructure/Forges` holds `ForgeRoutes` and `ForgeMergeRoutes` (one gateway per forge) and the HTTP exchange they share (`ForgeHttp`: no redirect, every exchange bounded by the timeout, HTTPS or loopback HTTP only). Answers are read as JSON trees (`JsonTree`), bodies written from `JsonNode`: no reflection. Log lines go to `IForgeLog`. The refusals the adapters throw (`ForgeUnavailable`, `ForgeRulesRefused`, `PullRequestBranchExists`, `PullRequestRefused`, `TeamFolderOutdated`) are in `Foundry.Application/Proposal`. `GitHubAppKeyTests` and `ForgeRoutesTests` are in `Foundry.UnitTest/Forges`; the connector and simulation tests in `Foundry.IntegrationTest/Forges`, against the shared Microcks with the simulations of `tests/Resources/{github,azure-devops}`. No composition root wires these gateways yet.

### Design adapters

`Foundry.Infrastructure` holds the production adapters of Test design that `foundry generate` and the HTTP host need, in idiomatic .NET (the rule and the choices are in `docs/architecture/pitfalls.md`): `OpenApi/OpenApiContractReader` (`IContractReaderGateway`, Microsoft.OpenApi on 3.0 and 3.1, behind `ContractGuard` which refuses every reference that leaves the document and bounds size, depth and aliases with `ContractNotSupportedException`), `OpenApi/OpenApiServerHosts` (`IContractServers`), `ApiExamples/YamlApiExamplesWriter` (`IApiExamplesWriterGateway`, a YamlDotNet node tree, no reflection), `Draws/DigestDrawSource` (`IDrawSource`, SHA-256 in counter mode) and `Plugin/RegisteredAlgorithmDeclarations` (`IAlgorithmDeclarationsGateway`, registered, since Native AOT has no type scan). Tests: `Foundry.UnitTest/DesignAdapters` on the reference and hostile contracts of `tests/Resources/` (`openapi/`, `reference/`), the hostile probes against a socket that counts connections, the examples file validated against Microcks' schema and read back; `AotDependencies` runs them natively (`DesignAdapterChecks`). The Gherkin features run the core on in-memory doubles. `foundry generate` wires them (`Foundry.Cli/GenerationPipeline`).

### Proposal purge (EP-015)

`Foundry.Api/Proposals/ExpiredProposalsPurge` is a hosted service that runs `ForgetExpiredProposalsUseCase` every `foundry.proposals.purge-interval` (env `FOUNDRY_PROPOSALS_PURGE_INTERVAL`, ISO-8601 such as `PT10M`, the default; zero or negative switches it off); `ProposalPurgeComposition` wires it over the registered proposal store and `LoggedProposalRetention` logs what could not be forgotten. Tests: `Foundry.IntegrationTest/ProposalPurge`. `Foundry.Api/Proposals/OpenedPullRequestsFollowUp` runs `FollowOpenedPullRequestsUseCase` the same way every `foundry.proposals.follow-up-interval` (env `FOUNDRY_PROPOSALS_FOLLOW_UP_INTERVAL`, `PT10M` by default, zero or negative switches it off), wired by `PullRequestFollowUpComposition`; `LoggedPullRequestFollowUp` logs a pull request the forge could not tell about. Tests: `Foundry.IntegrationTest/PullRequestFollowUp`.

### API catalogue (EP-001-S01)

`api-catalogue.feature` (`Foundry.UnitTest/Catalogue`, doubles `CatalogueSources`, clock `PassClock`) runs `ProjectCatalogueUseCase` then `ReadCatalogueUseCase` (`Foundry.Application/Catalogue`) over the real `ApiOwnership`. Domain `Foundry.Domain/Catalogue`: the read model `InternalCatalogue` (its `CatalogueEntries`, one `CatalogueEntry` per API name, sorted by name regardless of case) and the domain service `VersionPrecedence` (`VersionPrecedenceTest`). `Foundry.Infrastructure/Catalogue`: `FileCatalogueStore` (`<decisions>/.catalogue/internal.json`, written beside then moved) and `CatalogueProjectionLock` (`FileCatalogueStoreTest`); the import date is Microcks' `metadata.lastUpdate`, else `createdOn` (`MicrocksRestContracts`). `Foundry.Api/Catalogue/CatalogueProjection` runs a pass at start then every `foundry.catalogue.projection-interval` (`PT10M` by default, zero or negative switches it off), wired by `CatalogueComposition`; `GET /api/portal/catalogue` serves it. Tests: `Foundry.IntegrationTest/Catalogue` (the projector) and `Containers/CatalogueApiTest` (walking skeleton, REST only against the real Microcks).
