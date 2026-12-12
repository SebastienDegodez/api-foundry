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
    public void Handle(ReadMicrocksExamplesCommand command)
    {
        var now = clock.GetUtcNow();
        var apis = new Dictionary<ApiName, ApiInMicrocks>();
        var examples = new Dictionary<ApiIdentity, MicrocksExamples>();
        foreach (var teamSpace in journal.TeamSpaces())
        {
            var subjects = journal.Journal(teamSpace).Entries().Select(entry => entry.Opened.Example.Subject);
            readings.Write(teamSpace, MicrocksReading.Read(now, subjects, name => ApiOf(name, apis, examples)));
        }
    }

    /// <summary>What Microcks holds of this API name, read once per pass.</summary>
    private ApiInMicrocks ApiOf(ApiName name, Dictionary<ApiName, ApiInMicrocks> apis, Dictionary<ApiIdentity, MicrocksExamples> examples)
    {
        if (!apis.TryGetValue(name, out var api))
        {
            api = apis[name] = new ApiInMicrocks(microcks.VersionsOf(name), version => ExamplesOf(new ApiIdentity(name, version), examples));
        }

        return api;
    }

    /// <summary>What Microcks holds of this API version, read once per pass.</summary>
    private MicrocksExamples ExamplesOf(ApiIdentity api, Dictionary<ApiIdentity, MicrocksExamples> examples)
    {
        if (!examples.TryGetValue(api, out var held))
        {
            held = examples[api] = microcks.ExamplesOf(api);
        }

        return held;
    }
}
