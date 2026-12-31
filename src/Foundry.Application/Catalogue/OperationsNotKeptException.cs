using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>A pass of the catalogue could not keep the operations of this API: those kept before stay, and those of the other APIs are kept.</summary>
public sealed class OperationsNotKeptException(ApiName api, Exception reason)
    : Exception($"The operations of {api.Value} could not be kept", reason);
