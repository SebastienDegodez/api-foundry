# Migration scripts (Java to .NET + React)

Every pattern repeated twice during the migration becomes a script here, with a test and a line in this table.
Python scripts use the standard library only (`cd scripts/migration && python3 -m unittest`); Node scripts are tested with `node --test "scripts/migration/*.test.mjs"`.

| Script | Purpose | Output | Test |
|---|---|---|---|
| `inventory.py` | Per bounded context: domain/application classes, `.feature` folders, JAX-RS routes, Svelte screens, as a checklist with a summary table. Features and screens are attributed to a context by tables in the script (heuristic). | `docs/migration/inventory.md` | `test_inventory.py` |
| `golden.sh` | Builds the CLI (under `/home/user/wt/heavy.lock`) and freezes the Java `generate` (files, zip entries) and `audit` outputs for the reference contracts; run twice, no diff. See `docs/migration/golden/README.md` for what is not frozen. | `docs/migration/golden/` | run twice and `diff -r` |
| `routes2openapi.py` | Hand-generates an OpenAPI 3.0 skeleton from the JAX-RS resources (no smallrye-openapi in Java). Approximate: loose schemas with the Java DTO name in `x-java-type`, only `200` and `default` responses. Every route is listed. | `docs/migration/foundry-api-java.yaml` | `test_inventory.py` |
| `i18n-sync.mjs` | Checks that the i18n dictionaries (`.properties`, `.json`, `.resx`) hold the same keys, and with `--used <dir>` that every literal `label('ui.…')` key of the front exists. | report | `i18n-sync.test.mjs` |
| `svelte2react.mjs` | Generates the React skeleton (View, ViewModel hook, tests) of a Svelte 5 screen, or with `--lib <module>` ports a `lib/<module>.js` use case and its test to TypeScript. The View converts the markup (`svelte-markup.mjs`): attributes, events, `bind:`, `class:`/`style:`, `{#if}`, `{#each}`, `{@html}`, `label(...)`, script names as `vm.<name>`; `{#await}`, `{#key}`, `{#snippet}`, `{@const}`, `<svelte:…>`, `bind:this`, `use:` and event modifiers stay `TODO port` comments. It parses as TSX, it does not typecheck against the real ViewModel. | `webui/src/…` | `svelte2react.test.mjs` (also covers `svelte-markup.mjs`) |
| `aot-check.sh` | Publishes `Foundry.Api`, `Foundry.Cli` and the dependency spike with Native AOT, fails on any trimming or AOT warning, then runs the spike (`docs/migration/aot-dependencies.md`). | publish folders | CI `dotnet` job |
| `steps2reqnroll.py` | Reads Cucumber Java step definition classes and writes a Reqnroll `[Binding]` class skeleton per Java class (same expressions, PascalCase methods, typed parameters, `PendingStepException` bodies). `steps2reqnroll.py --namespace Foundry.UnitTest.TeamSpace -o dotnet/tests/Foundry.UnitTest/TeamSpace <Steps.java>`; never overwrites without `--force`. | C# binding class | `test_steps2reqnroll.py` |

| `mutation-dotnet.sh` | Stryker.NET (MTP runner) on `Foundry.Domain` and `Foundry.Application` against `Foundry.UnitTest`; `mutation_summary.py` gives one combined score (fails under 90 %) and the share of mutants killed by Gherkin scenarios. Run at the end of each migration epic. | `dotnet/tests/Foundry.UnitTest/StrykerOutput/` | `test_mutation_summary.py` |
