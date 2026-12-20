using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The examples a merged pull request delivered for one operation of the API, on the page of the API (EP-001-S24, FR-104):
/// how the page names the operation, its key, its group, and its examples, reviewed then those of the team's rule.
/// </summary>
public sealed record ApiOperationExamplesViewModel(string Operation, string Key, string? Group, OperationExamplesViewModel Examples)
{
    /// <summary>The examples of this operation among those of its API.</summary>
    public static ApiOperationExamplesViewModel Of(CatalogueOperation operation, ApiExamples examples) =>
        new(operation.Name, operation.Key, operation.Group, OperationExamplesViewModel.Of(examples, new OperationKey(operation.Key)));

    /// <summary>Whether a merged pull request delivered at least one example of the operation.</summary>
    public bool Any() => Examples.Reviewed.Count + Examples.Automatic.Count > 0;
}
