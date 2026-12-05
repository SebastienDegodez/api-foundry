namespace Foundry.Domain.Proposal;

/// <summary>
/// One value of a review item and where it came from (E1.8): its path in the example (<c>response.body.price</c>),
/// and the value as JSON text with its origin (<c>contract</c>, <c>generators.format v1</c>).
/// </summary>
public sealed record ValueProvenance(string Path, SourcedValue Sourced)
{
    public ValueProvenance(string path, string value, string origin)
        : this(path, new SourcedValue(value, origin))
    {
    }

    public string Value()
    {
        return Sourced.Value;
    }

    public string Origin()
    {
        return Sourced.Origin;
    }
}
