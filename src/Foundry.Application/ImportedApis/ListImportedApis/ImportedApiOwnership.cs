using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ImportedApis;

/// <summary>An API Microcks imported and who owns it (API ownership rule, §11 Isolation): its owner and its Microcks labels.</summary>
public sealed record ImportedApiOwnership
{
    public ImportedApiOwnership(ApiIdentity api, ApiOwner owner, IReadOnlyList<string> labels)
    {
        Api = api;
        Owner = owner;
        Labels = [.. labels];
    }

    public ApiIdentity Api { get; }

    public ApiOwner Owner { get; }

    public IReadOnlyList<string> Labels { get; }
}
