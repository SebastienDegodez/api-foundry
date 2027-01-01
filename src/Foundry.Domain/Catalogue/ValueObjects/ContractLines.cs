using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The lines of a contract, each as written.</summary>
internal sealed class ContractLines
{
    private const int MostFound = 50;
    private const int MostRead = 400;

    private readonly string[] lines;

    private ContractLines(string[] lines) => this.lines = lines;

    internal static ContractLines Of(string contract) => new((contract.EndsWith('\n') ? contract[..^1] : contract).Split('\n'));

    /// <summary>The first lines that contain this word, letter for letter; none when no word is asked.</summary>
    internal ValueList<int> Containing(string? word) => word is null
        ? new([])
        : new(lines.Index().Where(line => line.Item.Contains(word, StringComparison.Ordinal)).Select(line => line.Index + 1).Take(MostFound));

    /// <summary>
    /// The lines from this one on, the last one when there is none there, as many as an agent reads at once (<see cref="AgentAnswerCap"/>): a
    /// first line longer than that is cut.
    /// </summary>
    internal ContractPart StartingAt(int asked)
    {
        var from = Math.Min(asked, lines.Length);
        var following = lines[(from - 1)..].Take(MostRead).ToArray();
        var read = Math.Max(1, AgentAnswerCap.InFull(-1, [.. following.Select(line => line.Length + 1)]));
        return new(new(new(from, from + read - 1), lines.Length), AgentAnswerCap.StartOf(string.Join('\n', following[..read])));
    }
}
