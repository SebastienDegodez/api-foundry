using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The contracts consolidated from traffic that a person previewed (E2.4, E1.10), kept in the replica's memory for their
/// download: each for <c>time</c> after its preview, at most <c>perTeam</c> of a team space (its oldest forgotten first), and
/// at most <c>allCharacters</c> of documents for all of them (the oldest forgotten first, the newest always kept), so that
/// previews never take the replica's memory (§11 Innocuité). Each team space reads only its own (§11 Isolation).
/// </summary>
public sealed class InMemoryPreviewedTrafficContracts(TimeProvider clock, TimeSpan time, int perTeam, long allCharacters) : IPreviewedTrafficContractsGateway
{
    private readonly Lock gate = new();

    /// <summary>The previews in the order they were kept, the oldest first.</summary>
    private readonly List<Kept> kept = [];

    public void Keep(TeamSpaceId teamSpaceId, string digest, ConsolidatedContractViewModel contract)
    {
        lock (gate)
        {
            var now = clock.GetUtcNow();
            ForgetExpired(now);
            kept.RemoveAll(preview => preview.TeamSpaceId == teamSpaceId && preview.Digest == digest);
            kept.Add(new Kept(teamSpaceId, digest, contract, now));
            ForgetOldest(teamSpaceId);
        }
    }

    public ConsolidatedContractViewModel? Previewed(TeamSpaceId teamSpaceId, string digest)
    {
        lock (gate)
        {
            ForgetExpired(clock.GetUtcNow());
            return kept.Find(preview => preview.TeamSpaceId == teamSpaceId && preview.Digest == digest)?.Contract;
        }
    }

    private void ForgetExpired(DateTimeOffset now) => kept.RemoveAll(preview => preview.KeptAt + time <= now);

    private void ForgetOldest(TeamSpaceId teamSpaceId)
    {
        var team = kept.Count(preview => preview.TeamSpaceId == teamSpaceId);
        for (var index = 0; team > perTeam; index++)
        {
            if (kept[index].TeamSpaceId == teamSpaceId)
            {
                kept.RemoveAt(index--);
                team--;
            }
        }

        var characters = kept.Sum(preview => (long)preview.Contract.Document.Length);
        while (characters > allCharacters && kept.Count > 1)
        {
            characters -= kept[0].Contract.Document.Length;
            kept.RemoveAt(0);
        }
    }

    private sealed record Kept(TeamSpaceId TeamSpaceId, string Digest, ConsolidatedContractViewModel Contract, DateTimeOffset KeptAt);
}
