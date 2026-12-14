namespace Foundry.Application.Design.Published;

/// <summary>Published language: a contract as its name and its text.</summary>
public sealed record PublishedContractDocument(string Name, string Content);

/// <summary>Published language: a Gherkin feature file as its repository path and its text.</summary>
public sealed record PublishedFeatureDocument(string Path, string Content);

/// <summary>Published language: how the calls of a journey are correlated (§14 H9): the business header, and whether <c>trace_id</c> stands in.</summary>
public sealed record PublishedCorrelation(string Header, bool TraceFallback);
