using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What an agent reads at once of a contract (FR-204): a part of its text, and the first lines that contain the word it looks for.</summary>
public sealed record ContractExcerpt(ContractPart Part, ValueList<int> Found)
{
    public static ContractExcerpt Of(string contract, ExcerptAsked asked)
    {
        var lines = ContractLines.Of(contract);
        var found = lines.Containing(asked.Containing);
        return new(lines.StartingAt(asked.StartWith(found)), found);
    }
}
