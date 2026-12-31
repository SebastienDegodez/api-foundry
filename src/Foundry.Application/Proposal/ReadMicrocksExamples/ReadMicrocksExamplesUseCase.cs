using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ReadMicrocksExamplesCommand"/> (FR-104, NFR-03): for each team space that holds a delivered examples
/// journal, reads in Microcks, through <see cref="IMicrocksExamplesGateway"/>, the versions of the APIs of its journal and
/// what each version holds, each once per pass, joins them to each example of the journal by API, version, operation and
/// example name (<see cref="ApiInMicrocks"/>), and keeps the reading, dated by the clock of the pass, through
/// <see cref="IMicrocksReadingStoreGateway"/>. Every entry is read, its pull request open, merged or closed. An
/// API private to another team (<see cref="IPrivateApis"/>) is read as one Microcks does not hold, so that its versions tell nothing of it (A5.3). When Microcks
/// does not answer (<see cref="MicrocksUnavailableException"/>), the pass stops and the last reading of the team spaces not
/// yet read stays.
/// </summary>
public sealed class ReadMicrocksExamplesUseCase(
    IDeliveredExamplesJournalGateway journal,
    IMicrocksExamplesGateway microcks,
    IPrivateApis privates,
    IMicrocksReadingStoreGateway readings,
    TimeProvider clock)
{
    public async Task HandleAsync(ReadMicrocksExamplesCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var versionsOf = new Dictionary<ApiName, IReadOnlyList<ApiVersion>>();
        var held = new Dictionary<ApiIdentity, MicrocksExamples>();
        foreach (var teamSpace in await journal.TeamSpacesAsync(cancellationToken))
        {
            var subjects = (await journal.JournalAsync(teamSpace, cancellationToken)).Entries().Select(entry => entry.Opened.Example.Subject).ToList();
            var hidden = await privates.PrivateToOthersThanAsync(teamSpace, cancellationToken);
            foreach (var name in subjects.Select(subject => subject.Api.Name).Distinct())
            {
                await ReadNeededAsync(name, subjects.Where(subject => subject.Api.Name == name), versionsOf, held, cancellationToken);
            }

            var reading = MicrocksReading.Read(now, subjects, name => new ApiInMicrocks(hidden.Contains(name) ? [] : versionsOf[name], version => held[new ApiIdentity(name, version)]));

            // The replacement of the team space's reading is its one write: the stop token is checked before it, then it
            // finishes under a budget so that a shutdown cannot cut it half done.
            using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
            await readings.WriteAsync(teamSpace, reading, budget.Token);
        }
    }

    /// <summary>The versions Microcks holds of this API name, then what it holds of those the examples need, each read once per pass.</summary>
    private async ValueTask ReadNeededAsync(
        ApiName name,
        IEnumerable<ExampleSubject> subjects,
        Dictionary<ApiName, IReadOnlyList<ApiVersion>> versionsOf,
        Dictionary<ApiIdentity, MicrocksExamples> held,
        CancellationToken cancellationToken)
    {
        if (!versionsOf.TryGetValue(name, out var versions))
        {
            versions = versionsOf[name] = await microcks.VersionsOfAsync(name, cancellationToken);
        }

        foreach (var version in ApiInMicrocks.VersionsToRead(versions, subjects))
        {
            var api = new ApiIdentity(name, version);
            if (!held.ContainsKey(api))
            {
                held[api] = await microcks.ExamplesOfAsync(api, cancellationToken);
            }
        }
    }
}
