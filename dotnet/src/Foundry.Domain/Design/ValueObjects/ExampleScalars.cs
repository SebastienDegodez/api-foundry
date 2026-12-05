namespace Foundry.Domain.Design;

/// <summary>
/// The scalar values of a named example, as text: those of its request parameters by name (<c>orderId</c>), those of its
/// success body by JSON pointer (<c>/id</c>). Read to choose a coherent example, never written.
/// </summary>
public sealed record ExampleScalars
{
    public ExampleScalars(IReadOnlyDictionary<string, string> parameters, IReadOnlyDictionary<string, string> body)
    {
        Parameters = OrderedMaps.Copy(parameters);
        Body = OrderedMaps.Copy(body);
    }

    /// <summary>The values of the request parameters by name, in contract order.</summary>
    public IReadOnlyDictionary<string, string> Parameters { get; }

    /// <summary>The values of the success body by JSON pointer, in contract order.</summary>
    public IReadOnlyDictionary<string, string> Body { get; }

    public bool Equals(ExampleScalars? other) =>
        other is not null && OrderedMaps.SameEntries(Parameters, other.Parameters) && OrderedMaps.SameEntries(Body, other.Body);

    public override int GetHashCode() => HashCode.Combine(OrderedMaps.EntriesHash(Parameters), OrderedMaps.EntriesHash(Body));
}
