using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The path of a contract file in a repository, written as git names its segments (E1.1).</summary>
public sealed record ContractPath
{
    public ContractPath(string value)
    {
        GitNames.Segments(value, 1);
        Value = value;
    }

    public string Value { get; }
}
