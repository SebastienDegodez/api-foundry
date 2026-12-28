using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The guides of an API a pass could not read: those kept before stay.</summary>
public sealed class ApiGuidesNotReadException(ApiName api, Exception reason) : Exception("The guides of " + api.Value + " were not read: " + reason.Message, reason);
