# Agent instructions

## Read first

- Current projects, boundaries, namespace convention and build baseline: **`ARCHITECTURE.md`**.
- Setup, validation and placement of new code: **`CONTRIBUTING.md`**.
- Details of the .NET solution (tests, architecture rules, analyzers, features): `docs/architecture/solution.md`.
- Product requirements: **`docs/PRD.md`** (phase 1), `docs/PRD-portal.md` (phase 2, the portal) and `docs/PRD-access.md`
  (identity, team spaces and access). They are locked (CODEOWNERS); never edit one without an explicit request.
- Target domain model: **`docs/design/domain-model.md`**. It is a proposal: never treat it as built or decided, never cite it as a baseline.
- Decided strategic and tactical design: `docs/architecture/context-map.md`, `docs/architecture/<bounded-context>.md`, `docs/domain/event-model/<feature>/README.md` (indexed by `docs/domain/event-model/<bounded-context>.md`). Decisions: `docs/adr/decisions-index.md`, once the first ADR exists.

## Repository structure

```text
Foundry.slnx                ← .NET solution (Directory.Build.props, Directory.Packages.props, global.json at the root)
src/
  Foundry.Domain/           ← core: model, rules, algorithms (no package, no I/O)
  Foundry.Application/      ← use cases and the interfaces they need, one folder per feature
  Foundry.Infrastructure/   ← adapters (Microcks, forges, parsers, files, AI); message files and JSON schemas in Resources/
  Foundry.Toolkit/          ← support code shared by the adapters and the entry points: messages, settings, lenient JSON, client of a Foundry instance
  Foundry.Api/              ← HTTP host and OTLP receiver: composition root, Native AOT
  Foundry.Cli/              ← `foundry` command line for pipelines: composition root, Native AOT
  Foundry.Analyzers/        ← Roslyn analyzers applied to Foundry.Domain
  Foundry.MigrationFixes/   ← Roslyn source generator of `foundry migrate`, embedded in Infrastructure, run by the person's compiler
  Foundry.SharedKernel.Events/ ← domain events and their publisher port (IDomainEvent, IDomainEventHandler, IDomainEventPublisher): no dependency
tests/
  Foundry.UnitTest/         ← Gherkin features beside their Reqnroll bindings, unit and analyzer tests
  Foundry.IntegrationTest/  ← host, CLI, Testcontainers (Microcks, Keycloak), architecture rules (NetArchTest)
  Foundry.AotCheck/         ← Native AOT check of the dependencies, run by scripts/aot-check.sh
  Resources/                ← shared test data: reference datasets, simulations, team spaces, CLI inputs
webui/                      ← React web component <microcks-foundry> and its standalone shell (rules: webui/AGENTS.md)
deploy/                     ← Native AOT chiseled image (Dockerfile) and Helm chart (helm/foundry)
samples/                    ← runnable samples (docker-compose, rules in its AGENTS.md; kind: the chart on kind)
scripts/                    ← scripts with their tests (AOT gate, i18n-sync)
scripts/mutation/           ← mutation pipeline: Stryker.NET run, memory branch, report merge and summary (with tests)
docs/PRD*.md                ← product requirements: phase 1, portal, access (locked)
docs/design/                ← proposals not yet decided
docs/domain/event-model/    ← one folder per feature, plus one index per bounded context
skraft-config.json          ← Skraft V2 components (.NET and web UI) and gate commands
```

## Commands

