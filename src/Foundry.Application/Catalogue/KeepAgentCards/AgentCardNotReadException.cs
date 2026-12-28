using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The card of the agent of an API a pass could not read: the one kept before stays.</summary>
public sealed class AgentCardNotReadException(ApiName api, Exception reason) : Exception("The agent card of " + api.Value + " was not read: " + reason.Message, reason);
