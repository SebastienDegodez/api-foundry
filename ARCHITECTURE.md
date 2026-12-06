# Architecture

API Foundry builds, next to [Microcks](https://microcks.io), the examples and contracts Microcks consumes, from OpenAPI contracts, Gherkin scenarios and observed traffic, with named test techniques. Foundry proposes, a person decides ([PRD](docs/PRD.md)). It follows Clean Architecture and Domain-Driven Design: a Java-only core of domain and use cases, with adapters and entry points depending inward, never the other way around.

This page is the durable overview and describes only what is built. Details live next to what they describe:

| Need | Read |
| --- | --- |
| Bounded contexts, relationships, features | [docs/architecture/context-map.md](docs/architecture/context-map.md) |
| Tactical design of one context | `docs/architecture/<context>.md` |
| Behaviour of one feature (commands, events, refusals) | [docs/domain/event-model/](docs/domain/event-model/README.md) |
| Deployment, secrets, probes, sizing | [docs/architecture/deployment.md](docs/architecture/deployment.md) |
| Build, tests, where code belongs | [CONTRIBUTING.md](CONTRIBUTING.md) |
| Target domain model (proposal, not built) | [docs/design/domain-model.md](docs/design/domain-model.md) |
| Decisions (ADRs), once the first one exists | `docs/adr/decisions-index.md` |

## Modules

```mermaid
flowchart LR
  app[foundry-app<br/>Quarkus entry point] --> application
  cli[foundry-cli<br/>CLI entry point] --> application
  app --> infrastructure[foundry-infrastructure<br/>adapters]
  cli --> infrastructure
  infrastructure --> application[foundry-application<br/>use cases and ports]
  infrastructure --> domain
  application --> domain[foundry-domain<br/>Java-only core]
  domain -.planned.-> pluginapi[foundry-plugin-api<br/>extension contract]
```

| Module | Responsibility | May depend on |
| --- | --- | --- |
| `foundry-domain` | Model, rules and algorithms | Java platform only |
| `foundry-application` | Use cases and the ports they need | `foundry-domain` |
| `foundry-infrastructure` | Adapters for external systems, files and persistence | `foundry-application`, `foundry-domain` |
| `foundry-app` | Web page, HTTP API and OTLP receiver; composition root | `foundry-application`, `foundry-infrastructure` |
| `foundry-cli` | Command line for pipelines; composition root without Quarkus | `foundry-application`, `foundry-infrastructure` |
| `foundry-plugin-api` (planned) | Public extension contract for enterprise algorithms (PRD §8) | Java platform only |

Packages follow `io.github.qa.foundry.<layer>.<context>`: layer first, then bounded context. Contexts are packages inside the layer modules, never Maven modules.

ArchUnit (`ArchitectureTest` in `foundry-app`, run by `mvn verify` and on every pull request) enforces the dependency rules:

- the domain depends on no other layer, entry point or framework; the application depends on no adapter, entry point or framework; infrastructure depends on no entry point;
- the core never formats user-facing text: it returns a reason and its parameters, and the entry points write it in the reader's language;
- discovery of extension algorithms is an infrastructure concern.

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
```

Arrows point from upstream to downstream. Test design is the core subdomain: named test-design techniques and value resolution are why the product exists. The others are supporting. Contexts talk through published contracts (`application.<context>.api`), and share a small kernel (`domain.shared`: team space, operation key, algorithm reference, language…). The full map, with integration patterns and the feature index, is [context-map.md](docs/architecture/context-map.md).

## Ports and adapters

Every external system enters through an anti-corruption layer: a port in the application, an adapter in infrastructure, and no foreign type in the core.

| Role | Adapters |
| --- | --- |
| Read a contract | OpenAPI documents, from Microcks or from a Git repository |
| Read team settings | The team's `.foundry/` folder (configuration, dictionaries, mappings, rules, skills) |
| Read scenarios | Gherkin feature files |
| Read traffic | OTLP trace exports, HAR recordings |
| Deliver | Pull requests on GitHub or Azure DevOps; a ZIP download |
| Fill gaps with AI | GitHub Copilot CLI, OpenAI-compatible endpoints |
| Keep state | Decision journal and team memory (append-only files), proposals (one file each) and last contract audits (one file per team space), AI outputs written once (one file per provider and API version), on a directory every replica shares; traffic in memory |

## Folder layout of the .NET core

In `Domain/<Context>/`, the aggregates, their ids, their repository interface (`I<Aggregate>Repository`) and the policies an aggregate receives as a parameter stay at the root of the context; the rest goes to `Entities/`, `ValueObjects/`, `Exceptions/` and `Services/`. In `Application/<Feature>/`, each use case has a folder named after it, holding the use case, its query or command and its view model. Namespaces do not follow the folders: there is one per context.

An interface an aggregate method receives stays in Domain, because Domain cannot reference Application. An interface only a use case calls lives in Application. An interface that reaches the outside (a forge, Microcks, the team folder, AI providers, HTTP, files, protocols read from outside) ends with `Gateway`; a purely in-process interface keeps a plain name. Architecture tests check these rules.

## Entry points and Microcks integration

Entry points translate input into one command or query of a context and hold no business rule. `foundry-app` serves the HTTP API, the OTLP receiver and the web component `<microcks-foundry>`; `foundry-cli` runs the same use cases in a pipeline, and calls a shared Foundry instance for review actions.

The web component runs in two modes:

- **Embedded in Microcks.** A Microcks UI extension adds a « Foundry » entry and mounts the component. It reuses the Microcks session (no second login), and the host gives it its theme and language. Its styles stay isolated so that the host keeps its own ([Foundry inside Microcks](docs/domain/event-model/microcks-integration/README.md)).
- **Standalone.** Foundry hosts the component in its own shell, signs people in with OIDC, and the shell lets them choose language and theme, which it passes to the component. A team space can work without Microcks ([first launch](docs/domain/event-model/first-launch/README.md)).

The component is being rewritten in React (`webui/`), screen by screen, beside the Svelte one it replaces.

The .NET host (`dotnet/src/Foundry.Api`) serves the routes ported so far as Minimal APIs at the Java API's contract, which Microcks checks (`scripts/migration/parity-contract.sh`).

Foundry only reads from Microcks and never registers anything there: Microcks starts and runs without Foundry (PRD §11 Innocuité).

## Security principles

- **Every input is untrusted.** Contracts, team folders, traffic, HAR files and AI answers are bounded and validated before use; what a sender sent is refused with a reason, never answered with a server error.
- **Team isolation.** Every use case acts for one team space, resolved from the caller's identity; another team's content is indistinguishable from absent content. Repository access is deny by default.
- **No secrets delivered.** Secrets live in mounted files, never in chart values, repositories, logs or generated artefacts.
- **Nothing leaves without a person.** Every artefact is a proposal a person reviews, unless the team's explicit rule accepts it, off by default, journaled and cancellable; Foundry never writes to a team's repository on its own, except merging a pull request it opened when a second explicit rule of the team allows it, never past the forge's own protections.
- **AI output is a proposal.** AI is off by default, configured by the instance only, fills only gaps the deterministic rules leave, receives no values, and its answers are checked against the schema and marked for review.

## Testing strategy

- **Behaviour** as executable Gherkin with Cucumber, run against the use cases in `foundry-application`.
- **Architecture** with ArchUnit, each rule backed by a counter-example.
- **Integration** with Testcontainers: real Microcks (and Keycloak) instances validate the generated artefacts and simulate forges and LLMs; end-to-end journeys drive the web page with Playwright.
- **Mutation** with PIT on the domain and application, as an incremental gate; an empty run fails.

Conventions and commands are in [CONTRIBUTING.md](CONTRIBUTING.md).

## Deployment and build baseline

Kubernetes first: native or JVM image, Helm chart, stateless pods with mounted volumes and secrets ([deployment.md](docs/architecture/deployment.md)). Java 21 (`maven.compiler.release`), Quarkus set once by `quarkus.platform.version`, CI on Linux x86_64 only.

## Decisions

Architecture decisions go to `docs/adr/` with an index at `docs/adr/decisions-index.md`, once the first one exists. Do not write an ADR for what this page, `CONTRIBUTING.md`, `AGENTS.md` or `ArchitectureTest` already decides.
