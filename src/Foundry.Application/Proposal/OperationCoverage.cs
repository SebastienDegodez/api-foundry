using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The coverage of one operation: the techniques of the items that would leave for it, once each, in item order, none when
/// no item covers it.
/// </summary>
public sealed record OperationCoverage(OperationKey Operation, ValueList<TechniqueCode> Techniques)
{
    /// <summary>Whether a nominal example covers it.</summary>
    public bool HasNominal() => Techniques.Any(technique => technique.IsNominal());

    /// <summary>Whether an example of a declared error response covers it.</summary>
    public bool HasError() => Techniques.Any(technique => technique.AnswersError());
}
