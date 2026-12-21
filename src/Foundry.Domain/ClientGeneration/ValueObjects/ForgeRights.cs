namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The rights Foundry's application holds in writing on a repository, as its forge grants them (<c>contents</c>,
/// <c>pull_requests</c>, <c>workflows</c>), read on its installation, without any token of a person (EP-007). An SDK
/// repository needs the three: the initialisation writes its code and its CI in a pull request.
/// </summary>
public sealed class ForgeRights
{
    /// <summary>The rights an SDK repository needs in writing, in the order a refusal names them.</summary>
    private static readonly string[] SdkNeeds = ["contents", "pull_requests", "workflows"];

    private readonly HashSet<string> writable;

    public ForgeRights(IEnumerable<string> writable)
    {
        ArgumentNullException.ThrowIfNull(writable);
        this.writable = new HashSet<string>(writable, StringComparer.Ordinal);
    }

    /// <summary>Refused with <see cref="SdkRepositoryRightMissingException"/>, naming each right missing (<c>workflows: write</c>), when one is.</summary>
    public void RequireSdkWrites()
    {
        var missing = SdkNeeds.Where(right => !writable.Contains(right)).Select(right => right + ": write").ToArray();
        if (missing.Length > 0)
        {
            throw new SdkRepositoryRightMissingException(missing);
        }
    }
}
