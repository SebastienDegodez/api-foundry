# Scripts

Scripts the CI and the developers run on the .NET and React code, each with a test or a CI job and a line in this table.
Python scripts use the standard library only (`cd scripts/migration && python3 -m unittest`); Node scripts are tested with `node --test "scripts/migration/*.test.mjs"`.

| Script | Purpose | Output | Test |
|---|---|---|---|
| `mutation-dotnet.sh` | Stryker.NET (MTP runner) on `Foundry.Domain` and `Foundry.Application` against `Foundry.UnitTest`; `mutation_summary.py` gives one combined score (fails under 90 %) and the share of mutants killed by Gherkin scenarios. | `tests/Foundry.UnitTest/StrykerOutput/` | `test_mutation_summary.py` |
