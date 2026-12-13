# Agent instructions

## Read first

- Current projects, boundaries, namespace convention and build baseline: **`ARCHITECTURE.md`**.
- Setup, validation and placement of new code: **`CONTRIBUTING.md`**.
- Details of the .NET solution (tests, architecture rules, analyzers, features): `docs/architecture/solution.md`.
- Product requirements: **`docs/PRD.md`**. It is locked (CODEOWNERS); never edit it without an explicit request.
- Target domain model: **`docs/design/domain-model.md`**. It is a proposal: never treat it as built or decided, never cite it as a baseline.
- Decided strategic and tactical design: `docs/architecture/context-map.md`, `docs/architecture/<bounded-context>.md`, `docs/domain/event-model/<feature>/README.md` (indexed by `docs/domain/event-model/<bounded-context>.md`). Decisions: `docs/adr/decisions-index.md`, once the first ADR exists.

## Repository structure

```text
Foundry.slnx                ← .NET solution (Directory.Build.props, Directory.Packages.props, global.json at the root)
src/
  Foundry.Domain/           ← core: model, rules, algorithms (no package, no I/O)
  Foundry.Application/      ← use cases and the interfaces they need, one folder per feature
  Foundry.Infrastructure/   ← adapters (Microcks, forges, parsers, files, AI); message files and JSON schemas in Resources/
  Foundry.Api/              ← HTTP host and OTLP receiver: composition root, Native AOT
  Foundry.Cli/              ← `foundry` command line for pipelines: composition root, Native AOT
  Foundry.Analyzers/        ← Roslyn analyzers applied to Foundry.Domain
tests/
  Foundry.UnitTest/         ← Gherkin features beside their Reqnroll bindings, unit and analyzer tests
  Foundry.IntegrationTest/  ← host, CLI, Testcontainers (Microcks, Keycloak), architecture rules (NetArchTest)
  Resources/                ← shared test data: reference datasets, simulations, team spaces, CLI inputs
webui/                      ← React web component <microcks-foundry> and its standalone shell (rules: webui/AGENTS.md)
deploy/                     ← Native AOT chiseled image (Dockerfile) and Helm chart (helm/foundry)
samples/                    ← runnable samples (docker-compose, rules in its AGENTS.md; kind: the chart on kind)
spikes/AotDependencies/     ← Native AOT check of the dependencies, run by scripts/aot-check.sh
scripts/                    ← scripts with their tests (AOT gate, i18n-sync)
scripts/mutation/           ← mutation pipeline: Stryker.NET run, memory branch, report merge and summary (with tests)
docs/PRD.md                 ← product requirements (locked)
docs/design/                ← proposals not yet decided
docs/domain/event-model/    ← one folder per feature, plus one index per bounded context
skraft-config.json          ← Skraft V2 component and gate commands
```

## Commands

| Goal | Command |
| --- | --- |
| Build | `dotnet build Foundry.slnx -c Release` |
| Run all .NET tests (Docker needed) | `dotnet test --solution Foundry.slnx -c Release` |
| Format | `dotnet format Foundry.slnx` (check: `--verify-no-changes`) |
| Architecture rules only (Docker needed: the shared containers start) | `dotnet test --project tests/Foundry.IntegrationTest -c Release --filter-namespace "Foundry.IntegrationTest.Architecture"` |
| Core mutation gate (Stryker.NET, 90 %): changed files / complete run | `bash scripts/mutation/mutation.sh since origin/main` / `bash scripts/mutation/mutation.sh full` |
| Core mutation from the API tests (Stryker.NET, gate in mutation-api.yml, Docker) | `bash scripts/mutation/mutation.sh api` |
| Native AOT gate | `bash scripts/aot-check.sh` |
| Web UI: install, type check, lint, unit tests, build | `npm ci`, `npm run typecheck`, `npm run lint`, `npm test`, `npm run build` in `webui/` |
| Web UI end-to-end (Playwright, Microcks-mocked API) | `npm run e2e` in `webui/` |
| Web UI pixel diff against `origin/main` (Docker needed) | `npm run visual` in `webui/` |

