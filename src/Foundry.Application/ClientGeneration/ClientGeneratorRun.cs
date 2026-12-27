namespace Foundry.Application.ClientGeneration;

/// <summary>How a run of Kiota ended: its exit code, 0 when it says it succeeded, and what it said.</summary>
public sealed record ClientGeneratorRun(int ExitCode, string Output);
