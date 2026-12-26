using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Command: an administrator gives Foundry the repository they created on their forge, to hold the SDK of one API in one
/// language (PRD of the portal P4, P4.10; EP-007), under an identifier the entry point gives, and by the name it knows them by.
/// </summary>
public sealed record GiveSdkRepositoryCommand(SdkRepositoryId Id, SdkRepository Repository, string Person);
