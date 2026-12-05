# Migration scripts

Small reusable tools for the Java/Svelte to .NET/React migration. Each one has a test on a real case.

| Script | What it does |
| --- | --- |
| `aot-check.sh` | Publishes `Foundry.Host` and `Foundry.Cli` with Native AOT; fails on any trimming or AOT warning. |
| `steps2reqnroll.py` | Reads Cucumber Java step definition classes (`@Given`/`@When`/`@Then`/`@And`/`@But`, Cucumber expressions or regular expressions) and writes a Reqnroll `[Binding]` class per Java class: same expressions, PascalCase method names, typed parameters, bodies throwing `PendingStepException`. `steps2reqnroll.py --namespace Foundry.Application.Tests.Steps -o dotnet/tests/Foundry.Application.Tests/Steps <Steps.java>`. Test: `python3 scripts/migration/test_steps2reqnroll.py` (runs on the `team-space` steps and feature). |
