namespace Foundry.Domain.Access;

/// <summary>
/// The program an agent is, by the client its token was issued to. A provider that names none leaves one agent to each person
/// (<see cref="Unnamed"/>): they are then not told apart.
/// </summary>
public sealed record AgentClient
{
    /// <summary>The longest name kept.</summary>
    public const int LongestName = 200;

    /// <summary>The client of a token that names none.</summary>
    public static readonly AgentClient Unnamed = new("-");

    private AgentClient(string id) => Id = id;

    public string Id { get; }

    /// <summary>The client of this name; <see cref="Unnamed"/> without one, none when it is too long or holds a control character.</summary>
    public static AgentClient? Named(string? id) => string.IsNullOrWhiteSpace(id) ? Unnamed : IsReadable(id) ? new AgentClient(id) : null;

    private static bool IsReadable(string id) => id.Length <= LongestName && !id.Any(char.IsControl);
}