| Goal | Command |
| --- | --- |
| Build | `dotnet build Foundry.slnx -c Release` |
| Run all .NET tests (Docker needed) | `dotnet test --solution Foundry.slnx -c Release` |
| Format | `dotnet format Foundry.slnx --exclude-diagnostics IL2026 IL3050` (check: `--verify-no-changes`) |
| Architecture rules only (Docker needed: the shared containers start) | `dotnet test --project tests/Foundry.IntegrationTest -c Release --filter-namespace "Foundry.IntegrationTest.Architecture"` |
| Core mutation gate (Stryker.NET, 90 %): changed files | `bash scripts/mutation/mutation.sh since origin/main` |
| Weekly mutation of Api from the API tests, and second chance for the unit survivors (Stryker.NET, warning under 80 % in mutation-api.yml, Docker) | `bash scripts/mutation/mutation.sh api Foundry.Api` |
| Native AOT gate | `bash scripts/aot-check.sh` |
| Audit and points of Foundry's own API (agents, humans, security) | `dotnet build src/Foundry.Cli -c Release && bash scripts/foundry-api-check.sh dotnet src/Foundry.Cli/bin/Release/*/foundry.dll` |
| Web UI: install, type check, lint, unit tests, build | `npm ci`, `npm run typecheck`, `npm run lint`, `npm test`, `npm run build` in `webui/` |
| Web UI end-to-end (Playwright, Microcks-mocked API) | `npm run e2e` in `webui/` |
| Web UI pixel diff against `origin/main` (Docker needed) | `npm run visual` in `webui/` |

Keep this table and the `commands` block of `skraft-config.json` identical in meaning.

## Toolchain rules

