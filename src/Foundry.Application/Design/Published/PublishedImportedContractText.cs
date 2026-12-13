namespace Foundry.Application.Design.Published;

/// <summary>Published language: the text of an imported contract, raw, as Microcks holds it (its artifact name and content).</summary>
public sealed record PublishedImportedContractText(string Artifact, string Content);
