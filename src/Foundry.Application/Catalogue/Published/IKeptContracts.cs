using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue: the contract (OpenAPI, or AsyncAPI) of each API the last pass kept, so that another context
/// judges it without asking Microcks again. Implemented by <c>KeptContracts</c> of the catalogue.
/// </summary>
public interface IKeptContracts
{
    /// <summary>The APIs with a contract Foundry scores, each in the version the catalogue shows: never one whose contract is only proposed; none before the first pass.</summary>
    Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken);

    /// <summary>The contract of this version of the API, as the last pass that read it kept it; none while no pass kept it.</summary>
    Task<KeptContract?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}

/// <summary>The text of a contract a pass kept, and the pass that read it in Microcks: the passes after it, when they could not read it, leave it as it is.</summary>
public sealed record KeptContract(string Text, DateTimeOffset ReadAt);
