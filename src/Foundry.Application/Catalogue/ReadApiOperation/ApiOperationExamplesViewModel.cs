namespace Foundry.Application.Catalogue;

/// <summary>
/// The examples a merged pull request delivered for one operation of the API, on the page of the API (EP-001-S24, FR-104):
/// how the page names the operation, its key, its group, and its examples, reviewed then those of the team's rule.
/// </summary>
public sealed record ApiOperationExamplesViewModel(string Operation, string Key, string? Group, OperationExamplesViewModel Examples);
