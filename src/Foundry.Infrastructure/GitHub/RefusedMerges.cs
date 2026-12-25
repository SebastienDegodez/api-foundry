using System.Collections.Concurrent;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The merges of the pull requests of the mocks GitHub refuses (FR-604), told once in the log. Foundry asks again at each pass:
/// a first refusal may pass by itself, so the second one at the same head is told, with what GitHub answered, and no other after.
/// A head that moved meanwhile (409) is none: the next pass reads the new one.
/// </summary>
internal sealed class RefusedMerges(IForgeLog log)
{
    private readonly ConcurrentDictionary<Uri, (string Head, int Times)> refused = new();

    /// <summary>Forgets those of a pull request once it is merged.</summary>
    internal void Forget(SandboxProposal proposal) => refused.TryRemove(proposal.Address, out _);

    internal void Tell(SandboxProposal proposal, GitHubAnswer answer)
    {
        if (answer.Is(409))
        {
            return;
        }

        var (_, times) = refused.AddOrUpdate(proposal.Address, (proposal.Head, 1), (_, former) => (proposal.Head, former.Head == proposal.Head ? former.Times + 1 : 1));
        if (times == 2)
        {
            log.Warn("GitHub refuses to merge " + proposal.Address + ", which stays open: " + Printable.Of(answer.Body.Path("message").AsText(string.Empty)));
        }
    }
}
