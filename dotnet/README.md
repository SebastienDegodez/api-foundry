# Foundry in .NET (migration in progress)

The .NET 10 solution grows here, beside the Java modules, until the switch (epics EP-009 to EP-017).
It keeps the same layers as the Java code: `Foundry.Domain` (no package), `Foundry.Application`,
`Foundry.Infrastructure`, and two Native AOT entry points, `Foundry.Api` and `Foundry.Cli`, which reference Infrastructure only (Skraft V2 clean-architecture-dotnet).

| Goal | Command (from the repository root) |
| --- | --- |
| Build | `dotnet build dotnet/Foundry.slnx -c Release` |
| Test | `dotnet test --solution dotnet/Foundry.slnx -c Release` (global.json at the root selects the test platform) |
| Native AOT gate | `bash scripts/migration/aot-check.sh` |

Production projects are `IsAotCompatible` and every warning is an error, so a dependency that is not
trim or AOT safe fails the build.
