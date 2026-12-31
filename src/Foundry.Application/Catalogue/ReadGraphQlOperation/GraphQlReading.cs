using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>What Foundry knows of an operation of a GraphQL API, or of its schema.</summary>
public enum GraphQlReading
{
    /// <summary>It is described.</summary>
    Read,

    /// <summary>Its description waits for the next pass: the last one was made before Foundry read the schemas.</summary>
    Awaited,

    /// <summary>Microcks holds no schema of the API, or one Foundry cannot read.</summary>
    Unreadable,

    /// <summary>The schema does not describe this operation, though Microcks serves it.</summary>
    Undescribed,

    /// <summary>The schema says more of this operation than a page can hold.</summary>
    TooLarge,

    /// <summary>The schema is read, and Microcks serves none of its operations: it declares subscriptions alone, or renames its root types.</summary>
    Unserved,
}

/// <summary>What the reading of a kept schema is, and the GraphQL API a person asks for.</summary>
internal static class GraphQlReadings
{
    internal static GraphQlReading Of(CatalogueGraphQl? kept) => kept switch
    {
        null => GraphQlReading.Awaited,
        { Readable: false } => GraphQlReading.Unreadable,
        _ => GraphQlReading.Read,
    };

    /// <summary>The same for the page of the API, which says why it lists no operation though the schema is read.</summary>
    internal static GraphQlReading Of(CatalogueGraphQl? kept, IReadOnlyList<CatalogueOperation> served) =>
        Of(kept) is GraphQlReading.Read && served.Count == 0 ? GraphQlReading.Unserved : Of(kept);

    /// <summary>The version in force of this GraphQL API, as the person sees the catalogue: never one of another protocol, only proposed, or no team owns.</summary>
    internal static ApiIdentity GraphQlApi(this InternalCatalogue? last, ApiName name)
    {
        if (last?.Entries.Named(name) is not { Proposal: null } entry || !entry.Api.ServesGraphQl())
        {
            throw new ApiNotInCatalogueException(name);
        }

        last.RequireOwned(name);
        return entry.Api.Identity;
    }
}
