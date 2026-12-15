using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What techniques report instead of designing an example, in design order: the notices on operations (E1.2) and the
/// declared error responses no request of the contract reaches (#626).
/// </summary>
public sealed record DesignNotices(ValueList<DesignNotice> OnOperations, ValueList<UnreachableError> OnErrors)
{
    /// <summary>This report followed by the other one.</summary>
    internal DesignNotices Plus(DesignNotices other) =>
        new(OnOperations.Concat(other.OnOperations).ToValueList(), OnErrors.Concat(other.OnErrors).ToValueList());
}
