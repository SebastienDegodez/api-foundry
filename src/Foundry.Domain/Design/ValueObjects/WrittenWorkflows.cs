using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The workflows an existing Arazzo document writes, in document order, as the <c>ArazzoReader</c> gateway reads them
/// (E3.8), and the source descriptions it declares.
/// </summary>
public sealed record WrittenWorkflows(ValueList<WrittenWorkflow> Workflows, ValueList<WrittenSource> Sources)
{
    /// <summary>Workflows that name no source description.</summary>
    public WrittenWorkflows(ValueList<WrittenWorkflow> workflows)
        : this(workflows, [])
    {
    }
}
