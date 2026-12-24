namespace Foundry.Domain.ClientGeneration;

/// <summary>An SDK a contract was imported for (EP-007): its API and language, and the identifier its forge gave its repository then.</summary>
public sealed record KnownSdk(SdkTarget Target, string RepositoryId);
