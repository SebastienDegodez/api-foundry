namespace Foundry.Domain.Contract;

/// <summary>
/// The changes of a classification by sign and place (E1.14), so that the changes that may hold one are found among
/// those at the places enclosing it, never by comparing every change with every other. A change is held by a change
/// that is listed itself: a field required under a reference resolved is listed, though the property it belongs to is
/// held by the reference. A change being decided counts as not held, so two changes that would hold each other end,
/// never loop.
/// </summary>
public sealed class ChangeIndex
{
    private static readonly ChangeSign[] Signs = [ChangeSign.Removed, ChangeSign.Added];

    private readonly ILookup<(ChangeSign Sign, FactPlace Place), ContractChange> changes;
    private readonly Dictionary<ContractChange, bool> held = [];

    private ChangeIndex(ILookup<(ChangeSign Sign, FactPlace Place), ContractChange> changes) => this.changes = changes;

    // Stryker disable once Linq : the numbers left aside hold no change, so that the answers are the same with them, in time that is not
    public static ChangeIndex Of(IEnumerable<ContractChange> changes) =>
        new(changes.Where(change => !change.Fact.Facet.Kind.OfANumber).ToLookup(change => (change.Sign, change.Fact.Place)));

    /// <summary>Whether a change that is listed holds this one.</summary>
    public bool Held(ContractChange change)
    {
        if (held.TryGetValue(change, out var known))
        {
            return known;
        }

        held[change] = false;
        held[change] = Holders(change).Any(holder => holder.Holds(change) && !Held(holder) && !Decisive(holder, change));
        return held[change];
    }

    /// <summary>
    /// Its verdict: its own, or the one of the fact it holds at its own place that decides it (a type added where there
    /// was none constrains a request, one more widens it), then the worst of that and of the required flag it holds at
    /// its own place: a property added as required to a request breaks its clients, the type of a new property does not. A type
    /// widened to one that takes the values sent is risky, not breaking.
    /// </summary>
    public ChangeVerdict Verdict(ContractChange change)
    {
        var heldHere = At(change.Sign, change.Fact.Place).Where(change.Holds).ToList();
        var own = heldHere
            .Where(fact => change.Fact.Facet.Kind.DecidedBy(fact.Fact.Facet.Kind))
            .Select(fact => (ChangeVerdict?)fact.Verdict)
            .FirstOrDefault() ?? Coerced(change) ?? change.Verdict;
        return heldHere
            .Where(fact => fact.Fact.Facet.Kind == FacetKind.Required)
            .Select(fact => fact.Verdict)
            .Aggregate(own, ChangeVerdictExtensions.Worst);
    }

    private ChangeVerdict? Coerced(ContractChange change) =>
        At(ChangeSign.Added, change.Fact.Place).Any(change.IsCoercedBy) ? ChangeVerdict.Risky : null;

    private IEnumerable<ContractChange> Holders(ContractChange change) =>
        change.Fact.Place.Enclosing().SelectMany(place => Signs.SelectMany(sign => At(sign, place)));

    /// <summary>
    /// Whether a required flag decides the verdict of the reference resolved that holds it, and is listed beside it: it
    /// breaks a request, and every property between the reference and it is required too (a field required in an
    /// optional object breaks no client that leaves the object out).
    /// </summary>
    private bool Decisive(ContractChange holder, ContractChange change) =>
        holder.Fact.Facet.Kind.HoldsEitherSign && change.Fact.Facet.Kind == FacetKind.Required
        && change.Verdict == ChangeVerdict.Breaking
        && change.Fact.Place.Enclosing().Skip(holder.Fact.Place.Segments.Count)
            .All(place => RequiredHere(change.Sign, place));

    /// <summary>Whether a place between is required, or holds no property nor alternative.</summary>
    private bool RequiredHere(ChangeSign sign, FactPlace place)
    {
        var kinds = At(sign, place).Select(change => change.Fact.Facet.Kind).ToList();
        return kinds.Contains(FacetKind.Required)
            || (!kinds.Contains(FacetKind.Property) && !kinds.Contains(FacetKind.Alternative));
    }

    private IEnumerable<ContractChange> At(ChangeSign sign, FactPlace place) => changes[(sign, place)];
}
