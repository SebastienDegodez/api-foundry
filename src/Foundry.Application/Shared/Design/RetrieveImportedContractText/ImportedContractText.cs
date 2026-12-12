namespace Foundry.Application.Shared.Design;

/// <summary>
/// The contract of an API imported into Microcks, as Microcks holds it: the name of its artifact and its text, raw; no type
/// of the Test design domain leaves through it.
/// </summary>
public sealed record ImportedContractText(string Artifact, string Content);
