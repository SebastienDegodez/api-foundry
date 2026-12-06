# Agent instructions

## Read first

- Current modules, boundaries, package convention and build baseline: **`ARCHITECTURE.md`**.
- Setup, validation and placement of new code: **`CONTRIBUTING.md`**.
- Product requirements: **`docs/PRD.md`**. It is locked (CODEOWNERS); never edit it without an explicit request.
- Target domain model: **`docs/design/domain-model.md`**. It is a proposal: never treat it as built or decided, never cite it as a baseline.
- Decided strategic and tactical design: `docs/architecture/context-map.md`, `docs/architecture/<bounded-context>.md`, `docs/domain/event-model/<feature>/README.md` (indexed by `docs/domain/event-model/<bounded-context>.md`). Decisions: `docs/adr/decisions-index.md`, once the first ADR exists.

## Repository structure

```text
foundry-domain/          ← Java-only core: model, rules, algorithms
foundry-application/     ← use cases and ports; executable Gherkin lives in its src/test
foundry-infrastructure/  ← adapters (Microcks, forges, parsers, persistence)
foundry-app/             ← Quarkus composition root + ArchitectureTest
  src/main/docker/       ← container images (native, JVM)
  src/main/helm/foundry/ ← Helm chart of Foundry
foundry-cli/             ← CLI composition root: foundry generate, for pipelines
dotnet/                  ← .NET 10 solution being migrated to (see dotnet/README.md)
  deploy/                ← Native AOT chiseled image (Dockerfile) and Helm chart of the .NET host
webui/                   ← React web component and standalone shell (migration from Svelte)
scripts/migration/       ← reusable migration scripts (svelte2react, i18n-sync…)
samples/                 ← runnable samples (docker-compose: .NET Foundry with Keycloak, Microcks, web UI; kind: the chart on kind)
docs/PRD.md              ← product requirements (locked)
docs/design/             ← proposals not yet decided
docs/domain/event-model/ ← one folder per feature, plus one index per bounded context
scripts/mutation.sh      ← incremental core mutation gate
skraft-config.json       ← Skraft V2 component and gate commands
```

## Commands

| Goal | Command |
| --- | --- |
| Format Java | `mvn spotless:apply` |
| Build and run all tests | `mvn --batch-mode --no-transfer-progress verify` |
| Architecture rules only | `mvn -B -q -pl foundry-app -am -Dtest=ArchitectureTest -Dsurefire.failIfNoSpecifiedTests=false test` |
| Core mutation gate | `bash scripts/mutation.sh` |
| Native executable | `mvn -pl foundry-app -am package -Dnative -Dquarkus.native.container-build=true` |
| .NET build and tests (migration) | `dotnet test --solution dotnet/Foundry.slnx -c Release` |
| .NET Native AOT gate (migration) | `bash scripts/migration/aot-check.sh` |

Keep this table and the `commands` block of `skraft-config.json` identical in meaning.

## Toolchain rules

- Use JDK 21. Keep GitHub Actions `setup-java` aligned with `maven.compiler.release` in the root `pom.xml`.
- Change the Quarkus version only through `quarkus.platform.version` in the root `pom.xml`; never write the version number in documentation.
- Use Maven 3.9 or later.
- Run `mvn spotless:apply` before every commit that touches Java; `mvn spotless:check` and `mvn verify` must pass.
- Never bypass the `.githooks/pre-push` hook.

## Architecture rules

- Never write an ADR for what `ARCHITECTURE.md`, `CONTRIBUTING.md`, this file or `ArchitectureTest` already decides; state a new convention in one of these files instead.
- Never add a Quarkus, adapter or parser dependency to `foundry-domain` or `foundry-application`.
- Put adapters only in `foundry-infrastructure`; wire them only in `foundry-app` or `foundry-cli`.
- Add a planned architecture rule to `ArchitectureTest` together with a counter-example test that fails when the rule is violated.
- When a story makes part of the domain model proposal real, write it to `docs/architecture/` or `docs/domain/event-model/` and remove it from `docs/design/domain-model.md` in the same pull request.
- Organise the event model by feature, never by story: one folder `docs/domain/event-model/<feature>/` named after what the feature does (`declared-errors/`, `team-dictionaries/`), holding its slices for every context it touches in `README.md`. A story extends the folder of its feature or adds a new one, with a row in `docs/domain/event-model/README.md` and in the index `docs/domain/event-model/<bounded-context>.md` of each context it touches. Name slices by what they do; never number them, never head a section with a story number. Keep issue numbers and acceptance criteria only in the folder's `Traceability` table. This overrides the Skraft solution-architect default of one event-model file per bounded context, organised per story.
- Index features, not stories, in `docs/architecture/`: the feature table of `docs/architecture/context-map.md` gets a row per new feature, citing its PRD requirements.

## Test placement rules

- Unit tests: `*Test`, run by Surefire. Integration tests: `*IT`, run by Failsafe during `mvn verify`.
- Gherkin features: beside their Reqnroll bindings in `dotnet/tests/Foundry.UnitTest/<Feature>/`; those not ported yet in `dotnet/features-to-port/<name>/` (move them in with `git mv` when their story binds them).
- Gherkin bindings: `foundry-application/src/test/java/io/github/qa/foundry/application/feature/<name>/`.
- End-to-end journeys through the web page: `*IT` in `foundry-app`, driving a browser with Playwright through its Quarkus extension.
- Reference datasets (an input contract and its expected output files): `src/test/resources/reference/<dataset>/` of the module whose test reads them.
- Never add Cucumber or JUnit outside test scope.
- Keep the Gherkin runner and the mutation configuration; an empty mutation run must fail.

## Commit rules

- Write commit messages and pull request titles as Conventional Commits (`feat:`, `fix:`, `docs:`, `ci:`, `deps:`…); git-cliff builds releases from them (`cliff.toml`).
- Cite the PRD requirement (`E1.x`…`E5.x`) or section for every new aggregate, invariant, command, query or event.

## GitHub Actions rules

- CI targets Linux x86_64 only; never claim another OS or CPU architecture is validated.
- Pin every action to a full commit SHA with the release tag in a trailing comment.
- Never use releases older than `actions/checkout` v7, `actions/setup-java` v6 or `actions/upload-artifact` v7.
- Keep Dependabot enabled for Maven and GitHub Actions.
