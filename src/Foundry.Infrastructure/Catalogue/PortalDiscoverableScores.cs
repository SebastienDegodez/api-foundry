using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IDiscoverableScoresGateway"/>: asks the Foundry instance, with the person's identity, for the status of
/// the contracts (<c>GET /api/portal/scores</c>), for a few seconds at most. An older instance, a refusal, no answer in time give
/// none; what is no status, or names no API, is left out, never read as zero points.
/// </summary>
internal sealed class PortalDiscoverableScores(FoundryInstance foundry, TimeSpan patience) : IDiscoverableScoresGateway
{
    public async Task<IReadOnlyDictionary<ApiName, DiscoveredScoreViewModel>> ServedAsync(CancellationToken cancellationToken)
    {
        var statuses = new Dictionary<ApiName, DiscoveredScoreViewModel>();
        foreach (var score in await AnsweredAsync(cancellationToken))
        {
            if (score.Path("api").AsText(string.Empty) is { Length: > 0 } api && StatusOf(score.Path("agents")) is { } agents && StatusOf(score.Path("humans")) is { } humans)
            {
                statuses[new ApiName(api)] = new DiscoveredScoreViewModel(agents, humans);
            }
        }

        return statuses;
    }

    private async Task<IEnumerable<JsonTree>> AnsweredAsync(CancellationToken cancellationToken)
    {
        using var patient = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        patient.CancelAfter(patience);
        try
        {
            return (await foundry.ContractScoresAsync(patient.Token)).Path("scores") is { IsArray: true } scores ? scores.Elements() : [];
        }
        catch (Exception missing) when (missing is FoundryRefusedException or FoundryUnreachableException || (missing is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return [];
        }
    }

    private static DiscoveredStatusViewModel? StatusOf(JsonTree served) =>
        served.Path("status").AsText(string.Empty) is { Length: > 0 } status && served.Path("percent").AsInt(-1) is >= 0 and var percent
            ? new(percent, status, DateTimeOffset.TryParse(served.Path("keptUntil").AsText(string.Empty), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var until) ? until : null)
            : null;
}
