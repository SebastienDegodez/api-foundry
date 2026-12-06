# Contributing

Changes should preserve the dependency direction described in [ARCHITECTURE.md](ARCHITECTURE.md). Open or reference an issue for non-trivial work, and include the relevant issue in the pull request.

## Requirements

- JDK 21
- Maven 3.9 or later
- Docker for a local native Quarkus build

When several JDKs are installed, select JDK 21 with `JAVA_HOME` and check `mvn --version` before running the gates.

## Validate changes

Format Java sources with the repository's Eclipse JDT profile before committing:

```shell
mvn spotless:apply
```

Check formatting without modifying files:

```shell
mvn spotless:check
```

The repository configures `.githooks` as its local Git hook path during Maven's `validate` phase. Only `pre-push` runs the formatting check; run `mvn verify` once after checkout to activate it. To skip hook-path configuration for a Maven invocation, use `-Dgit.hooks.skip=true`; this does not disable a hook path already configured locally.

Run the full module build and test suite:

```shell
mvn --batch-mode --no-transfer-progress verify
```

Unit tests use `*Test` names and run with `mvn test`. Integration tests use `*IT` names and run with Failsafe during
`mvn verify`. Tests and resources stay in their modules' `src/test/java` and `src/test/resources` directories.

Gherkin scenarios run in `foundry-application`, grouped by behavior under `src/test/resources/feature/<name>/`.
Bindings use the matching group under `src/test/java/io/github/qa/foundry/application/feature/<name>/`.
End-to-end journeys through the web page are `*IT` tests in `foundry-app` that drive a browser with Playwright through its
Quarkus extension; CI installs the browser before `mvn verify`. The web component `<microcks-foundry>` lives in
`foundry-app/src/main/webui` (Svelte, built by Vite): Maven installs its own Node under `foundry-app/target/` with
frontend-maven-plugin, builds it in `generate-resources` and runs its Vitest unit tests (`src/lib/*.test.js`) in the
`test` phase, so `mvn verify` needs no Node installed. To work on it alone, with Node 22: `npm ci`, `npm test`,
`npm run build` in that folder. Reference datasets (an input contract and its expected
output files) live in `src/test/resources/reference/<dataset>/` of the module whose test reads them; a mismatch shows the diff.

### Containers shared by the integration tests

Failsafe runs every `*IT` of a module in one JVM (one fork, reused). Quarkus loads each test class in a class loader of
its own, so a `static` container field would start a new container for every class. The containers of `foundry-app`
are therefore started once per JVM through `app.shared.SharedContainers`, which keeps their coordinates (endpoint,
container id, port) in system properties under a lock shared by all class loaders. They start on first use, are never
stopped between classes, and Testcontainers' Ryuk removes them when the JVM exits. A whole `mvn verify` runs at most:

| Container | Holder | Holds |
| --- | --- | --- |
| Microcks, JVM image (open) | `MicrocksHolder` | the contracts of the Microcks tests, the LLM simulation, the GitHub (`GitHubSimulation`) and Azure DevOps (`AzureDevOpsSimulation`) simulations |
| Microcks, native image | `AuditSources` | the audited contracts only: the audit reads every API of its Microcks |
| Microcks, native image, for one class | `CompatibilitySources` | Shipping API, whose audit correction breaks its clients; started and stopped with `ContractCompatibilityJourneyIT` |
| Microcks, JVM image, protected by Keycloak | `SharedKeycloak.protectedMicrocks()` | Claire's import (`MicrocksHost`), Foundry's service account (`KeycloakProtectedMicrocks`) |
| Keycloak | `SharedKeycloak` | realms `foundry` (sign-in, `KeycloakSignIn`) and `microcks` (the protected Microcks) |
| Microcks v2, JVM image, only with `-Dfoundry.microcks-v2.image` | `MicrocksV2` | Order API 1.3, the Arazzo documents Foundry builds or completes the examples of, verified through workflow sessions |

