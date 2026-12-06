# Scripts

Scripts the CI and the developers run on the .NET and React code, each with a test or a CI job and a line in this table.
Python scripts use the standard library only (`cd scripts/migration && python3 -m unittest`); Node scripts are tested with `node --test "scripts/migration/*.test.mjs"`.

| Script | Purpose | Output | Test |
|---|---|---|---|
| `i18n-sync.mjs` | Checks that the i18n dictionaries (`.properties`, `.json`, `.resx`) hold the same keys, and with `--used <dir>` that every literal `label('ui.…')` key of the front exists. | report | `i18n-sync.test.mjs` |
| `aot-check.sh` | Publishes `Foundry.Api`, `Foundry.Cli` and the dependency spike with Native AOT, fails on any trimming or AOT warning, then runs the spike (`docs/architecture/aot-dependencies.md`). | publish folders | CI `dotnet` job |
| `mutation-dotnet.sh` | Stryker.NET (MTP runner) on `Foundry.Domain` and `Foundry.Application` against `Foundry.UnitTest`; `mutation_summary.py` gives one combined score (fails under 90 %) and the share of mutants killed by Gherkin scenarios. | `tests/Foundry.UnitTest/StrykerOutput/` | `test_mutation_summary.py` |
