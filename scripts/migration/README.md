# Migration scripts

These scripts help migrate the product from Java to .NET and from Svelte to React; any pattern repeated twice becomes a script here. Run the tests with `node --test "scripts/migration/*.test.mjs"` (Node 22 reads a directory argument as a file).

| Script | What it does |
| --- | --- |
| `i18n-sync.mjs` | Checks that the i18n dictionaries (`.properties`, `.json`, `.resx`) hold the same keys, and with `--used <dir>` that every literal `label('ui.…')` key of the front exists. |
| `svelte2react.mjs` | Generates the React skeleton (View, ViewModel hook, tests) of a Svelte 5 screen, or with `--lib <module>` ports a `lib/<module>.js` use case and its test to TypeScript. |
| `aot-check.sh` | Publishes `Foundry.Api` and `Foundry.Cli` with Native AOT; fails on any trimming or AOT warning. |
| `steps2reqnroll.py` | Reads Cucumber Java step definition classes (`@Given`/`@When`/`@Then`/`@And`/`@But`, Cucumber expressions or regular expressions) and writes a Reqnroll `[Binding]` class per Java class: same expressions, PascalCase method names, typed parameters, bodies throwing `PendingStepException`. `steps2reqnroll.py --namespace Foundry.UnitTest.TeamSpace -o dotnet/tests/Foundry.UnitTest/TeamSpace <Steps.java>`. An existing output file is never overwritten unless `--force`. Test: `python3 -m unittest discover -s scripts/migration` (runs on the `team-space` steps and feature). |