Keep this table and the `commands` block of `skraft-config.json` identical in meaning.

## Toolchain rules

- Use the .NET SDK `global.json` names (it also selects Microsoft Testing Platform); GitHub Actions read it through `setup-dotnet`'s `global-json-file`.
- Set package versions only in `Directory.Packages.props` (central package management); never write a version in a `.csproj` or in documentation. Local tools (Stryker.NET) are pinned in `.config/dotnet-tools.json`.
- Production projects are Native AOT compatible and treat every warning as an error; never suppress a trimming or AOT warning to pass the gate.
- Use the Node version CI uses for `webui/` (`node-version` in `.github/workflows/ci.yml`).
- Run `dotnet format Foundry.slnx` before every commit that touches C#; `dotnet format Foundry.slnx --verify-no-changes` and the tests must pass.
- Never bypass the `.githooks/pre-push` hook.

## Architecture rules

- Never write an ADR for what `ARCHITECTURE.md`, `CONTRIBUTING.md`, this file or the architecture tests already decide; state a new convention in one of these files instead.
- Never add an ASP.NET Core, `Microsoft.Extensions`, adapter, parser or I/O dependency to `Foundry.Domain` or `Foundry.Application`.
- Put adapters only in `Foundry.Infrastructure`. `Foundry.Api` and `Foundry.Cli` reference only `Foundry.Infrastructure` and wire the adapters there.
- Add a planned architecture rule to `tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs` together with a counter-example in `CounterExampleTests.cs` (fixture types in `Architecture/Fixtures/`) that fails when the rule is violated.
- When a story makes part of the domain model proposal real, write it to `docs/architecture/` or `docs/domain/event-model/` and remove it from `docs/design/domain-model.md` in the same pull request.
- Organise the event model by feature, never by story: one folder `docs/domain/event-model/<feature>/` named after what the feature does (`declared-errors/`, `team-dictionaries/`), holding its slices for every context it touches in `README.md`. A story extends the folder of its feature or adds a new one, with a row in `docs/domain/event-model/README.md` and in the index `docs/domain/event-model/<bounded-context>.md` of each context it touches. Name slices by what they do; never number them, never head a section with a story number. Keep issue numbers and acceptance criteria only in the folder's `Traceability` table. This overrides the Skraft solution-architect default of one event-model file per bounded context, organised per story.
- Index features, not stories, in `docs/architecture/`: the feature table of `docs/architecture/context-map.md` gets a row per new feature, citing its PRD requirements.

## Use case rules

The reference text is `.github/instructions/architecture.instructions.md`; these lines apply it.

- A use case is one intent: one command or one query.
- Each use case is independent of every other: it never depends on another use case, directly, through `new`, or indirectly (through a service, a port or an adapter that calls one). No exception.
- An Infrastructure adapter never depends on a use case; Infrastructure only registers use cases, and only `Foundry.Api` and `Foundry.Cli` call them.
- Chain steps in the entry point (`Foundry.Api`, `Foundry.Cli`), or in an orchestrating use case that depends only on ports and application services.
- Share logic between use cases through the Domain (aggregate, value object, domain service, domain event) or an application service that is not a use case; never through another use case.
- Keep Application thin: coordination, transaction, ports. Put every business rule, including every rule that refuses or ignores a command (bound, repetition, state), in a Domain type.
- Put each use case in its own folder `src/Foundry.Application/<Feature>/<UseCase>/`, with its command or query and the view models only it returns; never in `Shared/`.
- Name a class `*UseCase` only when an entry point calls it.
- Never rebuild a domain value by reading a view model; read domain types.

## Context integration rules

