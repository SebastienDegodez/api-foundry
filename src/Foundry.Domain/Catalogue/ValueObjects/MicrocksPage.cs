using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The page of an operation in the console of Microcks (P1.4), unfolded on its examples: the address of Microcks as the browser
/// reaches it, then <c>/#/services/</c>, the name of the API and its version, and the operation as Microcks names it
/// (<c>POST /refunds</c>). The one place that writes this address, each of its parts escaped.
/// </summary>
public sealed record MicrocksPage
{
    private MicrocksPage(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The page of this operation of this API in the Microcks at this address.</summary>
    public static MicrocksPage Of(Uri microcks, ApiIdentity api, OperationKey operation)
    {
        ArgumentNullException.ThrowIfNull(microcks);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operation);
        return new(microcks.AbsoluteUri.TrimEnd('/') + "/#/services/" + Uri.EscapeDataString(api.Name.Value) + ":" + Uri.EscapeDataString(api.Version.Value)
            + "?operation=" + Uri.EscapeDataString(operation.Value));
    }

    /// <summary>The same page, on this example of the operation.</summary>
    public MicrocksPage Showing(string example) => new(Value + "&exchange=" + Uri.EscapeDataString(example));
}
