using System.Globalization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The calls of the agents in the folder the replicas share (A6.11): <c>&lt;foundry.decisions.directory&gt;/.access/agent-calls/&lt;fingerprint&gt;/2027-01-14.jsonl</c>,
/// one file for each day of an agent, appended under its exclusive lock (<see cref="JsonLinesFile"/>). The first call of a day deletes the files too old.
/// </summary>
internal sealed class FileAgentCallLines(string directory) : IAgentCallLines
{
    private const string Extension = ".jsonl";
    private const string DayFormat = "yyyy-MM-dd";

    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".access", "agent-calls");

    public async Task AppendAsync(TokenFingerprint agent, DateOnly day, string line, DateOnly oldest, CancellationToken cancellationToken)
    {
        var file = Path.Combine(folder, agent.Value, day.ToString(DayFormat, CultureInfo.InvariantCulture) + Extension);
        var first = !File.Exists(file);
        await new JsonLinesFile(file).AppendAsync(kept => kept.Count < AgentHistory.MostADay ? line : null, cancellationToken).ConfigureAwait(false);
        if (first)
        {
            foreach (var ended in Directory.GetDirectories(folder).SelectMany(DaysIn).Where(one => one.Day < oldest))
            {
                File.Delete(ended.File);
            }
        }
    }

    public async Task<(IReadOnlyList<string> Lines, int Total)> ReadAsync(TokenFingerprint agent, DateOnly oldest, int before, int most, CancellationToken cancellationToken)
    {
        List<string> lines = [];
        foreach (var (file, _) in DaysIn(Path.Combine(folder, agent.Value)).Where(one => one.Day >= oldest).OrderByDescending(one => one.Day))
        {
            lines.AddRange((await new JsonLinesFile(file).ReadAsync(cancellationToken).ConfigureAwait(false)).Reverse());
        }

        return ([.. lines.Skip(before).Take(most)], lines.Count);
    }

    /// <summary>The files of an agent and their days; what is no such file is left alone.</summary>
    private static IEnumerable<(string File, DateOnly Day)> DaysIn(string agent)
    {
        foreach (var file in Directory.Exists(agent) ? Directory.GetFiles(agent, "*" + Extension) : [])
        {
            if (DateOnly.TryParseExact(Path.GetFileNameWithoutExtension(file), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            {
                yield return (file, day);
            }
        }
    }
}
