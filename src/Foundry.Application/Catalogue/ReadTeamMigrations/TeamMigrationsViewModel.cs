using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the teams migrated to the new version of an API (FR-305, FR-303, NFR-02, NFR-03): the old and the new
/// version of its most recent comparison, the teams migrated over the teams seen calling either version, dated by the pass
/// that counted them; before a count, the two versions, 0 of 0 teams and no date.
/// </summary>
public sealed record TeamMigrationsViewModel(string? OldVersion, string? NewVersion, int Migrated, int Total)
{
    /// <summary>No comparison: no version, 0 of 0 teams, no date.</summary>
    public static TeamMigrationsViewModel None { get; } = new(null, null, 0, 0);

    /// <summary>When the pass counted the calls; none before the first count.</summary>
    public DateTimeOffset? VerifiedAt { get; init; }

    /// <summary>How many teams are subscribed to the API, none of whose services is seen (« abonnée, pas de trafic vu »).</summary>
    public int Silent { get; init; }

    /// <summary>The teams that still call the old version, with their calls by version; for the owner team only, none for anyone else (Q3).</summary>
    public IReadOnlyList<RemainingTeamViewModel>? Remaining { get; init; }

    /// <summary>The teams subscribed without traffic, by name; for the owner team only, none for anyone else (Q3).</summary>
    public IReadOnlyList<string>? SilentTeams { get; init; }

    /// <summary>The teams migrated between these versions, counted at that date, named for the owner team only (Q3).</summary>
    public static TeamMigrationsViewModel Of(ComparedVersions versions, TeamMigrations migrations, DateTimeOffset? countedAt, bool owner)
    {
        var counted = new TeamMigrationsViewModel(versions.Current.Value, versions.Proposed.Value, migrations.Migrated(), migrations.Total())
        {
            VerifiedAt = countedAt,
            Silent = migrations.Silent.Count,
        };
        return owner
            ? counted with
            {
                Remaining = [.. migrations.Remaining().Select(team => new RemainingTeamViewModel(team.Team.Name,
                    [.. team.Services.Select(service => new ServiceCallsViewModel(service.Service.Text, service.Calls.Old, service.Calls.New))]))],
                SilentTeams = [.. migrations.Silent.Select(team => team.Value)],
            }
            : counted;
    }
}

/// <summary>A team that still calls the old version, and the calls of each of its services by version.</summary>
public sealed record RemainingTeamViewModel(string Team, IReadOnlyList<ServiceCallsViewModel> Services);

/// <summary>A service of a team, its calls of the old version and of the new one in the window. Names and numbers only.</summary>
public sealed record ServiceCallsViewModel(string Service, int OldCalls, int NewCalls);
