# Foundry in .NET (migration in progress)

The .NET 10 solution grows here, beside the Java modules, until the switch (epics EP-009 to EP-017).
It keeps the same layers as the Java code: `Foundry.Domain` (no package), `Foundry.Application`,
`Foundry.Infrastructure`, and two Native AOT entry points, `Foundry.Host` and `Foundry.Cli`.

| Goal | Command (from the repository root) |
| --- | --- |
| Build | `dotnet build dotnet/Foundry.slnx -c Release` |
| Test | `dotnet test --solution dotnet/Foundry.slnx -c Release` (global.json at the root selects the test platform) |
| Native AOT gate | `bash scripts/migration/aot-check.sh` |

Production projects are `IsAotCompatible` and every warning is an error, so a dependency that is not
trim or AOT safe fails the build.

## Tests (EP-009-S03)

Same approaches as in Java, one project each:

| Project | What it proves | How |
| --- | --- | --- |
| `Foundry.Application.Tests` | Use cases, through Gherkin | Reqnroll (`Reqnroll.xunit.v3`, runs on Microsoft Testing Platform). The `.feature` files are **linked** from `foundry-application/src/test/resources/feature/` (never copied), so Java and .NET read the same text. First one: `team-space.feature`; its S1 scenario is green, S2 and S3 stay pending (skipped) until the examples generation is ported. Step classes start from `scripts/migration/steps2reqnroll.py`. |
| `Foundry.IntegrationTests` | Real Microcks and Keycloak | Testcontainers.NET. ONE Microcks (`Microcks.Testcontainers`, `microcks/microcks-uber:1.16.0`, as `SharedMicrocks.java`) and ONE Keycloak (`Testcontainers.Keycloak`, `keycloak/keycloak:26.2.5`, importing `microcks-realm.json`) per run, started by the assembly fixture `SharedInfrastructure`. The Java simulation artefacts (OpenAI-compatible LLM, GitHub, Order API reference) are linked from `foundry-app/src/test/resources/`. Needs a Docker daemon. |
| `Foundry.Architecture.Tests` | Dependency rules of `ArchitectureTest.java` | ArchUnitNET: domain depends on no other layer nor framework (`Microsoft.*`), application on no adapter nor entry point, infrastructure on no entry point. Each rule has a counter-example test on fixture types. |
| `Foundry.Analyzers.Tests` | Object Calisthenics analyzers | `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing`: each diagnostic fires on bad code and stays silent on clean code. |

### Foundry.Analyzers

Roslyn analyzers (netstandard2.0, targeting the compiler of the SDK) referenced as an analyzer by `Foundry.Domain` only; a
violation is a build error there.

| Id | Rule |
| --- | --- |
| FA001 | At most 2 instance fields per class, record or struct (auto-property backing fields and positional record components count). |
| FA002 | No `else`. |
| FA003 | One level of indentation per method: a control statement (`if`, loops, `switch`, `try`, `using`, `lock`) holds no other one; a lambda body starts a new level. |

Run the heavy parts from the repository root, one at a time on a shared machine:
`flock /home/user/wt/heavy.lock dotnet test --project dotnet/tests/Foundry.IntegrationTests -c Release`.