Heaps are capped (`-Xmx512m` for Microcks JVM and Keycloak, 768 MB for the native Microcks), otherwise each JVM
image takes 70% of the machine. Reference APIs such as Order API 1.3 and API Pastry 2.0 are imported into the open
Microcks by several tests, from datasets that differ: an import replaces the API of that name and version, so a test
imports its contract again right before it calls the mocks, and asserts nothing another dataset's import changes; a
test that cannot, takes a Microcks of its own. A shared container that stopped fails the next test that asks for it,
naming it, rather than starting another without what was imported into the first. To add a simulation of an external system, put under `src/test/resources/<system>/` its description
(the official one kept as published when Microcks can import it, else one written by hand), with a service name and
version no other test uses, and beside it its answers in an `APIExamples` file and its JS dispatchers in an
`APIMetadata` file, never inside the description (an example without a `request` block is ignored). Write a test
resource like `GitHubSimulation`: import the description as main artifact, then the metadata and the examples as
secondary artifacts, into `MicrocksHolder.microcks()` inside
`SharedContainers.once("<system>-simulation.imported", ...)`, return its mock URL from `start()`, leave `stop()` empty,
and give back in `start()` any state its JS dispatchers keep (`store`), as `GitHubSimulation.reset()` does. Never start
a container in a `static` field of a test class; a container a test needs on its own must be stopped in its
`stop()` or `@AfterAll`. A test that pauses a shared Microcks resumes it in a `finally`.

Microcks 1.16 imports no Arazzo document. The `*InMicrocksV2IT` tests (tag `microcks-v2`) import Foundry's Arazzo
documents into a Microcks v2 and verify a workflow session played on its mocks. No official image exists yet, so they
are skipped unless the image is named; CI does not name it, so it skips them. Run them locally with a v2 build:
`mvn -pl foundry-app -am verify -Dtest=NONE -Dsurefire.failIfNoSpecifiedTests=false -Dgroups=microcks-v2 -Dfoundry.microcks-v2.image=<image>`.
A test class that imports another version of an API the shared one serves starts its own with `MicrocksV2.started()`
and stops it in its `@AfterAll`, since an import replaces the API of the same name and version.
When an official image is released, make it `MicrocksV2`'s default and drop the condition.

