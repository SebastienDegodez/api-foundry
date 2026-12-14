using Foundry.Application.Shared;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ReadMicrocksExamplesCommand"/> (FR-104, NFR-03): for each team space that holds a delivered examples
/// journal, reads in Microcks, through <see cref="IMicrocksExamplesGateway"/>, the versions of the APIs of its journal and
/// what each version holds, each once per pass, joins them to each example of the journal by API, version, operation and
/// example name (<see cref="ApiInMicrocks"/>), and keeps the reading, dated by the clock of the pass, through
/// <see cref="IMicrocksReadingStoreGateway"/>. Every entry is read, its pull request open, merged or closed. When Microcks
/// does not answer (<see cref="MicrocksUnavailableException"/>), the pass stops and the last reading of the team spaces not
/// yet read stays.
/// </summary>
public sealed class ReadMicrocksExamplesUseCase(
    IDeliveredExamplesJournalGateway journal,
    IMicrocksExamplesGateway microcks,
    IMicrocksReadingStoreGateway readings,
    TimeProvider clock)
{
    public async Task HandleAsync(ReadMicrocksExamplesCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var apis = new Dictionary<ApiName, ApiInMicrocks>();
        foreach (var teamSpace in await journal.TeamSpacesAsync(cancellationToken))
        {
            var subjects = (await journal.JournalAsync(teamSpace, cancellationToken)).Entries().Select(entry => entry.Opened.Example.Subject).ToList();
            foreach (var name in subjects.Select(subject => subject.Api.Name).Distinct().Where(name => !apis.ContainsKey(name)))
            {
                apis[name] = await ApiOfAsync(name, cancellationToken);
            }

            var reading = MicrocksReading.Read(now, subjects, name => apis[name]);

            // The replacement of the team space's reading is its one write: the stop token is checked before it, then it
            // finishes under a budget so that a shutdown cannot cut it half done.
            using WriteBudget budget = WriteBudget.After(cancellationToken);
            await readings.WriteAsync(teamSpace, reading, budget.Token);
        }
    }

    /// <summary>What Microcks holds of this API name and of each of its versions, read once per pass.</summary>
    private async ValueTask<ApiInMicrocks> ApiOfAsync(ApiName name, CancellationToken cancellationToken)
    {
        var versions = await microcks.VersionsOfAsync(name, cancellationToken);
        var held = new Dictionary<ApiVersion, MicrocksExamples>();
        foreach (var version in versions)
        {
            held[version] = await microcks.ExamplesOfAsync(new ApiIdentity(name, version), cancellationToken);
        }

        return new ApiInMicrocks(versions, version => held[version]);
    }
}
