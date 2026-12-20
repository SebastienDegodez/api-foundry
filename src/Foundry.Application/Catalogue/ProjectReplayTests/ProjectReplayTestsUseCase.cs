using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectReplayTestsCommand"/> (FR-302, NFR-02, NFR-03), after <see cref="PrepareVersionReplaysUseCase"/>
/// in the same pass. For each replay the catalogue keeps (<see cref="InternalCatalogue.ReplaysUnderTest"/>), the most recent
/// finished test the team's CI launched in Microcks against the mock of the version replayed, named <c>rejeu-</c> and the
/// version in force (Q4), is read through <see cref="IReplayTestsGateway"/> and kept on the replay, counted by operation
/// and by the prefix of each request, <c>ex-</c> or <c>trafic-</c> (Q3, Q5): dates and counts only. Foundry launches no
/// test and writes nothing in Microcks. A Microcks that does not answer, or that holds no such test, leaves the replay with
/// the test it read last. Before the first pass of the catalogue, or when no replay changed, it writes nothing.
/// </summary>
public sealed class ProjectReplayTestsUseCase(ICatalogueStoreGateway catalogue, IReplayTestsGateway microcks)
{
    public async Task HandleAsync(ProjectReplayTestsCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return;
        }

        var replays = kept.Replays;
        foreach (var underTest in kept.ReplaysUnderTest())
        {
            replays = replays.With(await TestedAsync(underTest, cancellationToken));
        }

        // A pass that read no new test writes nothing: the internal view keeps its generation.
        if (replays.HoldTheSame(kept.Replays))
        {
            return;
        }

        // The write of the internal view is the one write of the step: it takes the stop token, refuses a stop of the host before it writes.
        await catalogue.WriteAsync(kept.WithReplays(replays), cancellationToken);
    }

    /// <summary>The replay with the last test of its name Microcks holds; as it was when Microcks holds none or does not answer.</summary>
    private async Task<VersionReplay> TestedAsync(ReplayUnderTest underTest, CancellationToken cancellationToken)
    {
        var (replay, name) = underTest;
        try
        {
            return await microcks.LastAsync(replay.Replayed, name, cancellationToken) is { } test
                ? replay.TestedBy(ReplayTest.Of(test.LaunchedAt, test.Steps.Select(Step)))
                : replay;
        }
        catch (CatalogueMicrocksUnavailableException)
        {
            return replay;
        }
    }

    private static ReplayStep Step(MicrocksReplayStep step) =>
        new(new ExampleOfOperation(new OperationKey(step.Operation), step.Name), step.Passed ? ReplayOutcome.Passed : ReplayOutcome.Failed);
}
