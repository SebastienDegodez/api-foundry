using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>An imported API and who owns it (API ownership rule, §11 Isolation).</summary>
public sealed record OwnedApi
{
    public OwnedApi(ApiIdentity api, ApiOwner owner, IReadOnlyList<string> labels)
    {
        Api = api;
        Owner = owner;
        Labels = [.. labels];
    }

    public ApiIdentity Api { get; }

    public ApiOwner Owner { get; }

    public IReadOnlyList<string> Labels { get; }

    /// <summary>When Microcks last imported the API's main artifact; none when Microcks gives no date.</summary>
    public DateTimeOffset? ImportedAt { get; init; }
}
