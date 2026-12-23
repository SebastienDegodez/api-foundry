namespace Foundry.Domain.Catalogue;

/// <summary>
/// A call on the recette of an API (FR-502): the address its owner team declared, then the path and the query string of the
/// request, and nowhere else: a path that would leave the recette is no call (<see cref="CallTarget"/>).
/// </summary>
public sealed record RecetteCall
{
    private RecetteCall(Uri address)
    {
        Address = address;
    }

    /// <summary>The address the call is sent to, under the address of the recette.</summary>
    public Uri Address { get; }

    /// <summary>The call of this path and this query string on <paramref name="recette"/>; none when it would leave the recette.</summary>
    public static RecetteCall? Of(RecetteAddress recette, string path, string query)
    {
        ArgumentNullException.ThrowIfNull(recette);
        return CallTarget.Under(recette.Value, path, query) is { } address ? new(address) : null;
    }
}
