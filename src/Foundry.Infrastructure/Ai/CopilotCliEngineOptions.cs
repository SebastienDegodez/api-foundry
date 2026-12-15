namespace Foundry.Infrastructure.Ai;

/// <summary>The settings of <see cref="CopilotCliEngine"/>.</summary>
/// <param name="Command">The executable, a path or a bare name (<c>foundry.ai.copilot-cli.command</c>).</param>
/// <param name="Model">The model asked (<c>foundry.ai.copilot-cli.model</c>).</param>
/// <param name="Timeout">How long a run may take.</param>
/// <param name="ConcurrentRuns">How many runs at once, at least one.</param>
/// <param name="Environment">The instance's environment, only <see cref="CopilotCliEngine.PassedEnvironment"/> of it reaches the process; the process's own by default.</param>
internal sealed record CopilotCliEngineOptions(
    string? Command,
    string? Model,
    TimeSpan Timeout,
    int ConcurrentRuns = CopilotCliEngine.ConcurrentRuns,
    IReadOnlyDictionary<string, string>? Environment = null);
