using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The success criteria of a step: the success status of its operation, then a value of each enumerated field the step
/// names.
/// </summary>
public sealed record StepCriteria(SuccessStatus Status, ValueList<FieldCriterion> Fields)
{
    /// <summary>As Arazzo writes them: <c>$statusCode == 200</c>.</summary>
    public IReadOnlyList<string> Conditions() =>
        Fields.Select(field => field.Condition()).Prepend("$statusCode == " + Status.Code).ToList();
}