Run the application (stand-alone mode) against an OIDC provider whose tokens carry a `groups` claim listing the caller's
team spaces, and a directory holding one `<team space>/.foundry/` folder per team space
([context-map.md](docs/architecture/context-map.md#team-spaces-and-identity)):

```shell
export FOUNDRY_OIDC_AUTH_SERVER_URL=https://idp.example.com/realms/foundry
export FOUNDRY_OIDC_CLIENT_ID=microcks-foundry
export FOUNDRY_OIDC_AUDIENCE=microcks-foundry   # the default: tokens must name Foundry in aud (Keycloak: an Audience mapper)
export FOUNDRY_OIDC_CLIENT_SECRET=...   # or FOUNDRY_OIDC_CLIENT_SECRET_PATH, a file holding it (the Helm chart's way)
export FOUNDRY_TEAM_SPACES_DIRECTORY=/srv/foundry/team-spaces
export FOUNDRY_DECISIONS_DIRECTORY=/var/lib/foundry/decisions   # the decision journal, writable
# Optional: Foundry as a module of Microcks' UI (E5.6): Microcks' exact origin (no *, no regex), Microcks' Keycloak
# realm above, and component/microcks-extension.js added to Microcks' page (event model « Foundry inside Microcks »)
export FOUNDRY_HOST_ORIGINS=http://localhost:8585
# Optional: the APIs imported in Microcks as input contracts, read with a read-only service account
export FOUNDRY_MICROCKS_URL=http://localhost:8585
export FOUNDRY_MICROCKS_CLIENT_ID=foundry-reader
# Only when Keycloak protects Microcks: its token endpoint (https) and the client secret file
export FOUNDRY_MICROCKS_TOKEN_URL=https://sso.example.com/realms/microcks/protocol/openid-connect/token
export FOUNDRY_MICROCKS_CLIENT_SECRET_PATH=/srv/foundry/microcks-client-secret
# Optional: contracts read and pull requests opened in GitHub, as a GitHub App (its PEM private key file)
export FOUNDRY_GITHUB_APP_ID=123456
export FOUNDRY_GITHUB_APP_PRIVATE_KEY_PATH=/srv/foundry/github-app-private-key.pem
export FOUNDRY_GITHUB_URL=https://api.github.com   # the default; a GitHub Enterprise Server's https://…/api/v3
# Optional: contracts read and pull requests opened in Azure DevOps, with a token file (a personal access token,
# or a service principal's bearer token with FOUNDRY_AZURE_DEVOPS_TOKEN_KIND=bearer)
export FOUNDRY_AZURE_DEVOPS_TOKEN_PATH=/srv/foundry/azure-devops-token
export FOUNDRY_AZURE_DEVOPS_URL=https://dev.azure.com   # the default; an Azure DevOps Server's https://…/tfs
# Optional: traffic of a team's OpenTelemetry Collector (E2.1, E2.7), received on port 4318 with a team token
export FOUNDRY_TRAFFIC_TOKENS_PATH=/srv/foundry/traffic-tokens   # one <team space>=<token> line each; unset, all refused
export FOUNDRY_OTLP_ENDPOINT=https://foundry.example.com:4318   # what the Sources screen tells a Collector to export to
export FOUNDRY_OTLP_HTTP_PORT=4318   # the default
# Optional: GitHub Copilot CLI as the AI engine a team space may choose (ai: copilot-cli in its config.yaml);
# its token stays in the environment (COPILOT_GITHUB_TOKEN or GH_TOKEN): the CLI receives only PATH, HOME, its token,
# host and proxy variables. Tests run a scripted executable instead, never Copilot.
export FOUNDRY_AI_COPILOT_CLI_COMMAND=/usr/local/bin/copilot   # a path, or a bare name found on PATH
export FOUNDRY_AI_COPILOT_CLI_MODEL=gpt-4.1
export FOUNDRY_AI_COPILOT_CLI_CONCURRENT_RUNS=2   # the default; a generation beyond it gets no AI value
mvn -B -DskipTests install && mvn -f foundry-app/pom.xml quarkus:dev
```

Tests need neither: they run with `@TestSecurity` identities and the team folders of `foundry-app/src/test/resources/team-spaces/`.

Run the CLI on a contract, from a folder holding the team space's `.foundry/` (its seed at least); the exit code is `0`
when the artefacts are valid, `2` when a check fails, `64` on a usage error, `1` when the generation cannot run:

```shell
mvn -B -DskipTests package
java -jar foundry-cli/target/foundry-cli.jar generate --contract openapi.yaml --out zip --output-directory build/foundry
# An API already imported in Microcks (read-only, as the server reads it)
java -jar foundry-cli/target/foundry-cli.jar generate --contract "microcks:Order API:1.0" --microcks-url http://localhost:8585
# Audit a contract and write its SARIF report for code review (exit code 2 when a finding is an error)
java -jar foundry-cli/target/foundry-cli.jar audit --contract openapi.yaml --sarif openapi.sarif
```

Run the incremental core mutation gate:

```shell
bash scripts/mutation.sh
```

The first run analyses the core fully. Subsequent runs reuse unchanged mutations and reevaluate changed Java code
and tests. PIT is pinned to `1.22.1`, which includes its built-in incremental history support, with the JUnit 5 plugin.
Dependabot does not upgrade PIT to `1.23+` until a separate history plugin is configured and verified.
The script invalidates history when test resources (including `.feature` files) or the root/domain/application POMs
change. A failed mutation run also discards history to avoid reusing partial results. `mvn clean` clears the cache.
The report is `target/pit-reports/mutations.xml` at the repository root; history and its input fingerprint also live under
that module's ignored `target` directory.

Keep the Gherkin runner and the mutation configuration: an empty mutation run must fail.

Build the native Quarkus executable locally:

```shell
mvn --batch-mode --no-transfer-progress -pl foundry-app -am package -Dnative -Dquarkus.native.container-build=true
```

The native executable targets the architecture of the container builder. CI builds Linux x86_64; other platforms are not currently covered by CI.

Build the JVM image and check the Helm chart (Helm 3 and Python 3 with PyYAML; without a local Helm, prefix the script with
`HELM="docker run --rm -v $PWD:$PWD -w $PWD alpine/helm:3.19.0"`):

```shell
mvn --batch-mode --no-transfer-progress -pl foundry-app -am package -DskipTests
docker build --file foundry-app/src/main/docker/Dockerfile.jvm --tag foundry:dev foundry-app
bash foundry-app/src/test/helm/chart-test.sh
```

`chart-test.sh` lints and renders the chart and asserts what it renders. The install on a real cluster
(`foundry-app/src/test/kind/install-test.sh`) needs a kind cluster: CI runs it in the `Install on kind` job, with a
throwaway Keycloak realm (`foundry-app/src/test/kind/oidc-realm.json`) as the OIDC provider.

## Where code belongs

Find the bounded context first in the [context map](docs/architecture/context-map.md) (or, for a context not decided yet, in the [domain model proposal](docs/design/domain-model.md)), then the layer. Packages follow `io.github.qa.foundry.<layer>.<context>`; for example, the `Proposal` aggregate lives in `io.github.qa.foundry.domain.proposal` and its commands in `io.github.qa.foundry.application.proposal.command`.

| You are adding | Put it in | Rules |
| --- | --- | --- |
| Aggregate | `domain.<context>` | Only to protect a transactional invariant cited from the PRD; otherwise use a value object or a domain service. Reference other aggregates by identity (`ManagedApiId`), never by object. Keep `TeamSpaceId` on every aggregate. |
| Value object | `domain.<context>`, or `domain.shared` if every context needs it | Immutable `record`; validate in the constructor so an invalid instance cannot exist. |
| Domain service, algorithm | `domain.<context>`, or `domain.design` for catalog algorithms | Pure and deterministic: no clock, randomness, I/O, or framework. Take the seed and time as inputs. |
| Domain event | `domain.<context>` | Past tense, immutable `record`, carries identities only. |
| Command and handler | `application.<context>.command` | One handler changes one aggregate, persisted through the `UnitOfWork` port. |
| Query, handler, read model | `application.<context>.query` | Read the repository; add a projection only for cross-context or high-volume reads. |
| Port | `application.<context>.port` | Interface in domain language; no external type in its signature. |
| Contract used by another context | `application.<context>.api` | The only package other contexts may call. |
| Adapter | `infrastructure.<technology>` or `infrastructure.persistence.<context>` | Translates external models at the boundary (anticorruption layer). |
| HTTP resource, CLI command | `foundry-app` or `foundry-cli` | Translate input into a command or query; no business rule. |
| Health check | `foundry-app`, package `app.health` | Liveness and readiness depend on Foundry alone; a dependency such as Microcks is a wellness check. The probe it calls outside the process lives in `foundry-infrastructure`. |
| Container image, Helm chart | `foundry-app/src/main/docker/`, `foundry-app/src/main/helm/foundry/` (Java); `dotnet/deploy/Dockerfile`, `dotnet/deploy/helm/foundry/` (.NET host, installed on kind by `samples/kind/install.sh`) | Values name existing Secrets, never hold a secret value; resources are always bounded. |
| Chart and install tests | `foundry-app/src/test/helm/`, `foundry-app/src/test/kind/` | Shell scripts run by CI; the kind install runs only in CI. |
| Web component `<microcks-foundry>` | `foundry-app/src/main/webui` (Svelte; `index.html` in `src/main/resources/META-INF/resources` only hosts it) | Calls the HTTP resources; no business rule. One screen per mock-up of PRD §19, its zones in the mock-up's order. Every action it offers has its `foundry` command (E5.4). Pure display logic in `src/lib/*.js`, unit-tested with Vitest; each screen journey in a Playwright `*IT`. |
| React web component and shell (migration) | `webui/` (React, TypeScript, Vite) | Replaces the Svelte one screen by screen until the migration ends. View → ViewModel hook `useXxxViewModel` → use case (`src/usecases/`) → port `FoundryApi` ← HTTP adapter; the View holds no logic. Same element ids and `ui.*` keys as the Svelte screen it replaces. Vitest unit tests beside each file; Playwright end-to-end tests in `e2e/` against a Microcks-mocked API (`e2e/foundry-api.yaml`). Not built by Maven: `npm ci`, `npm test`, `npm run e2e` in `webui/`. |
| Migration scripts | `scripts/migration/` | One script per pattern repeated twice, with a `node --test` test and a README row. |
| User-facing text | message files, one per language: in `foundry-app` `i18n/messages.properties` (English) and `i18n/messages_fr.properties` (French), in `foundry-cli` `i18n/cli-messages.properties` and `i18n/cli-messages_fr.properties` (named apart, since foundry-app's tests run the CLI on the same class path) | The core returns a reason and its parameters, never text; the entry point picks the message (E1.21). Both files hold the same keys, checked by a test. Web page labels are keys `ui.*`, served by `GET /api/messages`; a refusal carries its `reason` and `parameters` beside its message, and a check its `check` code and its findings' `reason`, `path` and `detail`, so the page writes them again from `ui.refusal.<reason>`, `ui.preview.check.<code>` and `ui.preview.finding.<reason>` when the person changes language. A person's language is the one they chose, sent as `Accept-Language` (first supported, English otherwise); a pull request's language is its team space's. Artefacts are never translated (§11 Langues). |
| Plugin contract | `foundry-plugin-api` | Java platform only; no domain type; semantic versioning. |

## Design documents

Strategic design lives in [docs/architecture/context-map.md](docs/architecture/context-map.md), tactical design in `docs/architecture/<bounded-context>.md`. The event model is organised by feature, never by story: each feature has a folder `docs/domain/event-model/<feature>/` named after what it does, whose `README.md` holds its slices (Command or Query, Domain Event, Read Model, rules, refusals, `Observed:` fields) across every context it touches, and a `Traceability` table to the issues' acceptance criteria. `docs/domain/event-model/<bounded-context>.md` is a short index of the features of that context; [docs/domain/event-model/README.md](docs/domain/event-model/README.md) lists them all. A story extends the folder of its feature, or adds one and its index rows. Slices are named by what they do, never numbered.

## Naming

- Commands are imperative verbs: `GenerateExamples`, `ApproveProposal`.
- Prefer a business-specific name for queries; use `Find`, `Retrieve`, or `List` where appropriate, and `Get` only when no clearer domain term fits (e.g., `ListPendingDecisions`).
- Events are past-tense facts: `ProposalApproved`, `DivergenceDetected`.
- Identifiers are typed value objects named `<Aggregate>Id`.
- Algorithms keep the PRD identifiers and an explicit version, such as `boundary.values` v1. Changing an algorithm's output requires a new version.
- Code names are in English; user-facing text uses the message files for French and English (E1.21).

## Domain changes

- Cite the PRD requirement (`E1.x`…`E5.x`) or section in the pull request for every new aggregate, invariant, command, query, or event, and update the tables in [docs/design/domain-model.md](docs/design/domain-model.md).
- Test domain rules without mocks. Test application handlers with in-memory port implementations. Simulate external systems (GitHub, Azure DevOps, LLM) with Microcks (PRD §11).
- Generation code must stay reproducible: the same `GenerationManifest` produces the same bytes. Add a reference-output test for any new algorithm.
- When adding an architecture rule, add a counter-example test proving it fails on a violation.

## Plugins

An enterprise algorithm implements an interface of `foundry-plugin-api` and declares it in `META-INF/services/<interface name>`.

- **JVM mode:** add the plugin JAR to the application classpath; Foundry discovers it at startup without recompiling.
- **Native mode:** include the plugin JAR in the native image build; the image must be rebuilt.

Until `foundry-plugin-api` exists, the built-in design-technique algorithms implement the internal interface `io.github.qa.foundry.domain.design.DesignAlgorithm` and are listed in `foundry-domain/src/main/resources/META-INF/services/io.github.qa.foundry.domain.design.DesignAlgorithm`; a new built-in algorithm is added to that list. Two algorithms with the same identifier and version stop Foundry at startup. A plugin must be deterministic and pass the conformance tests shipped with `foundry-plugin-api`.

## Pull requests and dependencies

- Pull requests must pass the GitHub Actions build and architecture tests.
- Pin GitHub Actions to full commit SHAs and retain the upstream version in a comment for Dependabot.
- Dependabot manages Maven and GitHub Actions version updates. Keep the configured minimum action releases and JDK/Quarkus versions aligned with [AGENTS.md](AGENTS.md) and [ARCHITECTURE.md](ARCHITECTURE.md).

## Skraft

`skraft-config.json` (Skraft V2 format) defines the shared reactor component, its gate commands and publication consent.
Agent models use the plugin's standard tiers, except review lenses: the `reviewer` role runs on the `standard`
tier because economy-tier lenses repeatedly produced unreadable verdicts. The ignored `skraft-config.local.json` records local configuration
confirmation; each new working copy settles its own confirmation.

There is no frontend component or E2E gate yet. Skraft V2 ships the `mocking-microcks-java` skill; external dependencies
are mocked with Microcks by default.
