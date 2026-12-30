using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>What Foundry knows of a method of a gRPC service, or of its contract.</summary>
public enum GrpcReading
{
    /// <summary>It is described.</summary>
    Read,

    /// <summary>Its description waits for the next pass: the last one was made before Foundry read the gRPC services.</summary>
    Awaited,

    /// <summary>Microcks holds no contract of the service, or one Foundry cannot read.</summary>
    Unreadable,

    /// <summary>The contract does not describe this method, though Microcks serves it.</summary>
    Undescribed,

    /// <summary>The contract says more of this method than a page can hold.</summary>
    TooLarge,
}

/// <summary>What the reading of a kept contract is, and the gRPC service a person asks for.</summary>
internal static class GrpcReadings
{
    internal static GrpcReading Of(CatalogueGrpc? kept) => kept switch
    {
        null => GrpcReading.Awaited,
        { Readable: false } => GrpcReading.Unreadable,
        _ => GrpcReading.Read,
    };

    /// <summary>The version in force of this gRPC service, as the person sees the catalogue: never an API of another protocol, only proposed, or no team owns.</summary>
    internal static ApiIdentity GrpcService(this InternalCatalogue? last, ApiName name)
    {
        if (last?.Entries.Named(name) is not { Proposal: null } entry || !entry.Api.ServesGrpc())
        {
            throw new ApiNotInCatalogueException(name);
        }

        last.RequireOwned(name);
        return entry.Api.Identity;
    }
}
