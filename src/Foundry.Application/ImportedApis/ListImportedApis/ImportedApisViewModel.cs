using Foundry.Application.Shared.Design;

namespace Foundry.Application.ImportedApis;

/// <summary>
/// Read model: the APIs Microcks offers as input contracts (E1.1), every one of them whatever its owner, each with its
/// owner and labels (API ownership rule).
/// </summary>
public sealed record ImportedApisViewModel
{
    public ImportedApisViewModel(IEnumerable<OwnedApi> apis)
    {
        Apis = [.. apis];
    }

    public IReadOnlyList<OwnedApi> Apis { get; }
}