- Use the .NET SDK `global.json` names (it also selects Microsoft Testing Platform); GitHub Actions read it through `setup-dotnet`'s `global-json-file`.
- Set package versions only in `Directory.Packages.props` (central package management); never write a version in a `.csproj` or in documentation. Local tools (Stryker.NET) are pinned in `.config/dotnet-tools.json`.
- Production projects are Native AOT compatible and treat every warning as an error; never suppress a trimming or AOT warning to pass the gate (one exception, closed: [aot-dependencies.md](docs/architecture/aot-dependencies.md#the-one-exception)).
- Use the Node version CI uses for `webui/` (`node-version` in `.github/workflows/ci.yml`).
- Run `dotnet format Foundry.slnx --exclude-diagnostics IL2026 IL3050` before every commit that touches C#; `dotnet format Foundry.slnx --verify-no-changes --exclude-diagnostics IL2026 IL3050` and the tests must pass.
- Never bypass the `.githooks/pre-push` hook.

## Architecture rules

- Never write an ADR for what `ARCHITECTURE.md`, `CONTRIBUTING.md`, this file, `src/AGENTS.md` or the architecture tests already decide; state a new convention in one of these files instead.
- Never add an ASP.NET Core, `Microsoft.Extensions`, adapter, parser or I/O dependency to `Foundry.Domain` or `Foundry.Application`.
- Put adapters only in `Foundry.Infrastructure`. `Foundry.Api` and `Foundry.Cli` reference only `Foundry.Infrastructure` and wire the adapters there. One exception: `KiotaLibrary` is in `Foundry.Cli`, so that the server does not carry that library.
- Add a planned architecture rule to `tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs` together with a counter-example in `CounterExampleTests.cs` (fixture types in `Architecture/Fixtures/`) that fails when the rule is violated.
- When a story makes part of the domain model proposal real, write it to `docs/architecture/` or `docs/domain/event-model/` and remove it from `docs/design/domain-model.md` in the same pull request.
- Organise the event model by feature, never by story: one folder `docs/domain/event-model/<feature>/` named after what the feature does (`declared-errors/`, `team-dictionaries/`), holding its slices for every context it touches in `README.md`. A story extends the folder of its feature or adds a new one, with a row in `docs/domain/event-model/README.md` and in the index `docs/domain/event-model/<bounded-context>.md` of each context it touches. Name slices by what they do; never number them, never head a section with a story number. Keep issue numbers and acceptance criteria only in the folder's `Traceability` table. This overrides the Skraft solution-architect default of one event-model file per bounded context, organised per story.
- Index features, not stories, in `docs/architecture/`: the feature table of `docs/architecture/context-map.md` gets a row per new feature, citing its PRD requirements.

## Code rules

- Before writing C# under `src/`, read `src/AGENTS.md`: use cases, domain services, repositories and gateways, contexts, CQS, visibility and architecture tests. It is the single source of truth for these rules.
- Never add an entry to a known-gaps list of the architecture tests (`UseCaseKnownGaps`); fix the code. These lists only shrink, until they are empty.
  One exception: a new rule may start with the measured list of what already breaks it, when the maintainer chooses to move the existing code gradually. New code never joins it, and the list then only shrinks.

## Every line answers a test

Applies to C# under `src/Foundry.Domain` and `src/Foundry.Application`, on top of the Skraft skill `outside-in-tdd`. Mutation testing checks the
result; it never stands in for these steps.

- Commit the acceptance tests first, alone, as `test(<scope>): …`, with only the stubs they need to compile. Run them before that commit: each
  fails on a business assertion, never on a build or setup error. Never squash or amend this commit on the branch.
- Write only the code a failing test demands. Add no guard, branch or option that no acceptance criterion states.
- Test every path, not only every line: each outcome of a condition, each entry point that reaches the rule, and each caller (a person, a person of
  several teams, a background task with no person).
- Before opening the pull request, prove each addition by removal: take out one rule, branch, guard or call at a time, run the tests of the story,
  then put it back. At least one test must fail. When all stay green, delete the code; add a test only for a rule an acceptance criterion states.
  When the rule is needed but no criterion states it, ask the maintainer.
- Put the bounds of a rule (the limit, just under, just over) and the exact texts it writes in the examples of its scenario.
- Before every pull request, an independent reviewer links each addition and each path it opens to the test that fails without it, and reports one
  without a test as blocking. No feature merges without this review.

## Test placement rules

- Two test projects only: `tests/Foundry.UnitTest` (fast, no container) and `tests/Foundry.IntegrationTest` (entry points, real containers, architecture). Never add a third.
- Gherkin features: beside their Reqnroll bindings in `tests/Foundry.UnitTest/<Feature>/`. A step without binding fails its scenario.
- Host, CLI and container tests: `tests/Foundry.IntegrationTest/<Area>/`; no Gherkin there.
- Web UI: Vitest unit tests beside each file in `webui/src/`; Playwright journeys in `webui/e2e/`.
- Shared reference data (input contracts and expected outputs, simulations, team spaces): `tests/Resources/`; CLI inputs in `tests/Resources/cli/`.
- Keep the Gherkin runner and the mutation configuration; an empty mutation run must fail, unless neither Domain nor Application changed.

## Commit rules

- Write commit messages and pull request titles as Conventional Commits (`feat:`, `fix:`, `docs:`, `ci:`, `deps:`…); git-cliff builds releases from them (`cliff.toml`).
- Cite the PRD requirement (`E1.x`…`E5.x`, `P1.x`…`P6.x`, `A1.x`…`A6.x`) or section for every new aggregate, invariant, command, query or event.

## GitHub Actions rules

- The API contract of Foundry never loses a point nor gains an audit finding: correct `tests/Resources/api/foundry-api.yaml`
  and the API rather than raise a number of `tests/Resources/api/foundry-api-gaps.json`; lower the number of a gap you close (the CI asks for it).
- Any integration test fails when the API answers what this contract does not say: a status, a field, or the reason of a refusal.
  Declare it there, in the same pull request (`ContractWitness`).
- CI targets Linux x86_64 only; never claim another OS or CPU architecture is validated.
- Pin every action to a full commit SHA with the release tag in a trailing comment.
- Never use releases older than `actions/checkout` v7, `actions/setup-dotnet` v6 or `actions/setup-node` v7.
- Keep Dependabot enabled for NuGet, npm (`webui/`) and GitHub Actions.
- Jobs run only when their zone changed (`.github/scripts/changed-zones.sh`): a job that starts reading a new path adds
  it to its zone's pattern, with a case in `changed-zones.test.sh`. Every new job of `ci.yml` goes in the `needs` of
  `CI ok`, the one check to require.
- The .NET tests run in parts (`.github/scripts/test-part.sh`): a namespace no part lists runs in the last one.
