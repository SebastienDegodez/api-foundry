using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="PrepareVersionReplaysCommand"/> (FR-302, NFR-03), after <see cref="ProjectApiExamplesUseCase"/> in the
/// same pass, so that it reads the comparisons and the verified examples that pass kept. For each version a pull request
/// still open proposes and that has no replay yet (<see cref="InternalCatalogue.ReplaysToOpen"/>): the verified examples of
/// the version in force, those of an operation the new version removes left out and counted (Q1), are read in Microcks
/// (<see cref="IReplayExamplesGateway"/>) and handed to the forge as the replay pull request of the new version
/// (<see cref="IReplayPullRequestsGateway"/>), dated by the pass. For each replay whose version was proposed again with other
/// shapes before its examples were imported (<see cref="InternalCatalogue.ReplaysToRewrite"/>, Q2): the same examples, read
/// again, rewrite its pull request when they changed; none open from its branch any more, the replay keeps its examples.
/// Then, for each replay not imported yet, the examples Microcks holds for the version replayed tell whether they are all
/// there: imported since this pass (AC-03). Foundry writes nothing in Microcks. A forge or a Microcks that does not answer
/// leaves that replay as it was: the next pass tries again. Before the first pass of the catalogue, or when no replay changed, it writes nothing.
/// </summary>
public sealed class PrepareVersionReplaysUseCase(ICatalogueStoreGateway catalogue, IReplayExamplesGateway microcks, IReplayPullRequestsGateway forge, IReplayTraffic traffic, TimeProvider clock)
{
    public async Task HandleAsync(PrepareVersionReplaysCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return;
        }

        var now = clock.GetUtcNow();
        var replays = kept.Replays;
        foreach (var source in kept.ReplaysToOpen())
        {
            replays = await OpenedAsync(source, now, cancellationToken) is { } opened ? replays.With(opened) : replays;
        }

        foreach (var behind in kept.ReplaysToRewrite())
        {
            replays = replays.With(await RewrittenAsync(behind, now, cancellationToken));
        }

        foreach (var waiting in replays.Waiting())
        {
            replays = replays.With(await ImportCheckedAsync(waiting, now, cancellationToken));
        }

        // A pass that changed no replay writes nothing: the internal view keeps its generation.
        if (replays.HoldTheSame(kept.Replays))
        {
            return;
        }

        // The write of the internal view is the one write of the step: it takes the stop token, refuses a stop of the host before it writes.
        await catalogue.WriteAsync(kept.WithReplays(replays), cancellationToken);
    }

    /// <summary>The replay of this version, its pull request opened; none when Microcks or the forge did not answer, or Microcks holds none of its examples.</summary>
    private async Task<VersionReplay?> OpenedAsync(ReplaySource source, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            var examples = await ExamplesAsync(source, now, cancellationToken);
            if (examples.IsEmpty())
            {
                return null;
            }

            var address = await forge.OpenAsync(DeliveryOf(source, examples), cancellationToken);
            return VersionReplay.Opened(source.Comparison, new ReplayOpening(address, now), examples.Selection());
        }
        catch (Exception unanswered) when (unanswered is CatalogueMicrocksUnavailableException or CatalogueRepositoryUnavailableException)
        // Stryker disable once Block : equivalent, the block removed returns default, the null it returns
        {
            return null;
        }
    }

    /// <summary>
    /// The replay of a version proposed again (Q2), written for its new proposal: its pull request rewritten when its examples
    /// changed, those it held kept when none is open from its branch any more; as it was when Microcks or the forge did not
    /// answer, or Microcks holds none of its examples.
    /// </summary>
    private async Task<VersionReplay> RewrittenAsync(ReplayToRewrite behind, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var (replay, source) = behind;
        try
        {
            var examples = await ExamplesAsync(source, now, cancellationToken);
            if (examples.IsEmpty())
            {
                return replay;
            }

            var selection = examples.Selection().DatedAsFor(replay.Selection);
            var rewritten = selection == replay.Selection || await forge.UpdateAsync(DeliveryOf(source, examples), cancellationToken) is not null;
            return replay.RewrittenFor(source.Comparison, rewritten ? selection : replay.Selection);
        }
        catch (Exception unanswered) when (unanswered is CatalogueMicrocksUnavailableException or CatalogueRepositoryUnavailableException)
        {
            return replay;
        }
    }

    /// <summary>
    /// The verified examples of the version in force this replay writes, as Microcks holds them, and the number left
    /// out (Q1); then the traffic samples of each operation the version touches, taken at this pass (EP-003-S04).
    /// </summary>
    private async Task<ReplayedExamples> ExamplesAsync(ReplaySource source, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var selection = source.Selection();
        var inForce = source.InForce.Api.Identity;
        // Each written behind the prefix « ex- », that the replay test tells it from the traffic samples (Q5 of the replayed impact).
        var held = (await microcks.ExamplesOfAsync(inForce, cancellationToken)).Where(example => selection.Holds(example.ExampleOf()))
            .Select(example => example with { Example = ReplayNames.OfExample(example.Example) }).ToList();
        var observed = await traffic.ObservedAsync(inForce, source.InForce.Import.Owner, now, cancellationToken);
        return new ReplayedExamples(held, selection.Withdrawn).Sampling(source.Comparison.TouchedOperations(), observed, now);
    }

    private static ReplayDelivery DeliveryOf(ReplaySource source, ReplayedExamples examples) =>
        new(source.Comparison.PullRequest(), source.Comparison.Replayed(), source.InForce.Api.Identity.Version, source.InForce.Import.Owner, examples);

    /// <summary>The replay as the examples Microcks holds for its version tell it at this pass; as it was when Microcks does not answer.</summary>
    private async Task<VersionReplay> ImportCheckedAsync(VersionReplay replay, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            return replay.ImportCheckedAgainst((await microcks.ExamplesOfAsync(replay.Replayed, cancellationToken)).Select(example => example.ExampleOf()), now);
        }
        catch (CatalogueMicrocksUnavailableException)
        {
            return replay;
        }
    }
}
