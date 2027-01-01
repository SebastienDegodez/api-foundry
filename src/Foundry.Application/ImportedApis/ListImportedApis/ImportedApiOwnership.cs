using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ImportedApis;

/// <summary>An API Microcks imported and who owns it (API ownership rule, §11 Isolation): its owner and its Microcks labels, none told of an API no team owns (A4.2).</summary>
public sealed record ImportedApiOwnership
{
    public ImportedApiOwnership(ApiIdentity api, ApiOwner owner, IReadOnlyList<string> labels)
    {
        Api = api;
        Owner = owner;
        Labels = owner.IsCommon() ? [] : [.. labels];
    }

    public ApiIdentity Api { get; }

    public ApiOwner Owner { get; }

    public IReadOnlyList<string> Labels { get; }

    /// <summary>Whether its contract describes messages (AsyncAPI) instead of calls.</summary>
    public bool Events { get; init; }

    /// <summary>Whether its contract is a GraphQL schema.</summary>
    public bool GraphQl { get; init; }

    /// <summary>Whether it is a gRPC service, whose contract is a <c>.proto</c> file.</summary>
    public bool Grpc { get; init; }
}
