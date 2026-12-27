namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The APIs a team space owns, which stop its archiving until another space owns them (A2.2): the names of those the administrator may be
/// told of, and how many private ones they may not (A5.2), since these stop it too. Shared kernel.
/// </summary>
public sealed record ApisToTransfer
{
    public ApisToTransfer(IEnumerable<ApiName> told, int untold)
    {
        Told = [.. told.Distinct().OrderBy(api => api.Value, StringComparer.Ordinal)];
        Untold = untold;
    }

    /// <summary>Those the administrator may be told of, each once, by name.</summary>
    public ValueList<ApiName> Told { get; }

    /// <summary>How many more there are, private to the space.</summary>
    public int Untold { get; }

    /// <summary>How many there are.</summary>
    public int Count => Told.Count + Untold;
}
