namespace Foundry.Application.Access;

/// <summary>What an agent did (A6.11), the last call first, and how many calls are kept in all.</summary>
public sealed record AgentHistoryViewModel(IReadOnlyList<AgentCallViewModel> Calls, int Total);

/// <summary>
/// A call of an agent: when, the operation of Foundry, what it is about, none when the address names nothing, the right of the agent it used, as
/// <see cref="PersonalTokenPermissions"/> writes it, none when it had none, and what became of it: <c>done</c>, <c>refused</c> or <c>failed</c>.
/// </summary>
public sealed record AgentCallViewModel(DateTimeOffset At, string Operation, string? Target, string? Right, string Outcome);
