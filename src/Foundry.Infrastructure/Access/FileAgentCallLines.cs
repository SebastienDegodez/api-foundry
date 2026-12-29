using System.Globalization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The calls of the agents in the folder the replicas share (A6.11): <c>&lt;foundry.decisions.directory&gt;/.access/agent-calls/&lt;fingerprint&gt;/2027-01-14.jsonl</c>,
/// one file for each day of an agent, appended under its exclusive lock (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileAgentCallLines(string directory) : IAgentCallLines
{
    private const string Extension = ".jsonl";
    private const string DayFormat = "yyyy-MM-dd";

    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".access", "agent-calls");

    public async Task<bool> AppendAsync(TokenFingerprint agent, DateOnly day, string line, CancellationToken cancellationToken)
    {
        var kept = false;
        await new JsonLinesFile(Path.Combine(folder, agent.Value, day.ToString(DayFormat, CultureInfo.InvariantCulture) + Extension)).AppendAsync(lines =>
        {
            kept = lines.Count < AgentHistory.MostADay;
            return kept ? line : null;
        }, cancellationToken).ConfigureAwait(false);
        return kept;
    }

    public Task ForgetAsync(DateOnly oldest, CancellationToken cancellationToken)
    {
        foreach (var agent in Directory.Exists(folder) ? Directory.GetDirectories(folder) : [])
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var (file, _) in DaysIn(agent).Where(one => one.Day < oldest))
            {
                File.Delete(file);
                StoreFiles.Forget(file);
            }

            if (!Directory.EnumerateFileSystemEntries(agent).Any())
            {
                Directory.Delete(agent);
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>Only the days the rows fall in are read; the others are counted.</summary>
    public async Task<(IReadOnlyList<string> Lines, int Total)> ReadAsync(TokenFingerprint agent, DateOnly oldest, int before, int most, CancellationToken cancellationToken)
    {
        List<string> rows = [];
        var total = 0;
        foreach (var (file, _) in DaysIn(Path.Combine(folder, agent.Value)).Where(one => one.Day >= oldest).OrderByDescending(one => one.Day))
        {
            var ofTheDay = await CountAsync(file, cancellationToken).ConfigureAwait(false);
            if (rows.Count < most && total + ofTheDay > before)
            {
                var lines = await new JsonLinesFile(file).ReadAsync(cancellationToken).ConfigureAwait(false);
                ofTheDay = lines.Count;
                rows.AddRange(lines.Reverse().Skip(Math.Max(before - total, 0)).Take(most - rows.Count));
            }

            total += ofTheDay;
        }

        return (rows, total);
    }

    /// <summary>The lines of a day: each append ends its own.</summary>
    private static async Task<int> CountAsync(string file, CancellationToken cancellationToken)
    {
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken).ConfigureAwait(false);
        var (buffer, count) = (new byte[64 * 1024], 0);
        while (await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false) is > 0 and var read)
        {
            count += buffer.AsSpan(0, read).Count((byte)'\n');
        }

        return count;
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
