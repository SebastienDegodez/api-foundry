using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="PrepareVersionReplaysCommand"/> (FR-302, NFR-03), after <see cref="ProjectApiExamplesUseCase"/> in the
/// same pass, so that it reads the comparisons and the verified examples that pass kept. For each version a pull request
/// still open proposes and that has no replay yet (<see cref="InternalCatalogue.ReplaysToOpen"/>): the verified examples of
/// the version in force, those of an operation the new version removes left out and counted (Q1), are read in Microcks
/// (<see cref="IReplayExamplesGateway"/>) and handed to the forge as the replay pull request of the new version
/// (<see cref="IReplayPullRequestsGateway"/>), dated by the pass. Then, for each replay not imported yet, the examples
/// Microcks holds for the version replayed tell whether they are all there: imported since this pass (AC-03). Foundry writes
/// nothing in Microcks. A forge or a Microcks that does not answer leaves that replay as it was: the next pass tries again.
/// Before the first pass of the catalogue, it does nothing.
/// </summary>
public sealed class PrepareVersionReplaysUseCase(ICatalogueStoreGateway catalogue, IReplayExamplesGateway microcks, IReplayPullRequestsGateway forge, TimeProvider clock)
{
    public async Task HandleAsync(PrepareVersionReplaysCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return;
        }

        var now = clock.GetUtcNow();
        var replays = kept.Replays;
        foreach (var toOpen in kept.ReplaysToOpen())
        {
            replays = await OpenedAsync(toOpen, now, cancellationToken) is { } opened ? replays.With(opened) : replays;
        }

        foreach (var waiting in replays.Waiting())
        {
            replays = replays.With(await ImportCheckedAsync(waiting, now, cancellationToken));
        }

        // The write of the internal view is the one write of the step: it takes the stop token, refuses a stop of the host before it writes.
        await catalogue.WriteAsync(kept.WithReplays(replays), cancellationToken);
    }

    /// <summary>The replay of this version, its pull request opened; none when Microcks or the forge did not answer, or Microcks holds none of its examples.</summary>
    private async Task<VersionReplay?> OpenedAsync(ReplayToOpen toOpen, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            var (comparison, inForce) = toOpen;
            var selection = toOpen.Selection();
            var held = (await microcks.ExamplesOfAsync(inForce.Api.Identity, cancellationToken)).Where(example => selection.Holds(example.ExampleOf())).ToList();
            var examples = new ReplayedExamples(held, selection.Withdrawn);
            if (examples.IsEmpty())
            {
                return null;
            }

            var address = await forge.OpenAsync(
                new ReplayDelivery(comparison.PullRequest(), comparison.Replayed(), inForce.Api.Identity.Version, inForce.Import.Owner, examples),
                cancellationToken);
            return VersionReplay.Opened(comparison.Replayed(), new ReplayOpening(address, now), examples.Selection());
        }
        catch (Exception unanswered) when (unanswered is CatalogueMicrocksUnavailableException or CatalogueRepositoryUnavailableException)
        {
            return null;
        }
    }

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
