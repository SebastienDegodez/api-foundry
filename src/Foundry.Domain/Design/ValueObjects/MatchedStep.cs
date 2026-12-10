using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A step matched by a step pattern: the operation of the pattern and the values of its named captures
/// (<c>status: PAID</c>), in pattern order.
/// </summary>
public sealed class MatchedStep
{
    public MatchedStep(OperationKey operation, IEnumerable<KeyValuePair<string, string>> captures)
    {
        Operation = operation;
        Captures = new OrderedDictionary<string, string>(captures);
    }

    public OperationKey Operation { get; }

    /// <summary>The named captures, in pattern order.</summary>
    public IReadOnlyDictionary<string, string> Captures { get; }
}
