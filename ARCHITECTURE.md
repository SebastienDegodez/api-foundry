# Architecture

Microcks Foundry follows Clean Architecture and Domain-Driven Design. The domain and use cases form a Java-only core; adapters and entry points depend inward, never the other way around.

This document describes the **current state only**: what exists in the code and what the build enforces.

| Need | Read |
| --- | --- |
| Bounded contexts, their relationships and tactical design | [docs/architecture/context-map.md](docs/architecture/context-map.md) |
| Decisions (ADRs), once the first one exists | `docs/adr/decisions-index.md` |
| Target domain model (proposal, not built) | [docs/design/domain-model.md](docs/design/domain-model.md) |
| Product requirements | [docs/PRD.md](docs/PRD.md) |

## Modules

| Module | Responsibility | Allowed dependencies |
| --- | --- | --- |
| `foundry-domain` | Domain model, rules, and algorithms | Java platform only; `foundry-plugin-api` once it exists |
| `foundry-application` | Use cases and ports | `foundry-domain` |
| `foundry-infrastructure` | Adapters for external systems and persistence | `foundry-application`, `foundry-domain` |
| `foundry-app` | Quarkus entry point and composition root | `foundry-application`, `foundry-infrastructure` |
| `foundry-cli` | CLI entry point and composition root | `foundry-application`, `foundry-infrastructure` |
| `foundry-plugin-api` (planned) | Public extension contract for enterprise algorithms (§8) | Java platform only |

```mermaid
flowchart LR
  app[foundry-app<br/>Quarkus] --> application[foundry-application<br/>use cases and ports]
  cli[foundry-cli<br/>CLI] --> application
  app --> infrastructure[foundry-infrastructure<br/>adapters]
  cli --> infrastructure
  infrastructure --> application
  application --> domain[foundry-domain<br/>Java-only core]
  infrastructure --> domain
  domain -.planned.-> pluginapi[foundry-plugin-api<br/>Java-only SPI]
  infrastructure -.planned.-> pluginapi
```

