using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>Where the calls of the agents are kept (A6.11), one line each, by agent and by day: files the replicas share, or the database of the state.</summary>
internal interface IAgentCallLines
{
    /// <summary>Appends the line to this day of the agent; false, and nothing appended, when it holds <see cref="AgentHistory.MostADay"/> of them.</summary>
    Task<bool> AppendAsync(TokenFingerprint agent, DateOnly day, string line, CancellationToken cancellationToken);

    /// <summary>Deletes, for every agent, the days before <paramref name="oldest"/>.</summary>
    Task ForgetAsync(DateOnly oldest, CancellationToken cancellationToken);

    /// <summary>The lines of the agent from the day <paramref name="oldest"/> on, the last first: <paramref name="most"/> of them after the first <paramref name="before"/>, and how many there are.</summary>
    Task<(IReadOnlyList<string> Lines, int Total)> ReadAsync(TokenFingerprint agent, DateOnly oldest, int before, int most, CancellationToken cancellationToken);
}
