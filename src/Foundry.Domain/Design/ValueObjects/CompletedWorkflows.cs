using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The workflows of an existing Arazzo completed with examples (E3.8), and the new examples designed for them, to
/// propose for review.
/// </summary>
public sealed record CompletedWorkflows(ValueList<CompletedWorkflow> Workflows, ExampleSet Designed);
