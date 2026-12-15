using System.Security.Cryptography;
using System.Text;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// The team tokens an administrator issued (E2.7), from the file named by the instance setting
/// <c>foundry.traffic.tokens-path</c>, mounted from an existing Kubernetes Secret: one <c>&lt;team space&gt;=&lt;token&gt;</c>
/// line per team space, blank lines and lines starting with <c>#</c> ignored. A malformed line, an invalid token or a
/// token issued twice stops the start, never naming the token. Without the file, no token is issued: every export is
/// refused. A token is compared in constant time, by its SHA-256 hash so that no length shows.
/// </summary>
internal sealed class ConfiguredTrafficTokens : ITrafficTokensGateway
{
    private const string Setting = "foundry.traffic.tokens-path: ";
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private readonly Dictionary<TeamSpaceId, TrafficToken> tokens;

    public ConfiguredTrafficTokens(IReadOnlyDictionary<TeamSpaceId, TrafficToken> tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        if (tokens.Values.Distinct().Count() != tokens.Count)
        {
            throw new ArgumentException(Setting + "a token designates one team space only", nameof(tokens));
        }

        this.tokens = tokens.ToDictionary();
    }

    /// <summary>The tokens of that file; none when there is no file.</summary>
    public static ConfiguredTrafficTokens Read(string? file)
    {
        var issued = new Dictionary<TeamSpaceId, TrafficToken>();
        var lines = file is null ? [] : Lines(file);
        foreach (var line in lines.Select(text => text.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')))
        {
            Issue(issued, line);
        }

        return new ConfiguredTrafficTokens(issued);
    }

    public TeamSpaceId? TeamSpaceOf(TrafficToken token)
    {
        ArgumentNullException.ThrowIfNull(token);
        // Hashed first, so that the comparison takes the same time whatever the length of either token.
        var presented = SHA256.HashData(Encoding.UTF8.GetBytes(token.Value));
        return tokens.Where(issued => CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(issued.Value.Value)), presented))
            .Select(issued => issued.Key)
            .FirstOrDefault();
    }

    public TrafficToken? TokenOf(TeamSpaceId teamSpaceId) => tokens.GetValueOrDefault(teamSpaceId);

    /// <summary>Pure: the tokens are held in memory, nothing is awaited.</summary>
    public ValueTask<TeamSpaceId?> TeamSpaceOfAsync(TrafficToken token, CancellationToken cancellationToken) =>
        ValueTask.FromResult(TeamSpaceOf(token));

    /// <summary>Pure: the tokens are held in memory, nothing is awaited.</summary>
    public ValueTask<TrafficToken?> TokenOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(TokenOf(teamSpaceId));

    private static void Issue(Dictionary<TeamSpaceId, TrafficToken> issued, string line)
    {
        var equals = line.IndexOf('=', StringComparison.Ordinal);
        if (equals <= 0)
        {
            throw new ArgumentException(Setting + "each line is <team space>=<token>");
        }

        var teamSpace = new TeamSpaceId(line[..equals].Trim());
        if (!issued.TryAdd(teamSpace, new TrafficToken(line[(equals + 1)..].Trim())))
        {
            throw new ArgumentException(Setting + teamSpace.Value + " has two tokens");
        }
    }

    /// <summary>
    /// The lines of the file: strict UTF-8, no byte order mark dropped, ended by <c>\n</c>, <c>\r</c> or <c>\r\n</c>.
    /// </summary>
    private static string[] Lines(string file)
    {
        var lines = StrictUtf8.GetString(File.ReadAllBytes(file)).Split(["\r\n", "\r", "\n"], StringSplitOptions.None);
        return lines[^1].Length == 0 ? lines[..^1] : lines;
    }
}
