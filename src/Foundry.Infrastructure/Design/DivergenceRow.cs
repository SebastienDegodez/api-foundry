using System.Data.Common;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// One row of the divergence decisions journal of a database of the instance's state (E2.10, PRD of the portal §12), SQLite
/// or PostgreSQL alike: the columns of a line of the file mode's journal (<see cref="DivergenceLine"/>), the path of the field
/// as a JSON array of names. Holds the statements both databases run on <c>divergence_decisions</c>, their parameters and the
/// reading of their rows, so that the two journals differ only by their database.
/// </summary>
internal sealed class DivergenceRow
{
    /// <summary>The decisions of a team space, in position order.</summary>
    internal const string DecisionsQuery =
        "SELECT api, version, operation, part, location, field, rule, choice, decider, decided_at FROM divergence_decisions WHERE team_space = @team ORDER BY position";

    /// <summary>One decision appended to the journal of a team space.</summary>
    internal const string InsertQuery =
        "INSERT INTO divergence_decisions (team_space, api, version, operation, part, location, field, rule, choice, decider, decided_at) "
        + "VALUES (@team, @api, @version, @operation, @part, @location, @field, @rule, @choice, @decider, @decidedAt)";

    public string Api { get; init; } = "";

    public string Version { get; init; } = "";

    public string Operation { get; init; } = "";

    public string Part { get; init; } = "";

    public string Location { get; init; } = "";

    public string Field { get; init; } = "[]";

    public string Rule { get; init; } = "";

    public string Choice { get; init; } = "";

    public string Decider { get; init; } = "";

    public string DecidedAt { get; init; } = "";

    /// <summary>One row of <see cref="DecisionsQuery"/>, read by column position.</summary>
    internal static DivergenceRow FromReader(DbDataReader reader) => new()
    {
        Api = reader.GetString(0),
        Version = reader.GetString(1),
        Operation = reader.GetString(2),
        Part = reader.GetString(3),
        Location = reader.GetString(4),
        Field = reader.GetString(5),
        Rule = reader.GetString(6),
        Choice = reader.GetString(7),
        Decider = reader.GetString(8),
        DecidedAt = reader.GetString(9),
    };

    /// <summary>The parameters of <see cref="InsertQuery"/> for one decision of a team space.</summary>
    internal static (string Name, object Value)[] Parameters(TeamSpaceId teamSpaceId, DivergenceDecided decided)
    {
        var line = DivergenceLine.Of(decided);
        return
        [
            ("@team", teamSpaceId.Value), ("@api", line.Api!), ("@version", line.Version!), ("@operation", line.Operation!), ("@part", line.Part!),
            ("@location", line.Location!), ("@field", JsonSerializer.Serialize([.. line.Field ?? []], DivergenceFieldJson.Default.ListString)),
            ("@rule", line.Rule!), ("@choice", line.Choice!), ("@decider", line.Decider!), ("@decidedAt", line.DecidedAt!),
        ];
    }

    /// <summary>The decisions of the rows, those it cannot read left out and told to <c>skipped</c>, at most the limit first.</summary>
    internal static List<DivergenceDecided> DecisionsOf(IEnumerable<DivergenceRow> rows, int limit, Action<string> skipped) =>
        [.. rows.Select(row => row.ToDecision(skipped)).OfType<DivergenceDecided>().Take(limit)];

    private DivergenceDecided? ToDecision(Action<string> skipped)
    {
        try
        {
            return new DivergenceLine(Api, Version, Operation, Part, Location,
                JsonSerializer.Deserialize(Field, DivergenceFieldJson.Default.ListString), Rule, Choice, Decider, DecidedAt).Decided();
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            skipped(Printable.Of("an unreadable divergence decision of the database: " + unreadable.GetType().Name));
            return null;
        }
    }
}

/// <summary>The path of the field of a divergence decision as a JSON array of names, generated at build time (Native AOT).</summary>
[JsonSerializable(typeof(List<string>))]
internal sealed partial class DivergenceFieldJson : JsonSerializerContext;
