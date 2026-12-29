# Architecture

API Foundry builds, next to [Microcks](https://microcks.io), the examples and contracts Microcks consumes, from OpenAPI contracts, Gherkin scenarios and observed traffic, with named test techniques. Foundry proposes, a person decides ([PRD](docs/PRD.md)). It follows Clean Architecture and Domain-Driven Design: a core of domain and use cases free of frameworks, with adapters and entry points depending inward, never the other way around.

This page is the durable overview and describes only what is built. Details live next to what they describe:

| Need | Read |
| --- | --- |
| Bounded contexts, relationships, features | [docs/architecture/context-map.md](docs/architecture/context-map.md) |
| Tactical design of one context | `docs/architecture/<context>.md` |
| Behaviour of one feature (commands, events, refusals) | [docs/domain/event-model/](docs/domain/event-model/README.md) |
| Deployment, secrets, probes, sizing | [docs/architecture/deployment.md](docs/architecture/deployment.md) |
| Build, tests, where code belongs | [CONTRIBUTING.md](CONTRIBUTING.md) |
| Known pitfalls (Native AOT, tests, HTTP host, CLI, web UI) | [docs/architecture/pitfalls.md](docs/architecture/pitfalls.md) |
| Third-party packages and their Native AOT status | [docs/architecture/aot-dependencies.md](docs/architecture/aot-dependencies.md) |
| Target domain model (proposal, not built) | [docs/design/domain-model.md](docs/design/domain-model.md) |
| Decisions (ADRs), once the first one exists | `docs/adr/decisions-index.md` |

## Projects

```mermaid
flowchart LR
  api[Foundry.Api<br/>HTTP host, OTLP receiver] --> infrastructure
  cli[Foundry.Cli<br/>foundry command line] --> infrastructure
  infrastructure[Foundry.Infrastructure<br/>adapters] --> application[Foundry.Application<br/>use cases]
  infrastructure --> toolkit[Foundry.Toolkit<br/>shared support code]
  toolkit --> domain
  application --> domain[Foundry.Domain<br/>core]
  webui[webui<br/>React web component] -.HTTP.-> api
```

| Project | Responsibility | May reference |
| --- | --- | --- |
| `Foundry.Domain` | Model, rules and algorithms | nothing but the .NET base library |
| `Foundry.Application` | Use cases and the interfaces they need | `Foundry.Domain` |
| `Foundry.Infrastructure` | Adapters for external systems, files and persistence; the message files | `Foundry.Application`, `Foundry.Toolkit` |
| `Foundry.Toolkit` | What the adapters and the entry points share and no port describes: messages, settings, lenient JSON, client of a Foundry instance | `Foundry.Domain`, its shared kernel only |
| `Foundry.Api` | HTTP API, OTLP receiver and probes; composition root | `Foundry.Infrastructure` |
| `Foundry.Cli` | `foundry` command line for pipelines, with Kiota as a library; composition root | `Foundry.Infrastructure` |
| `Foundry.Analyzers` | Roslyn analyzers run on the domain at build time | nothing (an analyzer, not a dependency) |
| `Foundry.MigrationFixes` | Source generator `foundry migrate` has the compiler of the person's machine load to read their calls; embedded in Infrastructure as a resource | nothing (embedded, never linked: Roslyn stays out of the Native AOT executables) |
| `Foundry.SharedKernel.Events` | Domain events and their publisher port (`IDomainEvent`, `IDomainEventHandler<TEvent>`, `IDomainEventPublisher`) | nothing; referenced by Domain, Application and Infrastructure only |
| `webui/` | Web component `<microcks-foundry>` and its standalone shell (React, TypeScript) | the HTTP API only |

The solution is `Foundry.slnx` at the root, with its sources in `src/`, its two test projects in `tests/` (`Foundry.UnitTest`, `Foundry.IntegrationTest`) and their shared data in `tests/Resources/`. Namespaces follow `Foundry.<Layer>.<Context>`: layer first, then bounded context (`Foundry.Domain.Proposal`, `Foundry.Application.Design`). Contexts are namespaces inside the layer projects, never projects of their own. The Application and Infrastructure folders carry the context names `Design`, `Proposal`, `TeamSpace`, `ContractAudits`, `Traffic` and `Catalogue`; the Domain folders of Team context and Contract governance are `TeamContext` and `Contract`.

The rules of this layout (use cases, contexts, CQS, visibility, the async and cancellation conventions) are written once, in [src/AGENTS.md](src/AGENTS.md), and the architecture tests below enforce them.

Architecture tests (NetArchTest, in `Foundry.IntegrationTest`, run on every pull request) enforce the dependency rules, each with a counter-example proving it can fail and a list of known gaps that only shrinks (`UseCaseKnownGaps.cs`):

- each project references only its inner neighbour, and Infrastructure `Foundry.Toolkit` besides; the domain uses no framework, I/O or network API, the application no adapter, entry point, ASP.NET Core or hosting library, and infrastructure no entry point;
- a context uses another only through its `Published` namespace or the shared kernel, and a use case never calls another use case;
- the core never formats user-facing text: it returns a reason and its parameters, and the entry points write it in the reader's language (the HTTP API answers a refusal as an RFC 9457 problem, `application/problem+json`, with the reason and the parameters as extension members);
- the core draws no random number itself: randomness comes through a domain interface, so generation stays reproducible;
- examples are generated only by the use cases that first check the team may change the API.

Roslyn analyzers keep the domain's code small and flat (few fields per class, no `else`, one level of nesting); a violation fails the build.

## Bounded contexts

```mermaid
flowchart LR
  TC[Team context] --> TD[Test design<br/>Core]
  TC --> CG[Contract governance]
  TC --> PR[Proposal and decision]
  TO[Traffic observation] --> TD
  TD --> TO
  TD --> CG
  CG --> PR
  PR --> TD
  TD --> CAT[Catalogue]
  CG --> CAT
  PR --> CAT
  CAT --> CS[Contract scores]
  CG --> CS
```

Arrows point from upstream to downstream. Test design is the core subdomain: named test-design techniques and value resolution are why the product exists. The others are supporting. Each context exposes a `<Context>.Published` namespace (`Foundry.Application.<Context>.Published`: queries, DTOs, published events and refusals), and another context reaches it only there: the downstream context declares a port in its own language, and an internal adapter of Infrastructure calls the upstream `Published` API and translates (an anti-corruption layer). Contexts exposing one today are Test design, Proposal and decision, Team context, Contract governance and Traffic observation; Catalogue only consumes. A write that crosses contexts is a domain event, handled by the target context (today a correction in Proposal and decision, `ProposalItemCorrected`, is remembered by Team context). Contexts also share a small kernel (`Foundry.Domain.SharedKernel`: team space, operation key, algorithm reference, language…). The full map, with integration patterns and the feature index, is [context-map.md](docs/architecture/context-map.md).

## Ports and adapters

Every external system enters through an anti-corruption layer: a port in the application, an adapter in infrastructure, and no foreign type in the core.

| Role | Adapters |
| --- | --- |
| Read a contract | OpenAPI documents, from Microcks or from a Git repository |
| Read team settings | The team's `.foundry/` folder (configuration, dictionaries, mappings, rules, skills) |
| Read what Microcks holds | The examples Microcks imported and the results of its tests |
| Read scenarios | Gherkin feature files |
| Read traffic | OTLP trace exports, HAR recordings |
| Deliver | Pull requests on GitHub or Azure DevOps; a ZIP download |
| Fill gaps with AI | GitHub Copilot CLI, OpenAI-compatible endpoints |
| Keep state in files | Journals, proposals and contracts proposed from traffic, contract audits, readings of Microcks, AI outputs, traffic counts, reviews of the migration guides, notices to the consumers of a proposed version and the dates of the release calendars, on a directory every replica shares |
| Keep state in a database | The same state, reviews of the migration guides, notices to the consumers and dates of the release calendars included, in a SQLite database one replica writes or a PostgreSQL database every replica shares, as the instance chooses; its schema applied by the chart, never by Foundry |
| Keep traffic | In memory |

## Wiring

Infrastructure registers its adapters through one static `*Module` class per context (`AddDesignModule`, `AddProposalModule`, `AddTeamSpaceModule`, `AddContractAuditsModule`, `AddTrafficModule`, `AddCatalogueModule`, `AddContractScoresModule`) and per technical area (`AddStoresModule` and `AddStateStorageModule` for state, `AddForgesModule`, `AddAiModule`, `AddDomainEventsModule` for the in-process event dispatcher). Adapters are `internal`: Infrastructure exposes only its modules. `Foundry.Api` is a composition root that calls the modules; `Foundry.Cli` reaches Infrastructure through the same module classes. Every I/O is async and takes a `CancellationToken`; a command receives its identifier and returns nothing, a query changes nothing.

## Folder layout of the core

In `Domain/<Context>/`, the aggregates, their ids, their repository interface (`I<Aggregate>Repository`) and the policies an aggregate receives as a parameter stay at the root of the context; the rest goes to `Entities/`, `ValueObjects/`, `Exceptions/` and `Services/`. In `Application/<Feature>/`, each use case has a folder named after it, holding the use case, its query or command and its view model; the `Published` folder holds the context's published API, and `Shared/` holds no use case. Namespaces do not follow the use case folders: there is one per context, plus `<Context>.Published`.

An interface an aggregate method receives stays in Domain, because Domain cannot reference Application. An interface only a use case calls lives in Application. An interface that reaches the outside (a forge, Microcks, the team folder, AI providers, HTTP, files, protocols read from outside) ends with `Gateway`; a purely in-process interface keeps a plain name. Architecture tests check these rules.

## Entry points and Microcks integration

Entry points translate input into one command or query of a context and hold no business rule. `Foundry.Api` serves the HTTP API and the OTLP receiver; `Foundry.Cli` runs the same use cases in a pipeline, and calls a shared Foundry instance for review actions. The web component `<microcks-foundry>` (`webui/`) calls the HTTP API and holds no business rule either. It follows MVVM: a view renders only, a view-model hook holds the screen's state, pure use cases (`webui/src/usecases`) hold the logic and reach Foundry through a port, implemented by an HTTP adapter ([webui/AGENTS.md](webui/AGENTS.md)).

The web component runs in two modes:

- **Embedded in Microcks.** Planned: Microcks cannot load a component of another application yet. Mounted in its page, the component reuses the Microcks session (no second login), and the host gives it its theme and language. Its styles stay isolated so that the host keeps its own ([Foundry inside Microcks](docs/domain/event-model/microcks-integration/README.md)).
- **Standalone.** Foundry hosts the component in its own shell, signs people in with OIDC, and the shell lets them choose language and theme, which it passes to the component. A team space can work without Microcks ([first launch](docs/domain/event-model/first-launch/README.md)).

Foundry only reads from Microcks and never registers anything there: Microcks starts and runs without Foundry (PRD §11 Innocuité).

## Security principles

- **Every input is untrusted.** Contracts, team folders, traffic, HAR files and AI answers are bounded and validated before use; what a sender sent is refused with a reason, never answered with a server error.
- **Team isolation.** Every use case acts for one team space, resolved from the caller's identity; another team's content is indistinguishable from absent content. Repository access is deny by default.
- **No secrets delivered.** Secrets live in mounted files, never in chart values, repositories, logs or generated artefacts.
- **Nothing leaves without a person.** Every artefact is a proposal a person reviews, unless the team's explicit rule accepts it, off by default, journaled and cancellable; Foundry never writes to a team's repository on its own, except merging a pull request it opened when a second explicit rule of the team allows it, never past the forge's own protections, and opening the replay pull request of a version a pull request proposes (the verified examples of the version in force, a proposal a person merges). The mocks of the partners go to a repository of the platform, not of a team: Foundry merges them there once a person opened the API and the check of that repository succeeds.
- **AI output is a proposal.** AI is off by default, configured by the instance only, fills only gaps the deterministic rules leave, receives no values, and its answers are checked against the schema and marked for review.

## Testing strategy

- **Behaviour** as executable Gherkin with Reqnroll, run against the use cases, each feature beside its bindings.
- **Architecture** with NetArchTest, each rule backed by a counter-example.
- **Integration** with Testcontainers: real Microcks (and Keycloak) instances validate the generated artefacts and simulate forges and LLMs; the HTTP host and the command line are tested end to end; the web component's journeys run in Playwright against a Microcks-mocked API.
- **Mutation** with Stryker.NET on the domain and application; an empty run fails, unless neither project changed.

Conventions and commands are in [CONTRIBUTING.md](CONTRIBUTING.md).

## Deployment and build baseline

Kubernetes first: a Native AOT image on a chiseled base (no shell, non-root, `deploy/Dockerfile`), a Helm chart (`deploy/helm/foundry`), stateless pods with mounted volumes and secrets ([deployment.md](docs/architecture/deployment.md)). The `foundry` command line ships as a Native AOT binary too. .NET SDK set once by `global.json`, package versions once in `Directory.Packages.props`; CI on Linux x86_64 only.

## Decisions

Architecture decisions go to `docs/adr/` with an index at `docs/adr/decisions-index.md`, once the first one exists. Do not write an ADR for what this page, `CONTRIBUTING.md`, `AGENTS.md` or the architecture tests already decide.
