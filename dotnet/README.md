# Foundry in .NET (migration in progress)

The .NET 10 solution grows here, beside the Java modules, until the switch (epics EP-009 to EP-017).
It keeps the same layers as the Java code: `Foundry.Domain` (no package), `Foundry.Application`,
`Foundry.Infrastructure`, and two Native AOT entry points, `Foundry.Api` and `Foundry.Cli`, which reference Infrastructure only (Skraft V2 clean-architecture-dotnet).

| Goal | Command (from the repository root) |
| --- | --- |
| Build | `dotnet build dotnet/Foundry.slnx -c Release` |
| Test | `dotnet test --solution dotnet/Foundry.slnx -c Release` (global.json at the root selects the test platform) |
| Native AOT gate | `bash scripts/migration/aot-check.sh` |

Production projects are `IsAotCompatible` and every warning is an error, so a dependency that is not
trim or AOT safe fails the build.

## Tests (EP-009-S03)

Two test projects, as Skraft V2 `clean-architecture-testing` prescribes (exactly two per bounded context, never one per layer):

| Project | What it proves | How |
| --- | --- | --- |
| `Foundry.UnitTest` | Use cases through Gherkin; the Roslyn analyzers | Reqnroll (`Reqnroll.xunit.v3`, Microsoft Testing Platform), one folder per feature (`TeamSpace/`: bindings, in-memory fake, `.feature`). The `.feature` files were moved (`git mv`) from the Java tree beside their bindings; the features not ported yet wait in `dotnet/features-to-port/`. `Analyzers/` holds the analyzer tests (`Microsoft.CodeAnalysis.CSharp.Analyzer.Testing`, compiled against the **net10.0** reference assemblies). Analyzer tests stay in this project because the skill forbids a third test project; they need no container and no host. Step classes start from `scripts/migration/steps2reqnroll.py`. |
| `Foundry.IntegrationTest` | Entry points, real infrastructure, architecture | `Api/` (in-process host, `WebApplicationFactory`), `Cli/`, `Containers/` (Testcontainers.NET) and `Architecture/` (NetArchTest, a CI gate). No Gherkin here. Needs a Docker daemon. |

