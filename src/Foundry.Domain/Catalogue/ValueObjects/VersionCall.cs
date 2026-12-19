using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The calls a service named the caller made of a version of an API in the window of a pass (FR-305, FR-303). Names and a number only.</summary>
public sealed record VersionCall(VersionCaller Caller, int Calls)
{
    /// <summary>The calls of this service of this version.</summary>
    public VersionCall(ApiIdentity api, ServiceName service, int calls)
        : this(new VersionCaller(api, service), calls)
    {
    }

    public ApiIdentity Api => Caller.Api;

    public ServiceName Service => Caller.Service;

    /// <summary>Whether these calls are of this version.</summary>
    public bool IsOf(ApiVersion version) => Api.Version == version;
}

/// <summary>A service named the caller of a version of an API.</summary>
public sealed record VersionCaller(ApiIdentity Api, ServiceName Service);
