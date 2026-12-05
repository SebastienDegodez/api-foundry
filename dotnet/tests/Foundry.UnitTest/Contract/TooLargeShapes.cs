using Foundry.Application.Contract;
using Foundry.Domain.Contract;

namespace Foundry.UnitTest.Contract;

/// <summary>The shape reader of a scenario: the real one, except for the texts it is told are too large to compare.</summary>
internal sealed class TooLargeShapes(IContractShapes real) : IContractShapes
{
    private readonly HashSet<string> tooLarge = [];

    public void Refuse(string content) => tooLarge.Add(content);

    public ContractShape Shape(string content) =>
        tooLarge.Contains(content) ? throw new ContractNotReadableException(ContractNotReadableReason.TooLarge) : real.Shape(content);
}
