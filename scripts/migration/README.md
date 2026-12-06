# Migration scripts (Java to .NET + React)

The Java and Svelte sources are gone, and so are the tools that read them (Java to C#, Cucumber steps to Reqnroll, Svelte to React, inventory, closure): they stay in the git history, their lessons in `docs/migration/lessons/`. What is left works on the .NET and React code.

Every pattern repeated twice during the migration becomes a script here, with a test and a line in this table.
Python scripts use the standard library only (`cd scripts/migration && python3 -m unittest`); Node scripts are tested with `node --test "scripts/migration/*.test.mjs"`.

| Script | Purpose | Output | Test |
|---|---|---|---|
| `parity-contract.sh` | Microcks (Testcontainers) imports `foundry-api-java.yaml` with the requests of `docs/migration/parity/foundry-api-examples.yaml` and tests the .NET host on a real port (OpenAPI schema runner, status of the example) on the operations of `docs/migration/parity/ported-operations.txt` (one line and one example more with each story that ports a route). `--no-build` skips the build. | test result | `ParityContractTest` (Foundry.IntegrationTest, CI `dotnet` job) |
| `i18n-sync.mjs` | Checks that the i18n dictionaries (`.properties`, `.json`, `.resx`) hold the same keys, and with `--used <dir>` that every literal `label('ui.…')` key of the front exists. | report | `i18n-sync.test.mjs` |
| `aot-check.sh` | Publishes `Foundry.Api`, `Foundry.Cli` and the dependency spike with Native AOT, fails on any trimming or AOT warning, then runs the spike (`docs/migration/aot-dependencies.md`). | publish folders | CI `dotnet` job |
| `mutation-dotnet.sh` | Stryker.NET (MTP runner) on `Foundry.Domain` and `Foundry.Application` against `Foundry.UnitTest`; `mutation_summary.py` gives one combined score (fails under 90 %) and the share of mutants killed by Gherkin scenarios. Run at the end of each migration epic. | `tests/Foundry.UnitTest/StrykerOutput/` | `test_mutation_summary.py` |
| `layout.py` | Classifies every `.cs` of `Foundry.Domain` (root: aggregates, their ids, `I*`; `Entities/`, `ValueObjects/`, `Exceptions/`, `Services/`) and `Foundry.Application` (one `<UseCase>/` folder holding the use case, its `*Query`/`*Command` and the `*ViewModel` only it uses; ports, exceptions, shared helpers stay at the folder root; `Shared/<X>` follows the same rule). Dry run prints a table (`--format md` gives the grouped plan with a low-confidence list); `--apply` runs `git mv` only, idempotent. Namespaces do not change. Manual decisions go in `layout-overrides.txt` (`path -> target`). Heuristic: it reads declarations, not behaviour. | table or Markdown plan; moved files | `test_layout.py` (fixtures in `testdata/layout/`) |
