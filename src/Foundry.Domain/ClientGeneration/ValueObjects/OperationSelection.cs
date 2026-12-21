namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The operations a person asks a client for with <c>--ops</c> (EP-004-S04): each name once, in the order typed, whether
/// given in one list separated by commas (<c>refunds.create,refunds.get</c>) or option after option.
/// </summary>
public sealed record OperationSelection
{
    private OperationSelection(IReadOnlyList<ClientOperationId> names)
    {
        Names = names;
    }

    public IReadOnlyList<ClientOperationId> Names { get; }

    /// <summary>The operations these texts name; none when they name none, and the whole client is then asked.</summary>
    public static OperationSelection? Of(IEnumerable<string> texts)
    {
        IReadOnlyList<ClientOperationId> names = [.. texts
            .SelectMany(text => text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Distinct(StringComparer.Ordinal)
            .Select(name => new ClientOperationId(name))];
        return names.Count == 0 ? null : new OperationSelection(names);
    }
}
