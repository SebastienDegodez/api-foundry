using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The generation of a typed client, planned: the API and the text of its contract as the catalogue served it, the language
/// as Kiota names it, the class, namespace and folder of the client, and the version of Kiota that writes it; the file,
/// relative to the root of the repository, the contract is handed to Kiota in, and the paths Kiota includes and excludes
/// (none of either: the complete client); the version of Kiota that wrote the lock when it is not the pinned one, which
/// writes it again.
/// </summary>
public sealed record ApiClientPlanViewModel(
    ApiIdentity Api,
    string Contract,
    string Language,
    string ClassName,
    string Namespace,
    string Folder,
    string GeneratorVersion)
{
    public required string ContractFile { get; init; }

    public IReadOnlyList<string> IncludePaths { get; init; } = [];

    public IReadOnlyList<string> ExcludePaths { get; init; } = [];

    /// <summary>The version of Kiota that wrote the lock, when it is not <see cref="GeneratorVersion"/>; none otherwise.</summary>
    public string? LockedGeneratorVersion { get; init; }

    /// <summary>The address the code calls by itself, for a contract the person holds; none when it gives none that can be called.</summary>
    public string? Address { get; init; }

    /// <summary>The packages the code of the client needs, as Kiota lists them for its language.</summary>
    public IReadOnlyList<ClientPackage> Packages { get; init; } = [];

    /// <summary>The generation of this client from this contract, with these filters, by the pinned generator.</summary>
    internal static ApiClientPlanViewModel Of(ServedClientContract contract, ClientName name, GenerationFilters filters, PinnedGenerator generator) =>
        new(contract.Api, contract.Content, name.Language.Value, name.ClassName, name.Namespace, name.Folder, generator.Version.Value)
        {
            ContractFile = new ContractFile(name, contract.Api.Version).RepositoryPath,
            IncludePaths = filters.Included.Patterns(),
            ExcludePaths = filters.Excluded.Patterns(),
            Address = contract.Address?.Value,
        };
}
