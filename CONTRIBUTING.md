# Contributing

Changes should preserve the dependency direction described in [ARCHITECTURE.md](ARCHITECTURE.md). Open or reference an issue for non-trivial work, and include the relevant issue in the pull request.

## Requirements

- The .NET SDK named in `global.json` (it also selects Microsoft Testing Platform for `dotnet test`)
- Node, the version CI uses for `webui/` (`node-version` in `.github/workflows/ci.yml`)
- Docker, for the integration tests (Testcontainers), the image and the samples
- Kiota in the `PATH`, at the version `.config/dotnet-tools.json` pins, for the tests of `foundry client generate` and `foundry migrate`:
  `dotnet tool install --global Microsoft.OpenApi.Kiota --version <that version>` (CI installs it the same way)
  The proofs of Kiota on order-api-1.3 and on the hostile contract (their own Microcks; Native AOT for .NET, a
  container of each language for Python and Java) run apart, in the CI job « Kiota proof » of each language:
  `dotnet test --project tests/Foundry.IntegrationTest -c Release --filter-trait "Proves=python"` (or `csharp`, `java`);
  the clients of the other languages, only compiled or loaded, in the job « Kiota client »: `--filter-trait "Compiles=go"`;
  the .NET job leaves them out.

Activate the repository's Git hooks once after checkout:

```shell
git config core.hooksPath .githooks
```

`pre-push` runs `dotnet format Foundry.slnx --verify-no-changes --exclude-diagnostics IL2026 IL3050`; never bypass it.

## Validate changes

Format C# sources before committing (`.editorconfig` holds the rules), then build and test:

```shell
dotnet format Foundry.slnx --exclude-diagnostics IL2026 IL3050
dotnet build Foundry.slnx -c Release
dotnet test --solution Foundry.slnx -c Release
```

`dotnet format` reads Map calls without the replacement the ASP.NET Core Request Delegate Generator makes at build time; the build and the Native AOT job still refuse both warnings.

Production projects are Native AOT compatible and every warning is an error. Check that the entry points still publish
with Native AOT, without a trimming or AOT warning, and run the Native AOT check (`tests/Foundry.AotCheck`):

```shell
bash scripts/aot-check.sh
```