The `foundry-app` and `foundry-cli` modules are composition roots. `foundry-cli` (story #31, E1.6) is plain Java: its
command `foundry generate` parses its options with picocli and wires the same use cases as `foundry-app` with
constructors, without Quarkus or CDI ([pipeline generation](docs/domain/event-model/pipeline-generation/README.md)). Its
contract source is a file path or `microcks:<API name>:<version>`; each source is one `ContractSource` of the CLI, so a
new scheme is one more class. Its exit code reflects only the validity of the artefacts: `0` valid (flags included),
`2` a check of E1.10 failed, `64` a usage error, `1` a generation that cannot run. `mvn package` builds
`foundry-cli/target/foundry-cli.jar`, runnable with `java -jar` next to its `lib/` folder. Its commands
`foundry review list | accept | correct | reject | approve | download | describe | preview` (E5.1, E5.4) take every
action of the Review screen and of the delivery preview on a proposal of the shared Foundry instance: proposals live in
that instance, so the CLI calls its HTTP resources (`--foundry-url` or `FOUNDRY_URL`, the person's bearer token in
`FOUNDRY_TOKEN`, sent over HTTPS only), which run the same commands as the Review screen; `--item` is the item's number
in the proposal, as `foundry review list` and the Review screen show it; `foundry review list` also prints each item's confidence score, marked when it is below the team's threshold ([confidence score](docs/domain/event-model/confidence-score/README.md)). The HTTP client of that instance,
`FoundryInstance`, is an adapter of `foundry-infrastructure` (`infrastructure.foundry`); the CLI only translates options
into its calls. Its command `foundry audit --contract <source> [--sarif <file>]` (story #25, E1.9, E1.19) audits a contract with
the same ruleset as the Audit screen, prints each finding and writes its SARIF 2.1.0 report; it exits `2` when a finding
is an error, `0` otherwise.

`foundry-infrastructure` reads OpenAPI 3.x contracts with swagger-parser, outlines them for the contract audit with SnakeYAML's node tree (which keeps each node's line) and writes the audit's SARIF 2.1.0 report with Jackson (story #25), checks APIExamples files against the `v1alpha1` JSON schema of Microcks and Arazzo files against the Arazzo JSON schema of the OpenAPI Initiative with networknt json-schema-validator before any delivery (story #21, story #50), Gherkin feature files with `io.cucumber:gherkin` (main scope there only; the core never sees a Cucumber type) and writes YAML with Jackson; `foundry-app` serves
the HTTP resources (Quarkus REST) and the web component `<microcks-foundry>` (E5.6), and wires the use cases to the
adapters with CDI producers. The web component is written in Svelte 5 under `foundry-app/src/main/webui` and compiled by
Vite into one ES module, `META-INF/resources/component/microcks-foundry.js`, whose styles live in the element's shadow
root so that a host page (Microcks) keeps its own; `index.html` hosts it standalone; there, a team space without `.foundry/config.yaml` opens on its first launch (E5.6) and a space set up without Microcks shows the banner « Working without Microcks ». Foundry's Microcks extension, `component/microcks-extension.js`, adds the « Foundry » entry to Microcks'
navigation and mounts the element there. Inside Microcks (`host="microcks"`) it opens on the
overview, downloads with the session (fetch and Blob), sends the person's Microcks access token (`window.keycloak`, or the token function a host sets as its
`session` property) as a bearer token, and follows the host's theme through the `--foundry-*` custom properties of
`theme/foundry-theme.css`, which it adopts into the host document (Paper by default, Deep Ink under Microcks v2's
`<html data-theme="dark">` or Microcks 1.x's `body.dark`), and speaks the host page's `<html lang>`; it then offers no language or colour choice.
Standalone, the element offers both, remembered in the browser (`foundry.language`, `foundry.theme`), the colours
following the system until the person chooses. Foundry serves `/component/*` without
authentication (static code, no data) accepts only tokens whose audience names it (`FOUNDRY_OIDC_AUDIENCE`, default `microcks-foundry`), and answers the
cross-origin calls of the exact origins in `FOUNDRY_HOST_ORIGINS`
([Foundry inside Microcks](docs/domain/event-model/microcks-integration/README.md#host-contract)). Maven builds it with
frontend-maven-plugin and its own Node, and runs its Vitest tests in the `test` phase. The `design` and `proposal` contexts exist in code since story #23, the
`teamcontext` context since story #32, the `contract` context (Contract governance: the contract audit) since story #25, the `traffic` context (Traffic observation: OTLP reception) since story #34. `foundry-app` authenticates callers with OIDC (Quarkus OIDC) and resolves each
request's team space from the token's `groups` claim
([context-map.md](docs/architecture/context-map.md#team-spaces-and-identity)); `foundry-infrastructure` reads each team
space's `.foundry/` folder under the directory set by `foundry.team-spaces.directory`, read only: a dictionary or the
confidence threshold edited on the Context screen leaves as a pull request a person opens, never as a write to that
folder (E5.3).
`foundry-app` also runs Foundry's **OTLP receiver** (stories #34 and #86, E2.1, E2.5, E2.7, `app.traffic.OtlpReceiver`): two
Vert.x servers of its own, apart from the web page and its OIDC sign-in. On `foundry.otlp.http.port` (4318), HTTP/1.1
only, it answers `POST /v1/traces` in the protobuf or the JSON encoding of OTLP, plain or gzip, as a standard
Collector's `otlphttp` exporter sends it; on `foundry.otlp.grpc.port` (4317), HTTP/2 without TLS, the gRPC method
`TraceService/Export` as its `otlp` exporter calls it, framed by hand (`OtlpGrpc`) rather than through a gRPC stack, so
that the same bounds apply before a byte of the message is read. The header `x-foundry-token` designates the team
space. Its input is untrusted, the same bounds for both servers, which share them: before a byte of the body is
read it requires a declared `Content-Length`, or a gRPC message length, (411) within `max-request-size` (4 MiB, 413
or `RESOURCE_EXHAUSTED`), the media type and encoding (415) and a token an administrator issued (401); then each export
takes one of `concurrent-exports` slots and reserves its request and inflation bytes against `in-flight-budget`, one
team space holding at most half of each (429 with `Retry-After`, or `UNAVAILABLE` with a `RetryInfo`, beyond). The
body is read into one array within `read-timeout-seconds` (408, its slot freed), then inflated (at most 32 times its
size, 8 MiB) and parsed as a stream off the event loop, its spans queued in a bounded queue of
`foundry.traffic.queue-spans` (4 096 by default, `FOUNDRY_TRAFFIC_QUEUE_SPANS` or the chart's `traffic.queueSpans`;
one team space at most half, 2 048; 429 when full) and kept off the event loop once answered, its slot held until
then; a team space whose `.foundry/config.yaml` sets `traffic.enabled: false` is refused 503 with a delay past a
Collector's retries. Connections are capped in all (`max-connections`) and per remote address
(`max-connections-per-address`), both ports together, and one that does not deliver a request's headers within
`read-timeout-seconds` of opening, or of its last answer, is closed. It never answers 500 on what a sender sent. `foundry-infrastructure` generates the OTLP messages from the vendored `.proto` files of OTLP v1.5.0
(`src/main/proto`, Apache 2.0) with protobuf-maven-plugin and the protobuf-java of the Quarkus platform; no protobuf
type leaves its `infrastructure.otlp` adapter ([traffic.md](docs/architecture/traffic.md)).
User-facing text lives in one message file per language (French, English) of `foundry-app`; the web page reads its
labels from them in the language its user chose, and a pull request description is written in its team space's
language, the `prLanguage` key of its `.foundry/config.yaml` (story #30).

The design-technique algorithms (`boundary.values`, `equivalence.partitions`) implement the internal domain interface
`DesignAlgorithm` and are declared explicitly in `foundry-domain`'s `META-INF/services`; `foundry-app` loads them at start-up
and refuses to start on a duplicate identifier and version (§8). `state.transitions` designs states rather than the values of a field: the technique
`state-transitions` cites it and runs in the domain without a declaration ([resource lifecycle](docs/domain/event-model/resource-lifecycle/README.md)).

Packages follow `io.github.qa.foundry.<layer>.<context>`: layer first, then bounded context. Bounded contexts are packages inside the layer modules, not separate Maven modules. The bounded contexts are decided in [docs/architecture/context-map.md](docs/architecture/context-map.md), with one tactical design per context in `docs/architecture/<context>.md`; their packages appear in the code as stories implement them.

## Enforced boundaries

ArchUnit tests in `foundry-app` verify that:

- the domain does not depend on application, infrastructure, either entry point, or Quarkus;
- application code does not depend on infrastructure, either entry point, or Quarkus;
- infrastructure does not depend on either entry point;
- the domain and application do not format user-facing text (no `ResourceBundle` or `MessageFormat`): they return a reason and its parameters;
- `java.util.ServiceLoader` is used only in `infrastructure.plugin`, where the algorithm catalogue is discovered (story #12).

The test imports the domain, application, and infrastructure packages only; `foundry-app` has no dependency on `foundry-cli`, so CLI classes are not checked yet.

The rules run as part of `mvn verify` and are included in GitHub Actions pull request checks. The rules planned for the domain model are listed in [docs/design/domain-model.md](docs/design/domain-model.md#planned-architecture-rules); they are not enforced until they are added to `ArchitectureTest`.

## Test organization

Tests stay in their Maven modules under `src/test/java`; resources stay under `src/test/resources`.
Surefire runs unit tests named `*Test`, and Failsafe runs integration tests named `*IT` during `mvn verify`.
Unit tests cover domain and application behavior. Integration tests exercise adapters and the API composition,
including the domain and application they compose.

Executable Gherkin belongs to `foundry-application/src/test/resources/feature/<name>/`.
Its Java bindings belong to `foundry-application/src/test/java/io/github/qa/foundry/application/feature/<name>/`.
The Cucumber runner reads the whole `feature` resource folder and binding package. Cucumber and JUnit are test-scoped
dependencies, not dependencies of the Java-only production core.

PIT runs from `foundry-application`, mutating domain and application classes with tests from both modules.
It reuses unchanged results through a local history file. The mutation script invalidates that history when test
resources or core Maven configuration change, since PIT does not hash Gherkin resources itself.
Adapter and API mutations are not part of this core mutation gate.

The first product behaviour (story #23, nominal examples) replaced the initial `diagnostic` probes; an empty mutation
run must fail.

## Deployment

Kubernetes first (PRD §11 Déploiement, NFR-005), since story #8:

- **Images.** `foundry-app/src/main/docker/` holds the native image (`Dockerfile.native-micro`, published by the release
  workflow) and the JVM image (`Dockerfile.jvm`, built from the Quarkus `fast-jar`). Both run as a non-root user on
  port 8080.
- **Chart.** `foundry-app/src/main/helm/foundry/` is the Helm chart of Foundry, next to the module that builds the image.
  It deploys a stateless `Deployment` (replicas and bounded CPU and memory set in its values), a `Service` with the HTTP
  port and the OTLP reception ports 4317 (gRPC) and 4318 (HTTP), and an `Ingress` for the web page. The capture sidecar
  (PRD N09) will have its own chart.
- **Secrets.** The chart never creates a `Secret` and its values hold no secret value: they name an existing `Secret`
  and its key. The pod mounts that key as a read-only file and Foundry receives only the file path
  (`foundry.github-app.private-key-path`, `foundry.azure-devops.token-path`, `foundry.oidc.client-secret-path`,
  `foundry.microcks.client-secret-path`); the values schema refuses any other key under `githubApp`, `azureDevOps`, `oidc`
  and `microcks`. `foundry-app` turns the OIDC client secret file into `quarkus.oidc.credentials.secret`
  (`app.security.OidcClientSecretFile`, a SmallRye `ConfigSourceFactory`).
- **Authentication (story #32).** `oidc.authServerUrl` is required: Foundry does not start without its OIDC provider,
  so the chart refuses to render without it. Every path but the probes needs an identity: an anonymous browser is sent
  to the provider's sign-in, an API call carries a bearer token whose `groups` claim lists the caller's team spaces.
  Behind the ingress, Foundry trusts the `X-Forwarded-*` headers so the sign-in redirect keeps the browser's scheme.
- **Team spaces.** `teamSpaces.volume` is the pod volume source mounted read-only as `foundry.team-spaces.directory`
  (for instance a `PersistentVolumeClaim`); empty, an `emptyDir` leaves every team space without settings nor
  dictionaries.
- **Decision journal (story #59).** Each team space's decisions are appended to `<team space>/decisions.jsonl` under
  `foundry.decisions.directory`, the only directory Foundry writes, under a file lock. The chart mounts
  `decisions.volume` there, writable and shared by every replica (a ReadWriteMany `PersistentVolumeClaim` whose file
  system honours locks); with more than one replica the chart refuses to render without it. The team memory (E4.2) keeps
  the values each team space learned while reviewing in `<team space>/memory.jsonl` (and its discards, never cut, in
  `memory-discards.jsonl`) of the same directory, the same way;
  they reach the team's repository only as a pull request onto `.foundry/memory/` a person opens. With one replica and no
  volume, an `emptyDir` keeps the journal only for the life of the pod.
- **Probes.** `foundry-app` exposes SmallRye Health. Liveness (`/q/health/live`) and readiness (`/q/health/ready`)
  depend on Foundry alone: readiness checks only that a configured GitHub App key file is readable. Microcks
  reachability (`foundry.microcks.url`, `GET /api/health`, short timeout) is a wellness check (`/q/health/well`): it
  reports Microcks unreachable without ever taking Foundry out of service (PRD §11 Innocuité, NFR-003). Foundry never
  registers anything in Microcks, so Microcks starts without Foundry.
- **Microcks contracts (E1.1).** Foundry reads the APIs Microcks already imported through its REST API, with `GET`
  requests only (`/api/services`, `/api/resources/…`, and `/api/jobs` for the repository each API is imported from:
  the API ownership rule gives an API to the team bound to that repository, §11 Isolation), as a read-only service
  account: `microcks.clientId` (`foundry-reader` by default), whose secret is the
  key `microcks.clientSecretKey` of the existing Secret `microcks.existingSecret`. When Keycloak protects Microcks,
  Foundry takes a client-credentials token at `microcks.tokenUrl`, set explicitly and never learned from Microcks
  (HTTPS whenever a secret is set). A
  Microcks that does not answer is reported as « Microcks indisponible » on the page; every other contract source stays
  usable.
- **GitHub repositories (E1.1, E1.5).** Foundry acts on GitHub as one GitHub App, `githubApp.appId`, signing with the
  private key of the existing Secret `githubApp.existingSecret` (the chart refuses an App ID without it). It talks to the
  explicit API URL `githubApp.apiUrl` (`https://api.github.com`, or a GitHub Enterprise Server's `…/api/v3`), HTTPS only
  since it carries the App's tokens, each exchange bounded by `foundry.github.timeout`. A team space reaches only the
  repositories its `.foundry/config.yaml` allows (`repositories: {github: [owner/name]}`), deny by default, checked in
  the application before GitHub is asked (§11 Isolation). Per request, Foundry reads the installation's permissions,
  then takes a short-lived installation token limited to the one repository and to what the request needs:
  `contents:read` to read a contract; `contents:write` and `pull_requests:write`, checked first, to open a pull request
  (one branch `foundry/<file-name stem>-<proposal>`, one commit of every file through the Git Data API, the pull
  request; the branch is deleted when GitHub does not open the pull request). A missing App key file, a bad key or a
  plain HTTP URL stops the start; a GitHub that does not answer is reported as « GitHub indisponible » and the ZIP
  stays available.
- **Azure DevOps repositories (E1.1, E1.5).** Foundry acts on Azure DevOps as one identity: a personal access token, or
  a service principal's or managed identity's bearer token (`azureDevOps.tokenKind`: `pat` or `bearer`), the key
  `azureDevOps.tokenKey` of the existing Secret `azureDevOps.existingSecret`, mounted as a file and read again at each
  exchange, so a rotated token is taken without a restart. It talks to the explicit URL `azureDevOps.apiUrl`
  (`https://dev.azure.com`, or an Azure DevOps Server's `https://server/tfs`), HTTPS only, each exchange bounded by
  `foundry.azure-devops.timeout`. A repository is `organization/project/repository`; a team space reaches only those its
  `.foundry/config.yaml` allows (`repositories: {azure-devops: [organization/project/repository]}`), deny by default,
  checked before Azure DevOps is asked. The token needs « Code (Read) » to read a contract and « Code (Read & Write) »
  to open a pull request; before any write Foundry has Azure DevOps evaluate its rights « Create branch » and
  « Contribute to pull requests » on the repository and refuses, naming « Code (Read & Write) », when one is missing
  (a token that may not ask leaves it to the writes, refused alike), and a token refused or expired (401, 403, the
  sign-in page 203) is named the same way. The branch `foundry/<file-name stem>-<proposal>` is created at the base
  commit only where none exists (never a forced reference), one push moves it to its one commit, then the pull request;
  the branch Foundry created is deleted when the push or the pull request is refused, and a deletion Azure DevOps refuses
  is logged without the token. A
  description over Azure DevOps' 4,000 characters is refused before anything is written. A missing or empty token file,
  an unknown token kind or a plain HTTP URL stops the start; an Azure DevOps that does not answer is reported as
  « Azure DevOps indisponible ». The composition root routes each repository to the adapter of its forge
  (`infrastructure.forge.ForgeRoutes`). An administrator binds Azure DevOps organizations, projects or repositories to
  team spaces with `teamSpaces.azureDevOpsBindings` (`foundry.azure-devops.team-bindings`), as GitHub ones with
  `teamSpaces.githubBindings`: an API whose Microcks importer reads a bound Azure DevOps repository (`dev.azure.com`,
  `organization.visualstudio.com` or the Azure DevOps Server of `azureDevOps.apiUrl`) belongs to that team, its names
  compared regardless of case; an importer of any other host (GitLab, a plain HTTP server) leaves its API common.
- **AI engines (E4.4, E4.5).** AI is off by default and only fills a gap: a value no deterministic rank of PRD §9
  gives ([AI gap filling](docs/domain/event-model/ai-gap-filling/README.md)). An instance enables GitHub Copilot CLI by
  naming its executable and model (`foundry.ai.copilot-cli.command`, `foundry.ai.copilot-cli.model`,
  `FOUNDRY_AI_COPILOT_CLI_COMMAND`, `FOUNDRY_AI_COPILOT_CLI_MODEL`); its token is the environment's
  `COPILOT_GITHUB_TOKEN`, never a value of the repository nor of a log. A team space uses it when its
  `.foundry/config.yaml` names it (`ai: copilot-cli`). The adapter `infrastructure.ai.CopilotCliEngine`, behind the one
  gateway `AiEngine`, runs it as a subprocess from an argument list (never a shell), its shell and write tools denied
  and its built-in MCP servers disabled, in an empty folder, standard input closed, with only `PATH`, `HOME`, its
  token, host and proxy variables in its environment, at most `foundry.ai.copilot-cli.concurrent-runs` (2) at once,
  its output bounded to 64 KiB and its run to `foundry.ai.copilot-cli.timeout` (60 s), the process and those it
  started killed beyond; it sends the gaps' operation, path, name and schema, never a value. Its answers are untrusted: each is checked
  against the field's schema, else the field stays a gap. The examples holding an AI value are written apart, in
  `examples/<api>-<version>.ai-examples.yaml` headed `# Generated by AI, review needed`. The CLI enables no engine.
  Providers are configured only by the instance's settings, never by a team space
  ([AI provider administration](docs/domain/event-model/ai-provider-administration/README.md)): each names the team
  spaces it serves, `*` (every one) or a comma-separated list (`foundry.ai.copilot-cli.spaces`, default `*`;
  `foundry.ai.openai.spaces`, default none: deny by default, the administrator names the spaces or writes `*`); a team space is offered only those, and one naming another provider gets no AI. Copilot
  CLI receives its token from `COPILOT_GITHUB_TOKEN` or `GH_TOKEN` only: `GITHUB_TOKEN`, often a repository token of a
  pipeline with other rights, is deliberately never passed to it, so an instance sets `COPILOT_GITHUB_TOKEN`. An OpenAI-compatible endpoint is enabled by its base URL,
  model and key file (`foundry.ai.openai.url`, `.model`, `.key-path`; `FOUNDRY_AI_OPENAI_URL`,
  `FOUNDRY_AI_OPENAI_MODEL`, `FOUNDRY_AI_OPENAI_KEY_PATH`, the key a file mounted from an existing Secret, read again at
  each call): the adapter `infrastructure.ai.OpenAiCompatibleEngine` posts one chat completion per question with the
  JDK HTTP client, following no redirect, HTTPS whenever a key is set (plain HTTP on the loopback interface only), at
  most `foundry.ai.openai.concurrent-calls` (4) at once, each bounded by `foundry.ai.openai.timeout` (30 s) and 64 KiB;
  an error, a timeout or an answer that is not one JSON object answers nothing. Every AI call is journaled with its
  input (the gaps' operation, path and name, never a value), skill, score and model in
  `<foundry.decisions.directory>/<team space>/ai-calls.jsonl` (at most 8 MiB per team space). Only a member of the
  OIDC group `foundry.admin.group` (`FOUNDRY_ADMIN_GROUP`, `foundry-admins` by default), never read as a team space,
  opens the Administration screen (`/api/admin/ai-providers`, `/api/admin/ai-usage`): the providers, the spaces each
  serves and the calls of the last thirty days. The skills and agents of the company
  (`<foundry.team-spaces.directory>/.foundry/skills/`) and of each team (`<team space>/.foundry/skills/`), `<name>/SKILL.md`
  or `<name>.agent.md`, are sent with the gaps, each value citing the skill and the checkout's commit that produced it
  ([team skills and agents](docs/domain/event-model/team-skills/README.md)); they bring instructions only, never a
  flag, tool or setting of an engine, and are read only when the AI is asked.
- **Traffic reception (E2.1, E2.5, E2.7).** The OTLP receiver listens on ports 4318 (HTTP, `FOUNDRY_OTLP_HTTP_PORT`)
  and 4317 (gRPC, `FOUNDRY_OTLP_GRPC_PORT`) of the pod, the chart's OTLP ports. The team tokens are a file mounted from an existing
  Secret, `foundry.traffic.tokens-path`, one `<team space>=<token>` line each; without it every export is refused
  (deny by default). `FOUNDRY_OTLP_ENDPOINT` is the address the Sources screen tells a team's Collector to export to.
  Its bounds are sized for the chart's 512 MiB pod (heap 384 MiB, `-XX:MaxRAMPercentage=75`): 16 MiB of request and
  inflated bytes in flight across 8 exports, 8 MiB for one team space (a team space reading none may always read one),
  an export's bytes held until its spans leave the queue between reception and keeping, so that the budget bounds the
  queue too (`foundry.traffic.queue-spans`, 4 096 spans by default, configurable, at least 1 or the start stops; one
  team space at most half, 2 048 by default). A Collector batch larger than the queue, or than a team's half of it, enters only an empty
  queue; the Sources screen's batches of 2 048 spans fit.
  Parsed as it is read, an export keeps only its spans, about 45 bytes a span and 115 an attribute or array element
  beyond their text, at most 4 096 of each plus one span per 48 bytes and one attribute per 24 bytes read (413
  beyond; a Collector's default batch of 8 192 spans of 15 attributes stays well within, and the Sources screen's
  configuration batches by 2 048 spans): about six times its bytes beyond its text at worst, some 60 MiB for the
  largest export, about 130 MiB for the exports in flight together, text included. A gzip export reserves its size plus
  how far it may inflate: from 256 KiB declared, about 8.25 MiB, more than half the budget, so such exports run one at a
  time (the others answered 429 and retried); batches of 2 048 spans (`send_batch_size` and `send_batch_max_size` of
  the Collector's `batch` processor, as the Sources screen shows) keep exports small enough to run side by side. Received traffic is at most 1 000 receptions and 8 M characters per team space and 32 M
  characters for all of them, each exchange counted 512 characters more for the objects holding it (32 to 64 MiB, one
  or two bytes a character). Idle connections cost little, since one that sends no request's headers within the read
  timeout is closed: 1 024 in all, 32 from one remote address (`otlp.maxConnections`, `otlp.maxConnectionsPerAddress`
  of the chart). Behind a load balancer or a NAT that hides the Collectors' addresses, they all share one: raise
  `otlp.maxConnectionsPerAddress` up to `otlp.maxConnections`, or keep the client addresses
  (`externalTrafficPolicy: Local`). That leaves about 190 MiB of heap to Quarkus and the screens. Raise them with the pod's memory (`FOUNDRY_OTLP_HTTP_*`,
  `foundry.traffic.*`). Received traffic stays in the replica's memory (for its retention, forgotten every ten
  minutes), never in a repository (§11 Données): with several replicas, a Collector reaches one
  of them, and each replica shows the traffic it received.
- Health checks are entry points of `foundry-app` (`app.health`); what they probe outside the process (a file, Microcks)
  is read by plain-Java probes of `foundry-infrastructure`. They involve no bounded context.

Until a persistence story replaces `InMemoryProposalStore`, each replica keeps its own proposals (the decision journal
is shared on the decisions volume, but the delivery an entry points to is known only to the replica holding its proposal): the chart pins a
client to one replica (`Service` session affinity, plus the ingress controller's own affinity, set through
`ingress.annotations` or `service.annotations` depending on the controller).

## Build baseline

- JDK and Java release: 21, configured by `maven.compiler.release` in the root `pom.xml` and matched by CI.
- Quarkus: configured once as `quarkus.platform.version` and used for both the platform BOM and Maven plugin.
- CI runner: `ubuntu-latest` Linux x86_64; the native job produces an executable for that runner architecture.
- Local native builds use the architecture of the container builder. Other operating systems and CPU architectures are not yet CI-supported.

See [CONTRIBUTING.md](CONTRIBUTING.md) for the build and validation commands and for where new code belongs.