- An upstream context publishes a `<Context>.Contracts` project (Open Host Service and Published Language): queries, DTOs and published events only, no domain entity, no outgoing dependency.
- A downstream context reads another one only through a port it declares in its own Application, in its own language, with only the methods it calls and no `Gateway` suffix; its Infrastructure adapter calls the upstream `Contracts` and translates (Anti-Corruption Layer).
- Never reach from another context an upstream use case, gateway, repository, table or `internal` type.
- Make every type of a context `internal`, except its `Contracts`. Wire each context in the host with one `Add<Context>Module()` method.
- End with `Gateway` every Application interface whose adapter reaches the outside (Microcks, a forge, `.foundry/`, AI providers, OTLP, HAR, files); never a consumer port.
- Place a repository by what it holds: the repository that loads and saves an aggregate (`IProposalRepository`) goes in Domain, beside its aggregate; a read or query port only a use case calls goes in Application, in its feature. Give each one an XML remark that says why it sits there.

## CQS rules

- A query has no side effect. A command changes only its own context and one aggregate per transaction; it references other aggregates by identity.
- A command receives its identifier and returns nothing; the client or the API service provides its `Guid`, and the API service calls the command use case, then the query use case to answer.
- Another context reacts to a command only through a domain event and its own handler, eventually consistent; never through a direct call.
- An effect that may fail without refusing the command is a domain event: the aggregate returns it, the use case publishes it after the save through the in-process dispatcher of `Foundry.SharedKernel.Events`; a failing handler is logged and the command is not undone.
- Never add MediatR, a command bus or a query bus. Register every domain event handler explicitly, without reflection.
- A decision journal is not an aggregate by default: its adapter checks the bound under the journal's lock; a short overrun under concurrency is tolerated, the next entry is refused.

## Design guard rules

- Give every constructor at most six parameters, and a use case at most five (architecture test). Over the bound, extract a domain service, an application service or a consumer port.
- Apply Object Calisthenics strictly in `Foundry.Domain`: at most two instance fields, no `else`, one level of indentation, first-class collections, wrapped primitives, no abbreviation.
- Keep in `tests/Foundry.IntegrationTest/Architecture/`: no `*UseCase` references another `*UseCase`, even transitively; Domain references only itself; Application never references Infrastructure; a context references another one only through its `*.Contracts`; a `*.Contracts` references no other project.
- Never add an entry to a known-gaps list of the architecture tests (`UseCaseKnownGaps`); fix the code. These lists only shrink, until they are empty.
- Write the acceptance test of a use case first, then the code that makes it pass.
- Move a type to its folder with `git mv` only.

## Test placement rules

- Two test projects only: `tests/Foundry.UnitTest` (fast, no container) and `tests/Foundry.IntegrationTest` (entry points, real containers, architecture). Never add a third.
- Gherkin features: beside their Reqnroll bindings in `tests/Foundry.UnitTest/<Feature>/`. A step without binding fails its scenario.
- Host, CLI and container tests: `tests/Foundry.IntegrationTest/<Area>/`; no Gherkin there.
- Web UI: Vitest unit tests beside each file in `webui/src/`; Playwright journeys in `webui/e2e/`.
- Shared reference data (input contracts and expected outputs, simulations, team spaces): `tests/Resources/`; CLI inputs in `tests/Resources/cli/`.
- Keep the Gherkin runner and the mutation configuration; an empty mutation run must fail.

## Commit rules

- Write commit messages and pull request titles as Conventional Commits (`feat:`, `fix:`, `docs:`, `ci:`, `deps:`…); git-cliff builds releases from them (`cliff.toml`).
- Cite the PRD requirement (`E1.x`…`E5.x`) or section for every new aggregate, invariant, command, query or event.

## GitHub Actions rules

- CI targets Linux x86_64 only; never claim another OS or CPU architecture is validated.
- Pin every action to a full commit SHA with the release tag in a trailing comment.
- Never use releases older than `actions/checkout` v7, `actions/setup-dotnet` v6 or `actions/setup-node` v7.
- Keep Dependabot enabled for NuGet, npm (`webui/`) and GitHub Actions.
- Jobs run only when their zone changed (`.github/scripts/changed-zones.sh`): a job that starts reading a new path adds
  it to its zone's pattern, with a case in `changed-zones.test.sh`. Every new job of `ci.yml` goes in the `needs` of
  `CI ok`, the one check to require.
