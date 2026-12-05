namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Which API, in which version: « API Pastry » 2.0. Shared kernel: the contract Test design reads and the proposal it
/// submits name the same API.
/// </summary>
public sealed record ApiIdentity(ApiName Name, ApiVersion Version)
{
    public static ApiIdentity Of(string name, string version) => new(new ApiName(name), new ApiVersion(version));

    /// <summary>Name and version as people read them: <c>API Pastry 2.0</c>.</summary>
    public string DisplayName() => Name.Value + " " + Version.Value;
}
