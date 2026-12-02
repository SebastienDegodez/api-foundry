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

The `foundry-app` and `foundry-cli` modules are composition roots. The CLI module is scaffolding until its command-line behavior is implemented.

`foundry-infrastructure` reads OpenAPI 3.x contracts with swagger-parser and writes YAML with Jackson; `foundry-app` serves
the HTTP resources (Quarkus REST) and a static web page from `src/main/resources/META-INF/resources`, and wires the use
cases to the adapters with CDI producers. The `design` and `proposal` contexts exist in code since story #23, the
`teamcontext` context since story #32. `foundry-app` authenticates callers with OIDC (Quarkus OIDC) and resolves each
request's team space from the token's `groups` claim
([context-map.md](docs/architecture/context-map.md#team-spaces-and-identity)); `foundry-infrastructure` reads each team
space's `.foundry/` folder under the directory set by `foundry.team-spaces.directory`.
User-facing text lives in one message file per language (French, English) of `foundry-app`; the web page reads its
labels from them in the language its user chose, and a pull request description is written in its team space's
language, the `prLanguage` key of its `.foundry/config.yaml` (story #30).

Packages follow `io.github.qa.foundry.<layer>.<context>`: layer first, then bounded context. Bounded contexts are packages inside the layer modules, not separate Maven modules. The bounded contexts are decided in [docs/architecture/context-map.md](docs/architecture/context-map.md), with one tactical design per context in `docs/architecture/<context>.md`; their packages appear in the code as stories implement them.

## Enforced boundaries

ArchUnit tests in `foundry-app` verify that:

- the domain does not depend on application, infrastructure, either entry point, or Quarkus;
- application code does not depend on infrastructure, either entry point, or Quarkus;
- infrastructure does not depend on either entry point;
- the domain and application do not format user-facing text (no `ResourceBundle` or `MessageFormat`): they return a reason and its parameters.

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

## Build baseline

- JDK and Java release: 21, configured by `maven.compiler.release` in the root `pom.xml` and matched by CI.
- Quarkus: configured once as `quarkus.platform.version` and used for both the platform BOM and Maven plugin.
- CI runner: `ubuntu-latest` Linux x86_64; the native job produces an executable for that runner architecture.
- Local native builds use the architecture of the container builder. Other operating systems and CPU architectures are not yet CI-supported.

See [CONTRIBUTING.md](CONTRIBUTING.md) for the build and validation commands and for where new code belongs.
