using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Traffic;

/// <summary>
/// The exports the OTLP receiver reads at once and the bytes they reserve (E2.1, §11 Innocuité): at most
/// <c>concurrent-exports</c> and <c>in-flight-budget</c> in all, and for one team space at most half of each, so that one
/// team's Collector cannot keep the others out; a team space that reads none may always read one, within the bounds of
/// all.
/// </summary>
internal sealed class OtlpSlots(OtlpLimits limits)
{
    private readonly Lock gate = new();
    private readonly Dictionary<TeamSpaceId, Held> held = [];

    /// <summary>Takes a slot and reserves its bytes for the team space, if they fit.</summary>
    public bool Take(TeamSpaceId teamSpaceId, long reservation)
    {
        lock (gate)
        {
            var all = All();
            var team = held.GetValueOrDefault(teamSpaceId, Held.None);
            if (all.Exports >= limits.ConcurrentExports || all.Bytes + reservation > limits.InFlightBudget)
            {
                return false;
            }

            if (team.Exports > 0 && (team.Exports >= limits.ConcurrentExports / 2 || team.Bytes + reservation > limits.InFlightBudget / 2))
            {
                return false;
            }

            held[teamSpaceId] = team.Plus(1, reservation);
            return true;
        }
    }

    /// <summary>Frees the slot and the bytes the team space reserved.</summary>
    public void Release(TeamSpaceId teamSpaceId, long reservation)
    {
        lock (gate)
        {
            if (!held.TryGetValue(teamSpaceId, out var kept))
            {
                return;
            }

            if (kept.Exports == 1)
            {
                held.Remove(teamSpaceId);
                return;
            }

            held[teamSpaceId] = kept.Plus(-1, -reservation);
        }
    }

    /// <summary>The exports being read now, for the tests of the slots.</summary>
    public int Exporting()
    {
        lock (gate)
        {
            return All().Exports;
        }
    }

    private Held All() => held.Values.Aggregate(Held.None, (one, other) => one.Plus(other.Exports, other.Bytes));

    private readonly record struct Held(int Exports, long Bytes)
    {
        public static Held None => default;

        public Held Plus(int moreExports, long moreBytes) => new(Exports + moreExports, Bytes + moreBytes);
    }
}
