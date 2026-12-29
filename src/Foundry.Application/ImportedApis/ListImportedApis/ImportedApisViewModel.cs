namespace Foundry.Application.ImportedApis;

/// <summary>
/// Read model: the APIs Microcks offers as input contracts (E1.1), every one of them the person may know of whatever its owner, each with its
/// owner and labels (API ownership rule).
/// </summary>
public sealed record ImportedApisViewModel
{
    public ImportedApisViewModel(IEnumerable<ImportedApiOwnership> apis)
    {
        Apis = [.. apis];
    }

    public IReadOnlyList<ImportedApiOwnership> Apis { get; }
}
