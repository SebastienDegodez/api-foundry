namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A branch of a git repository (<c>main</c>, <c>foundry/order-api-1.3</c>). Shared kernel. Refused with
/// <see cref="RepositoryLocationInvalidException"/> unless it is segments of git names (<see cref="GitNames"/>).
/// </summary>
public sealed record BranchName
{
    public BranchName(string value)
    {
        GitNames.Segments(value, 1);
        Value = value;
    }

    public string Value { get; }
}
