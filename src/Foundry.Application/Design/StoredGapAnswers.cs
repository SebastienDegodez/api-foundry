using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Rank 6 of PRD §9 (E4.5), read side: the design of a team space that has an AI provider enabled takes again the answers
/// <see cref="AiGapFilling"/> kept for its gaps (E1.7), and asks no AI, writes no journal and no output. A team space that
/// allows no AI, one whose provider the instance does not enable for it, a design with no gap and a gap with no kept answer
/// leave the design of ranks 1 to 5. Outputs that cannot be read count as none. The static holds no port: the adapter
/// that serves <see cref="IExampleGapAnswers"/> hands over its reads as method groups.
/// </summary>
public static class StoredGapAnswers
{
    public static async ValueTask<ExampleDesign> DesignAsync(
        Func<TeamSpaceId, CancellationToken, ValueTask<AiChoice>> choices,
        Func<IReadOnlyList<EnabledEngine>> engines,
        Func<TeamSpaceId, CancellationToken, ValueTask<AiSkills>> teamSkills,
        Func<TeamSpaceId, AiProvider, ApiIdentity, CancellationToken, ValueTask<WrittenAiOutputs>> outputs,
        TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, CancellationToken cancellationToken)
    {
        var enabled = (await choices(teamSpaceId, cancellationToken)).Provider is { } provider
            ? engines().FirstOrDefault(candidate => candidate.Serves(provider, teamSpaceId))
            : null;
        if (enabled is null)
        {
            return designer.Design(contract, resolution);
        }
        var gaps = new ValueGaps();
        var first = designer.Design(contract, resolution.With(gaps));
        if (gaps.Fields().Count == 0)
        {
            return first;
        }
        var skills = await teamSkills(teamSpaceId, cancellationToken);
        var askedWith = new AskedWith(enabled.Model, [.. skills.Skills.Select(AiGapFilling.Sent)]);
        var written = await WrittenOfAsync(outputs, teamSpaceId, enabled.Provider, contract.Api, cancellationToken);
        var answers = written.Answers(gaps.Fields(), askedWith, []);
        return designer.Design(contract, resolution.With(ValueGaps.Accepted(answers)));
    }

    private static async ValueTask<WrittenAiOutputs> WrittenOfAsync(
        Func<TeamSpaceId, AiProvider, ApiIdentity, CancellationToken, ValueTask<WrittenAiOutputs>> outputs,
        TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await outputs(teamSpaceId, provider, api, cancellationToken);
        }
        catch (Exception unreadable) when (unreadable is not (OutOfMemoryException or OperationCanceledException))
        {
            _ = unreadable;
            return WrittenAiOutputs.None();
        }
    }
}
