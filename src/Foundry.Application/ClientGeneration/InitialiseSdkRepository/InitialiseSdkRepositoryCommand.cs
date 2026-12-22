using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Command: a member of the owner team initialises the SDK repository of an API in a language (PRD of the portal P4.10,
/// EP-007), under an identifier the entry point gives.
/// </summary>
public sealed record InitialiseSdkRepositoryCommand(SdkInitialisationId Id, SdkTarget Target);