`reqnroll.json` sets `missingOrPendingStepsOutcome` to `Error`: a step without binding, or left pending, fails its scenario.
The two `team-space` scenarios not delivered yet (S2, S3) are the only exceptions, excluded **explicitly and visibly**: `TeamSpace/PendingScenarios.cs` lists their exact names (`pending-scenarios`), a `BeforeScenario` hook reports exactly those as *skipped* with the reason, and `PendingScenariosTest` refuses a name no scenario carries. A scenario leaves the list when its story delivers it. (This narrows the skill's "never exclude a scenario": the list is by exact name, S1 can never be on it, and nothing else can pass undefined.)

### Containers: one per run, not one per class

`SharedInfrastructure` (an xUnit v3 assembly fixture) starts ONE Microcks (`microcks/microcks-uber:1.16.0`, as `SharedMicrocks.java`) and ONE Keycloak (`keycloak/keycloak:26.2.5`, network alias `keycloak` on a shared network so the `microcks` realm's front-end URL `http://keycloak:8080` resolves; it imports `microcks-realm.json` and `foundry-realm.json` as `SharedKeycloak.java` does) per run, and removes both even if one fails to. This deliberately deviates from the skill's one container per test class: the cloud machine crashed with about 20 containers. The Java simulation artefacts are linked from `foundry-app/src/test/resources/`.

### Architecture rules (NetArchTest)

`Foundry.IntegrationTest/Architecture` ports `foundry-app/.../ArchitectureTest.java` and the allow-list of the skill. Assemblies load through the marker interfaces (`IDomainMarker`, `IApplicationMarker`, `IInfrastructureMarker`, `IApiMarker`, `ICliMarker`), never by name. Each rule has a counter-example test (`CounterExampleTests`, fixture types that break it) proving it can fail.

| Rule | Java counterpart |
| --- | --- |
| Project references: Domain none; Application Domain; Infrastructure Application; Api and Cli Infrastructure only (a Roslyn analyzer reference is no dependency) | layer dependencies |
| Domain depends only on itself and `System`, minus `System.IO`, `System.Net`, `System.Data`; no other layer, no `Microsoft.*` | `domainDoesNotDependOnOuterLayersOrQuarkus` |
| Application depends only on itself, Domain and `System` (same minus); no adapter, entry point, `Microsoft.AspNetCore`, `Microsoft.Extensions`, `System.Net.Http`, `System.IO` | `applicationDoesNotDependOnAdaptersOrFrameworks` |
| Infrastructure uses neither Api nor Cli | `infrastructureDoesNotDependOnEntryPoints` |
| Application features use no other feature but `Shared` | (skill) |
| The core uses no `System.Random` nor `RandomNumberGenerator`: randomness goes through a domain interface | `theCoreDrawsOnlyThroughTheDrawSourcePort` |
| The core formats no user-facing text: no `System.Resources`, no `CompositeFormat`, no call to `string.Format` (Cecil scan of the method bodies) | `coreFormatsNoUserFacingText` |
| No abbreviation (the Java list) in a Domain type, field, property or method name | `domainNamesUseNoAbbreviation` |
| Domain classes are sealed | (skill) |
| The command line uses no other entry point (`Foundry.Api`): with the project reference rule, `Foundry.Cli` reaches the core through Infrastructure only | (skill) |

Java rules judged N/A in .NET:

| Java rule | Why N/A |
| --- | --- |
| `serviceLoaderIsUsedOnlyInInfrastructurePlugin` | `ServiceLoader` has no .NET counterpart; plugins would be DI registrations, composed only in `Foundry.Api`/`Foundry.Cli` through Infrastructure. |
| `entryPointsTakeTheirDependenciesThroughTheirConstructor` | There is no `@Inject` field: minimal API endpoints and use cases receive services as parameters or primary-constructor arguments; the compiler offers nothing else for AOT. |
| `domainClassesHoldAtMostTwoInstanceFields` | Already a compile error on the Domain through analyzer FA001 (below), with its own tests, so no second guard. |

### Foundry.Analyzers

Roslyn analyzers (netstandard2.0, targeting the compiler of the SDK) referenced as an analyzer by `Foundry.Domain` only; a
violation is a build error there.

| Id | Rule |
| --- | --- |
| FA001 | At most 2 instance fields per class, record or struct (auto-property backing fields, positional record components and field-like events count; static and constant members do not). |
| FA002 | No `else`. |
| FA003 | One level of indentation per method: a control statement (`if`, loops, `switch`, `try`, `using`, `lock`) holds no other one. A lambda is part of the body that holds it, so a control statement in a lambda inside a loop or an `if` is nested; a local function is a body of its own. |

Run the heavy parts from the repository root, one at a time on a shared machine:
`flock /home/user/wt/heavy.lock dotnet test --project dotnet/tests/Foundry.IntegrationTest -c Release`.

### Contract compatibility (EP-010-S03)

`contract-compatibility.feature` is linked: its nine scenarios run through `PreviewContractCorrectionUseCase` of Proposal (EP-011-S13, bindings `ContractCompatibility/ContractCompatibilitySteps`, shapes `OrderShapes`); S8 opens the pull request of the preview through `OpenContractCorrectionPullRequestUseCase`. `contract-correction.feature` runs its sixteen scenarios likewise (`ContractCorrection/ContractCorrectionSteps`, doubles `CorrectionSources`, forge included, and `DecisionJournal/InMemoryContractChangeJournal`): the preview, the pull request (`Proposal/OpenContractCorrectionPullRequest`: `CorrectionPullRequests`, `ContractChangeTrace`, port `IContractChangeJournalGateway`) and its refusals. Domain `Foundry.Domain/Contract` (`CompatibilityClassifier`, `ChangeIndex`, `FacetKind`, `FactPlace`…), `Foundry.Application/Shared/Contract` (`ClassifyCompatibilityUseCase`, `CorrectContractUseCase`, `IContractShapes`; the refusal is the audit's `ContractNotReadableException`), `Foundry.Infrastructure/ContractCompatibility/YamlContractShapes` (the shape reader, built on the audit's event-based `YamlTree`). The reference datasets are linked from the Java test resources and checked by `ContractCompatibilityReferenceTests` (the verdicts of the Java `ContractCompatibilityReferenceTest`).

### Traffic reception (EP-012-S01)

`traffic-reception.feature` and `reception-without-hindrance.feature` are linked in `Foundry.UnitTest/TrafficReception` and bound from the Java steps (`InMemoryTraffic`, `InMemoryTrafficQueue`, `ObservedSpans`). Thirteen of their seventeen scenarios run; S4, S5, S8 and S9 of `traffic-reception.feature` open traffic candidates through Test design and the proposal, not ported yet, and wait in `PendingScenarios`. Domain `Foundry.Domain/Traffic` (spans, exchanges, credentials of a recording, queue capacity, retention, team token), `Foundry.Application/Traffic` (`IngestTracesUseCase`, `KeepQueuedTracesUseCase`, `ForgetExpiredTrafficUseCase`, `ImportHarFileUseCase`, `SummarizeTrafficReceptionUseCase`, the ports `ITraceReaderGateway`, `IRecordingReaderGateway`, `ITrafficQueue`, `ITrafficTokensGateway`, `IApiHosts`) and its open host service in `Foundry.Application/Shared/Traffic` (`ListObservedExchangesUseCase`, `RetrieveObservationWindowUseCase`, `IExchangeLog`, `ITeamTrafficSettingsGateway`). Payloads are `ReadOnlyMemory<byte>` (no `System.IO` in the core). The Java domain tests are in `Foundry.UnitTest/Traffic`.

### HAR import (EP-012-S02)

`Foundry.Infrastructure/HarImport/HarRecordings` reads a HAR file for `ImportHarFileUseCase` (`IRecordingReaderGateway`) with the Java bounds and refusals (`RecordingTooLarge`, `RecordingNotReadable`, `RecordingFieldRepeated`), token by token over `Utf8JsonReader` (`HarJson`), its URLs read by `System.Uri` and its base64 bodies by `Convert.FromBase64String`. `HarImport/HarRecordingsTests` ports the Java `HarRecordingsTest` on the linked `pastry-session-har` reference files. `har-import.feature` runs through `HarImport/HarImportSteps`, `IApiHosts` composed from Test design's open host service `Shared/Design/ListServedHostsUseCase` (port `IContractServers`, an in-memory double in the tests) as the Java composition root does; S6 and S11 wait in `PendingScenarios` for the traffic candidates and the proposal.

### OTLP adapters (EP-012-S03)

`Foundry.Infrastructure/Traffic`: `OtlpTraces` (the `ITraceReaderGateway`) over `OtlpProtobufTraces` and `OtlpJsonTraces` (same bounds and refusals as Java, see `docs/migration/lessons/`), `InMemoryTrafficQueue`, `InMemoryExchangeLog` (one lock where Java synchronized), `ConfiguredTrafficTokens`. The JSON reader walks `Utf8JsonReader` (UTF-8, a byte order mark skipped); a double attribute is written `double.ToString("R")` by both readers. The OpenTelemetry protos v1.5.0 are vendored in `Foundry.UnitTest/Traffic/Protos` (Apache 2.0, `NOTICE.txt`) and compiled by Grpc.Tools into the `OpenTelemetry.Proto.*` messages that build the test payloads; the production readers never build them. `SystemTrafficClock` has no port: the core takes `TimeProvider` (S01), so the host registers `TimeProvider.System`. `ITeamTrafficSettingsGateway` is implemented by `FileSystemTeamFolder` (see below). The Java adapter tests are in `Foundry.UnitTest/Traffic` (no container), on the linked `pastry-session.otlp.json`.

### OTLP receiver (EP-012-S04)

`Foundry.Api/Traffic` ports the Java receiver of `foundry-app/.../traffic`: `OtlpReceiver`, an `IHostedService` that runs a Kestrel of its own (apart from the web host, as Java's two vert.x servers) with `POST /v1/traces` on `foundry.otlp.http.port` (4318, HTTP/1.1, protobuf or JSON, plain or gzip) and `TraceService/Export` on `foundry.otlp.grpc.port` (4317, HTTP/2 by prior knowledge, HTTP/1.1 answered 415: `Http2PriorKnowledge`). Same statuses, reason phrases, `Retry-After`, gRPC codes, Trailers-Only refusals and `RetryInfo` as Java (`OtlpAnswer`), same bounds (`OtlpLimits`, settings `foundry.otlp.http.*`), slots (`OtlpSlots`), connections (`OtlpConnections`, `ConnectionCount`). gRPC is read by hand, not through Grpc.AspNetCore, which reads the whole message before a service runs (see `docs/migration/lessons/m3-traffic.md`). `TrafficComposition` is the receiver's part of `TrafficWiring`: tokens file (`foundry.traffic.tokens-path`), queue (`foundry.traffic.queue-spans`, 4 096, below 1 stops the start), exchange log bounds, `TimeProvider.System`, keeping each queued export, forgetting expired traffic every ten minutes. Settings are read under their Java name (`foundry:otlp:http:port`) or the environment variable MicroProfile maps it to (`FOUNDRY_OTLP_HTTP_PORT`), so the chart is unchanged. Each team's traffic settings come from its `.foundry/config.yaml` under `foundry.team-spaces.directory` (default `team-spaces`), read by `FileSystemTeamFolder`. The traffic routes (`/api/traffic/...`) are M5.

Tests (`Foundry.IntegrationTest/Traffic`, one shared host, collection `otlp-receiver`, run one after the other): the Java `TrafficReceptionApiIT`, `TrafficEncodingsApiIT`, `TrafficQueueFullIT`, `ReceptionInnocuityIT` (OpenTelemetry .NET SDK exporting in gRPC), `TrafficReceptionWalkingSkeletonIT`, `CollectorExportIT`, `OtlpAnswerTest`, `ConnectionCountTest`, `TrafficQueueStartupTest`; what Java reads through `/api/traffic` is read from the exchange log, and the host reads Java's test team folders (`foundry-app/src/test/resources/team-spaces`, linked: payments-team's `response_body` alias, paused-team switched off) through `FileSystemTeamFolder`, as Java's `%test` profile does. The latency guards (`TrafficQueueFullTest`, `ReceptionInnocuityTest`) carry the trait `Category=Timing`. `CollectorExportTest` starts one `otel/opentelemetry-collector:0.115.0` that reaches the host through Docker's host gateway (`host.testcontainers.internal`), no other container. The OTLP protos are linked from `Foundry.UnitTest/Traffic/Protos`; production builds no OTLP message.

### Team folder file adapter (EP-012-S05)

`Foundry.Infrastructure/TeamContext/FileSystemTeamFolder` ports Java's `FileSystemTeamFolder` for `ITeamTrafficSettingsGateway`: `<directory>/<team space>/.foundry/config.yaml`, read only when it is a regular file whose real path stays in its team space's folder (`TeamFiles`: every link of the path resolved with `FileInfo.LinkTarget`, a file with content, so a named pipe, a device or a link to another team's file reads as absent), `traffic.bodyAliases`, `traffic.retentionDays` (a whole number from 1 to 30, else 7) and `traffic.enabled: false`. The YAML is read by `TeamYaml` over YamlDotNet's parser into its representation model (no reflection serializer): strict UTF-8, first document only, YAML 1.2 core schema scalars, aliases resolved, last value of a key written twice, at most 1 Mi characters and 64 nested collections. The other ports Java's class implements (`TeamFolder`, `TeamRepositories`, `TeamFolderFiles`, `TeamContractSources`, `TeamDivergenceSettings`, `TeamAiChoices`) come with the team context (M4) on the same helpers. Tests: `Foundry.UnitTest/TeamContext/FileSystemTeamFolderTest` (Java's traffic and isolation tests) and `TeamYamlTest`.

### Field divergences and their follow-up (EP-012)

`field-divergences.feature` (`Foundry.UnitTest/FieldDivergences`, doubles `DivergenceTraffic`, `OrderContracts`) runs its nine scenarios through `Design/ListFieldDivergences/ListFieldDivergencesUseCase` (`FieldDivergenceListViewModel`), which reads the calls of each contract through `TrafficCalls` and compares them with the domain's `ComparedCalls` (`OperationComparison`, `CallComparison` over the existing traffic table of `diff.classifier v1`). `divergence-follow-up.feature` (`Foundry.UnitTest/DivergenceFollowUps`, doubles `FollowUpDoubles`) runs its fourteen scenarios (outline examples counted) through `Design/DecideDivergence`, `ListDivergenceFollowUps`, `ProposeMicrocksTest` (shared reading `FollowedDivergences`; ports `IDivergenceDecisionJournalGateway`, `ITeamDivergenceSettingsGateway`, `IMicrocksServicesGateway`, the clock is `TimeProvider`) and Proposal's `PreviewContractUpdate` and `OpenContractUpdatePullRequest`, which reuse the correction preview and pull request (`CorrectionPreviews`, `CorrectionPullRequests`) over Contract governance's `Shared/Contract/UpdateContractToTraffic` (domain `TrafficCorrector`, `TrafficCorrectionPlan`). The departures are Test design's open host service `Shared/Design/IContractDepartures`, implemented by `Design/RetrieveContractDeparturesUseCase`. No `PendingScenarios` entry. The journal file, the `divergences` block of `config.yaml`, the Microcks services reader and the `/api/traffic/divergences` routes are not part of these stories.

### Command line (EP-015-S01)

`Foundry.Cli` is the `foundry` Native AOT executable. System.CommandLine 2.0.15 reads the command line; `FoundryCli.Run(args, output, errors, variables, workingDirectory)` is the entry point and composition root (`Program.Main` only gives it the process), `CommandModel` declares `foundry`, `foundry audit`, `foundry review` (with `list`, `accept`, `correct`, `reject`, `approve`, `download`, `describe`, `preview`), `traffic`, `divergences`, `workflows`, `correction` and `pr`, `UsageHelp` lays the help out as picocli does, `Refusals` turns what stopped a run into its message and exit code (`0` valid, `1` the run cannot happen, `2` a finding is an error, `64` a command line it does not accept). `foundry audit` takes `--contract <file|microcks:<API name>:<version>>`, `--sarif`, `--lang|--language`, `--microcks-url`, `--microcks-client-id`, `--microcks-client-secret-file`, `--microcks-token-url` (each defaulting to its `FOUNDRY_MICROCKS_*` variable, the language to `LANG`), reads the contract with `ContractFiles` or the Microcks reader (`RetrieveImportedContractUseCase`) and audits it with the use case of the Audit screen. The commands of the shared Foundry instance (EP-015-S02) call it through `Foundry.Infrastructure/FoundryInstances/FoundryInstance` (`--foundry-url`/`FOUNDRY_URL`, `FOUNDRY_TOKEN`, `--team-space-id`), whose exchanges the tests replay against the instance simulated by Microcks (`Cli/InstanceGoldenTests`, goldens in `docs/migration/golden/cli/instance`). `generate` arrives with its story. Its tests are `Foundry.IntegrationTest/Cli` (golden console, SARIF, help, usage errors) and `Containers/MicrocksAuditTests` (the `microcks:` source against Microcks, protected or not); `scripts/migration/aot-check.sh` also runs the published binary on the golden contracts, the help of the instance commands and an unreachable instance.

### Coverage (EP-013-S10, #293 AC-01)

`coverage.feature` is linked in `Foundry.UnitTest/Coverage` and runs its four scenarios through the use cases of Proposal as the Java steps chain them (`CoverageSteps`): the producer's submission (`SubmitProposalUseCase`), `RejectItemUseCase`, then `RetrieveSourceContractUseCase`, `ReportOperationCoverageUseCase` and `ReportScenarioTracesUseCase`. The last two queries and `ScenarioTraces` (the listener that counts the scenarios read and those traced to an example that would leave) are ported in `Foundry.Application/Proposal` (`ReportScenarioTraces/`, `RetrieveSourceContract/`). The doubles are the ones of the other features (`InMemoryProposalRepository`, `InMemoryDecisionJournal`, `FixedDecisionClock`). No `PendingScenarios` entry.

### Decision journal (EP-013-S03)

`decision-journal.feature` is linked in `Foundry.UnitTest/DecisionJournal` and its four scenarios run through the real use cases of Proposal (`DecisionJournalSteps`: `SubmitProposalUseCase`, `AcceptItemUseCase`, `RejectItemUseCase`, `ApproveProposalUseCase`, `ListDecisionsUseCase`, `DownloadExamplesArchiveUseCase`), with `InMemoryProposalRepository`, `InMemoryDecisionJournal`, `FixedDecisionClock`, the delivery gate of `DeliveryPreview` and the test's own `LineRejectionFilter`. The read side is `Foundry.Application/Proposal/ListDecisions` (`ListDecisionsQuery` with `Of`/`On`, `ListDecisionsUseCase`, `DecisionHistoryViewModel`, `DecisionEntry`): it reads the journal, most recent first, and the delivery of each proposal once approved. The Java `ListDecisionsHandler` has no unit test of its own and `AbsentProposalTest` does not list it (the journal read refuses nothing), so no other test is ported. The order, most recent first, is read in Java only by `ReviewDecisionsSteps` (review-decisions.feature): it is covered when that feature is linked.

### Automatic merge and automatic acceptance (EP-013-S05, EP-013-S08)

`automatic-acceptance.feature` and `automatic-merge.feature` are linked in `Foundry.UnitTest/AutomaticAcceptance` and `Foundry.UnitTest/AutomaticMerge`; all their scenarios run, none in `PendingScenarios`. The submission is followed by the team's rule (`Proposal/AcceptAutomatically/AcceptAutomaticallyUseCase`, rules read by Team context's `Shared/TeamContext/RetrieveAutomaticAcceptanceUseCase` from an in-memory `config.yaml`); a cancellation goes through `Proposal/CancelAutomaticAcceptance`; the pull request opened is handed to `Proposal/MergeAutomatically/MergeAutomaticallyUseCase` (`Schedule`, `Handle`, `RetryAwaiting`; `MergeEligibility`; the Java log line is the port `IAutomaticMergeLog`), read back by `Proposal/RetrieveAutomaticMerge`. Shared at the feature root: `ProposalLocks` (one lock per proposal, shared by the merge and the cancellation), `IAutomaticMerges`, `IPullRequestMergesGateway` with `ForgePullRequestStatus`, `MergeReadiness`, `ForgeMergeResult`, `ForgeMergeOutcome`. The forge double is `AutomaticMerge/ScriptedForge`. A Java step with an optional regex group is bound twice (Reqnroll binds only the groups that matched), and a Java `@Given` used after `When` also carries `[When]`. `ProposalLocksTests` and `TeamContext/AutomaticAcceptanceSettingTests` port the Java unit tests. The forge adapters and the `/automatic-merge` route are not part of these stories.

### GitHub and Azure DevOps forge adapters (EP-013-S04)

`Foundry.Infrastructure/GitHub` (`GitHubAccess`, the GitHub App: `GitHubAppKey` signs its RS256 token with `System.Security.Cryptography` only, PKCS#1 or PKCS#8 PEM) and `Foundry.Infrastructure/AzureDevOps` (`AzureDevOpsAccess`, a PAT or bearer token file read at each exchange) port the Java adapters 1:1 behind `IRepositoryContractsGateway`, `IRepositoryContractFilesGateway`, `IPullRequestForgeGateway` and `IPullRequestMergesGateway`; `Foundry.Infrastructure/Forges` holds `ForgeRoutes` and `ForgeMergeRoutes` (one gateway per forge) and the HTTP exchange they share (`ForgeHttp`: no redirect, every exchange bounded by the timeout, HTTPS or loopback HTTP only). Answers are read as Jackson trees (`JsonTree`), bodies written from `JsonNode`: no reflection. The Java `System.Logger` lines go to `IForgeLog`. The refusals the adapters throw (`ForgeUnavailable`, `ForgeRulesRefused`, `PullRequestBranchExists`, `PullRequestRefused`, `TeamFolderOutdated`) are in `Foundry.Application/Proposal`. `GitHubAppKeyTest` and `ForgeRoutesTest` are ported in `Foundry.UnitTest/Forges`; `GitHubConnectorIT`, `AzureDevOpsConnectorIT` and `AzureDevOpsSimulationIT` in `Foundry.IntegrationTest/Forges`, against the shared Microcks with the simulations linked from `foundry-app/src/test/resources/{github,azure-devops}`. No composition root wires these gateways yet.

### Design adapters (EP-015 prerequisite)

`Foundry.Infrastructure` holds the production adapters of Test design that `foundry generate` and the HTTP host need, in idiomatic .NET (the rule and the choices are in `docs/migration/lessons/m6-adapters.md`): `OpenApi/OpenApiContractReader` (`IContractReaderGateway`, Microsoft.OpenApi on 3.0 and 3.1, behind `ContractGuard` which refuses every reference that leaves the document and bounds size, depth and aliases with `ContractNotSupportedException`), `OpenApi/OpenApiServerHosts` (`IContractServers`), `ApiExamples/YamlApiExamplesWriter` (`IApiExamplesWriterGateway`, a YamlDotNet node tree, no reflection), `Draws/DigestDrawSource` (`IDrawSource`, SHA-256 in counter mode) and `Plugin/RegisteredAlgorithmDeclarations` (`IAlgorithmDeclarationsGateway`, registered in place of `ServiceLoader`). Tests: `Foundry.UnitTest/DesignAdapters` on the Java reference and hostile contracts (linked, never copied: `openapi/`, `reference/`), the hostile probes against a socket that counts connections, the examples file validated against Microcks' schema and read back; `AotDependencies` runs them natively (`DesignAdapterChecks`). The gates also stay green for the Gherkin features, which still run the core on in-memory doubles. No composition root wires them yet (`generate` arrives with its story).