Run the architecture rules alone (NetArchTest; the test project's shared containers start, so Docker is needed):

```shell
dotnet test --project tests/Foundry.IntegrationTest -c Release --filter-namespace "Foundry.IntegrationTest.Architecture"
```

Run the core mutation gate (Stryker.NET, pinned in `.config/dotnet-tools.json`, on `Foundry.Domain` and
`Foundry.Application` through `Foundry.UnitTest`, one combined score; it fails under 90 %). On a branch, mutate only
the files changed since `main`, as the `Mutation` workflow does on a pull request:

```shell
bash scripts/mutation/mutation.sh since origin/main
```

In CI (`.github/workflows/mutation.yml`), the report of `main` is kept on the `memory` branch with the commit it was
made on (`scripts/mutation/memory.sh`). Dependabot pull requests skip mutation testing. Other pull requests mutate
only the files they change (`--since`, gate 90 %), with only the tests that cover the change
(`scripts/mutation/useful_tests.py`), and merge the result with the report
(`scripts/mutation/merge.py`): the complete score of Domain + Application must stay at 80 % or more. A push that
leaves that code and its tests as they were keeps the last green result (`.github/scripts/mutation-key.sh`). On `main`,
Stryker does not run: the report takes the results of the merged pull requests (`scripts/mutation/adopt.py`). The
complete run, which tests every mutant again, runs every Sunday when the code changed, or by hand, in jobs side by side:
one for each bounded context, its use cases and its model together, or several when many tests cover it
(`scripts/mutation/parts.py`).

The CI runs the .NET tests in parts, side by side (`.github/scripts/test-part.sh`). On `main`, nothing is built or tested
again when the pull request passed on exactly the same files (`.github/scripts/tested-run.sh`): only the SonarQube Cloud
analysis and the Kiota proof run.

Code coverage: `.github/workflows/ci.yml` collects it in each part (`tests/coverage.config`, production assemblies only);
the `coverage` job merges the parts and fails under 80 % of the lines. The `sonar` job sends it to SonarQube Cloud (project `api-foundry`), with the
lcov of the web UI (`npm run test:coverage`), in one analysis of the repository, `samples/` left out; its quality gate asks 80 % of coverage
on the new code and fails `CI ok`. On `main`, a zone that did not change reuses its last report (`memory` branch,
`coverage-dotnet/` and `coverage-webui/`). Token: GitHub OIDC (`sonarqube-auth-action`), else the `SONAR_TOKEN` secret (organisation: variable
`SONAR_ORGANIZATION`, `sebastiendegodez` by default).

Keep the Gherkin runner and the mutation configuration: an empty mutation run must fail, unless neither Domain nor Application changed.

Work on the web UI in `webui/`:

```shell
npm ci
npm run typecheck && npm run lint && npm test && npm run build
npm run e2e    # Playwright journeys against a Microcks-mocked API (e2e/foundry-api.yaml); Docker needed
npm run visual # pixel diff of every screen against origin/main (light, dark, 1280, 1440); Docker needed
```

### Tests

There are two test projects, never more:

- `tests/Foundry.UnitTest`: the use cases through Gherkin (Reqnroll), each `.feature` beside its bindings in
  `<Feature>/`, plus unit tests and the analyzer tests. No container. A step without binding fails its scenario.
- `tests/Foundry.IntegrationTest`: the HTTP host (`Api/`), the command line (`Cli/`), the real Microcks and Keycloak
  (`Containers/`, Testcontainers), the forges, traffic and AI adapters against simulations, and the architecture rules
  (`Architecture/`). No Gherkin.

Shared test data lives in `tests/Resources/`: reference datasets (an input contract and its expected output files) in
`reference/<dataset>/`, the simulations Microcks serves (`github/`, `azure-devops/`, `openai/`…), the team folders in
`team-spaces/`, the command line's inputs in `cli/`. A mismatch with a reference output shows the diff.

The integration tests start ONE Microcks and ONE Keycloak per run (`Containers/SharedInfrastructure`, an assembly
fixture), not one per test class. Tests that import into the shared Microcks run one after the other in its collection,
and import their contract again right before they call its mocks, since an import replaces the API of the same name and
version. To simulate an external system, put its description, its `APIExamples` and its `APIMetadata` (JS dispatchers)
under `tests/Resources/<system>/`, with a service name and version no other test uses. Latency guards carry the trait
`Category=Timing`. More in [docs/architecture/solution.md](docs/architecture/solution.md).

### Run locally

Run the HTTP host (port 8080, OTLP on 4318 and 4317) against an OIDC provider whose tokens carry a `groups` claim
listing the caller's team spaces, and a directory holding one `<team space>/.foundry/` folder per team space
([context-map.md](docs/architecture/context-map.md#team-spaces-and-identity)). Settings are read as `foundry.*` keys or
the matching environment variables:

```shell
export FOUNDRY_OIDC_AUTH_SERVER_URL=https://idp.example.com/realms/foundry
export FOUNDRY_OIDC_AUDIENCE=microcks-foundry   # the default: tokens must name Foundry in aud (Keycloak: an Audience mapper)
export FOUNDRY_TEAM_SPACES_DIRECTORY=/srv/foundry/team-spaces
export FOUNDRY_DECISIONS_DIRECTORY=/var/lib/foundry/decisions   # the decision journal, writable
# Optional: people signed in to the web page, by a client whose redirect URI is <address of the page>/bff/callback
export FOUNDRY_BFF_CLIENT_ID=foundry-bff
export FOUNDRY_BFF_CLIENT_KEY_FILE=/srv/foundry/bff-client.pem   # its RSA private key, the public half given to the provider
export FOUNDRY_BFF_COOKIE_KEY_FILE=/srv/foundry/bff-cookie.key   # openssl rand -base64 64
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
export FOUNDRY_AZURE_DEVOPS_PIPELINES_ISSUER=https://vstoken.dev.azure.com   # the default; a simulated one: http://localhost:<port>
# Optional: traffic of a team's OpenTelemetry Collector (E2.1, E2.7), with a team token
export FOUNDRY_TRAFFIC_TOKENS_PATH=/srv/foundry/traffic-tokens   # one <team space>=<token> line each; unset, all refused
export FOUNDRY_OTLP_ENDPOINT=https://foundry.example.com:4318   # what the Sources screen tells a Collector to export to
# Optional: an OpenAI-compatible endpoint as AI engine of the listed team spaces (GitHub Copilot CLI: FOUNDRY_AI_COPILOT_CLI_*)
export FOUNDRY_AI_OPENAI_URL=https://ai.example.com/v1
export FOUNDRY_AI_OPENAI_MODEL=gpt-4o-mini
export FOUNDRY_AI_OPENAI_SPACES=payments-team   # comma separated, * for all
export FOUNDRY_AI_OPENAI_KEY_PATH=/srv/foundry/openai-key
dotnet run --project src/Foundry.Api -c Release
```

The web page then runs from `webui/` with `npm run dev`, which proxies `/api` and `/bff` to the host (`FOUNDRY_API`, default
`http://localhost:8080`). For the whole stack on a laptop (Keycloak, Microcks, web page, smoke test), use
[samples/docker-compose](samples/docker-compose/README.md).

Tests need neither an OIDC provider nor a team directory: they use test identities and the team folders of
`tests/Resources/team-spaces/`.

Run the command line on a contract, from a folder holding the team space's `.foundry/` (its seed at least); the exit
code is `0` when the artefacts are valid, `2` when a check fails, `64` on a usage error, `1` when the generation cannot run:

```shell
dotnet run --project src/Foundry.Cli -c Release -- generate --contract openapi.yaml --out zip --output-directory build/foundry
# An API already imported in Microcks (read-only, as the server reads it)
dotnet run --project src/Foundry.Cli -c Release -- generate --contract "microcks:Order API:1.0" --microcks-url http://localhost:8585
# Audit a contract and write its SARIF report for code review (exit code 2 when a finding is an error)
dotnet run --project src/Foundry.Cli -c Release -- audit --contract openapi.yaml --sarif openapi.sarif
```

The published binary is `foundry`: `dotnet publish src/Foundry.Cli -c Release -r linux-x64 -o out/foundry-cli`
(Native AOT builds for the machine's own OS and architecture).

### Image and chart

Build the image and lint the chart (Helm 3):

```shell
docker build --file deploy/Dockerfile --target api --tag foundry:dev .
helm lint --strict deploy/helm/foundry --set oidc.authServerUrl=https://sso.example/realms/foundry \
  --set decisions.volume.persistentVolumeClaim.claimName=foundry-decisions
```

`samples/kind/install.sh` builds the image, installs the chart on a kind cluster beside Keycloak and Microcks and runs
the smoke test; CI runs it in the `Install on kind` job when what it deploys changed. CI builds Linux x86_64 only.

## Where code belongs

Find the bounded context first in the [context map](docs/architecture/context-map.md) (or, for a context not decided yet, in the [domain model proposal](docs/design/domain-model.md)), then the layer. Namespaces follow `Foundry.<Layer>.<Context>`, one per context whatever the folders; for example, the `Proposal` aggregate lives in `Foundry.Domain.Proposal` (`src/Foundry.Domain/Proposal/`) and its use cases in `Foundry.Application.Proposal` (`src/Foundry.Application/Proposal/<UseCase>/`). The folder layout is in [ARCHITECTURE.md](ARCHITECTURE.md#folder-layout-of-the-core).

| You are adding | Put it in | Rules |
| --- | --- | --- |
| Aggregate | `src/Foundry.Domain/<Context>/` | Only to protect a transactional invariant cited from the PRD; otherwise use a value object or a domain service. Reference other aggregates by identity (`ManagedApiId`), never by object. Keep `TeamSpaceId` on every aggregate. Sealed. |
| Value object | `src/Foundry.Domain/<Context>/ValueObjects/`, or `SharedKernel/` if every context needs it | Immutable `record`; validate in the constructor so an invalid instance cannot exist. |
| Domain service, algorithm | `src/Foundry.Domain/<Context>/Services/`, or `Design/` for catalog algorithms | Pure and deterministic: no clock, randomness, I/O, or framework. Take the seed and time as inputs. |
| Domain event | `src/Foundry.Domain/<Context>/` | Past tense, immutable `record`, carries identities only. |
| Use case (command or query) | `src/Foundry.Application/<Context>/<UseCase>/`, with its command or query and its view model | One command changes one aggregate. A query reads the repository; add a projection only for cross-context or high-volume reads. |
| Interface to the outside | `src/Foundry.Application/<Context>/` (or the Domain context when an aggregate receives it) | Domain language, no external type in its signature; ends with `Gateway` when it reaches the outside. |
| Contract used by another context | `src/Foundry.Application/<Context>/Published/` | The only place other contexts may call; the downstream context reaches it through a port of its own and an internal adapter ([src/AGENTS.md](src/AGENTS.md) §5). |
| Adapter | `src/Foundry.Infrastructure/<Technology or context>/` | Translates external models at the boundary (anticorruption layer). |
| HTTP route, CLI command | `src/Foundry.Api/<Feature>/`, `src/Foundry.Cli/` | Translate input into a command or query; no business rule. Every action of the web page has its `foundry` command (E5.4). |
| Health probe | `src/Foundry.Api/Probes.cs` | Liveness and readiness depend on Foundry alone; a dependency such as Microcks is reported, never a reason to take Foundry out of service. |
| Container image, Helm chart | `deploy/Dockerfile`, `deploy/helm/foundry/` | Values name existing Secrets, never hold a secret value; resources are always bounded. Installed on kind by `samples/kind/install.sh`. |
| Web component `<microcks-foundry>` | `webui/src/` (React, TypeScript, Vite) | View → ViewModel hook `useXxxViewModel` → use case (`src/<feature>/application/`, or `src/shared/application/`) → port `FoundryApi` (`src/shared/application/FoundryApi.ts`) ← HTTP adapter (`src/shared/infrastructure/`); the View holds no logic and no business rule. One screen per mock-up of PRD §19, its zones in the mock-up's order. Vitest unit tests beside each file; Playwright journeys in `webui/e2e/` against a Microcks-mocked API (`e2e/foundry-api.yaml`). |
| Reusable scripts | `scripts/` | One script per pattern repeated twice, with a test (`python3 -m unittest` or `node --test`) and a README row. |
| User-facing text | `src/Foundry.Infrastructure/Resources/i18n/`: `messages.properties` (English) and `messages_fr.properties` (French) for the host, `cli-messages.properties` and `cli-messages_fr.properties` for the command line | The core returns a reason and its parameters, never text; the entry point picks the message (E1.21). Both languages hold the same keys, checked by a test. Web page labels are keys `ui.*`, served by `GET /api/messages`; a refusal is an RFC 9457 problem (`application/problem+json`) whose `detail` is its message, with its `reason` and `parameters` as extension members, and a check its `check` code and its findings' `reason`, `path` and `detail`, so the page writes them again from `ui.refusal.<reason>`, `ui.preview.check.<code>` and `ui.preview.finding.<reason>` when the person changes language. A person's language is the one they chose, sent as `Accept-Language` (first supported, English otherwise); a pull request's language is its team space's. Artefacts are never translated (§11 Langues). |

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
- Test domain rules without mocks. Test use cases with in-memory implementations of their interfaces. Simulate external systems (GitHub, Azure DevOps, LLM) with Microcks (PRD §11).
- Generation code must stay reproducible: the same inputs and seed produce the same bytes. Add a reference-output test for any new algorithm.
- When adding an architecture rule, add a counter-example test proving it fails on a violation.

## Plugins

The built-in design-technique algorithms implement `Foundry.Domain.Design.IDesignAlgorithm` and are declared, in order, by `Foundry.Infrastructure/Plugin/RegisteredAlgorithmDeclarations`: a Native AOT binary has no type scan, so a new built-in algorithm is added there. An enterprise algorithm implements the same interface and is registered by the host that composes Foundry, after the built-in ones; the binary must be rebuilt. Two algorithms with the same identifier and version stop Foundry at startup. An algorithm must be deterministic.

## Pull requests and dependencies

- Pull requests must pass the GitHub Actions build, tests (architecture tests included), Native AOT gate and web UI checks.
- Pin GitHub Actions to full commit SHAs and retain the upstream version in a comment for Dependabot.
- Dependabot manages NuGet (`Directory.Packages.props`), npm (`webui/`) and GitHub Actions version updates. Keep the configured minimum action releases aligned with [AGENTS.md](AGENTS.md).

## Skraft

`skraft-config.json` (Skraft V2 format) defines the repository's two components (`foundry` for .NET, `webui` for the React interface), their gate commands and publication consent.
Agent models use the plugin's standard tiers, except review lenses: the `reviewer` role runs on the `standard`
tier because economy-tier lenses repeatedly produced unreadable verdicts. The ignored `skraft-config.local.json` records local configuration
confirmation; each new working copy settles its own confirmation. External dependencies are mocked with Microcks by default.
