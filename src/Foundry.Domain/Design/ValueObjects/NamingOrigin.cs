using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Where the name of a path parameter comes from and what tells it: the API of the contract (<c>Order API 1.3</c>), the
/// dictionary (<c>customers.csv</c>), the segment before it (<c>carts</c>), or nothing for a person's own name (E2.8).
/// </summary>
public sealed record NamingOrigin(NamingSource Source, string Detail)
{
    internal static NamingOrigin Contract(ApiIdentity api) => new(NamingSource.Contract, api.DisplayName());

    internal static NamingOrigin Dictionary(string name) => new(NamingSource.Dictionary, name);

    internal static NamingOrigin PreviousSegment(string segment) => new(NamingSource.PreviousSegment, segment);

    /// <summary>A name a person wrote in a correction (E2.12).</summary>
    public static NamingOrigin Person() => new(NamingSource.Person, "");
}
