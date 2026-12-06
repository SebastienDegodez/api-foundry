using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The paths of one lifecycle (E3.5), and the <c>path</c> omission when a bound stopped their search.</summary>
public sealed record LifecyclePaths(ValueList<LifecyclePath> Paths, WorkflowOmission Omission);
