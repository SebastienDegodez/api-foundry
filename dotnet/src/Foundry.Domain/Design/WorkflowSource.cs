namespace Foundry.Domain.Design;

/// <summary>
/// The source description of a workflow (Arazzo <c>sourceDescriptions</c>): its name (<c>order-api</c>) and where the
/// contract lies beside the <c>arazzo/</c> folder (<c>../order-api-1.3.yaml</c>).
/// </summary>
public sealed record WorkflowSource(string Name, string Location);
