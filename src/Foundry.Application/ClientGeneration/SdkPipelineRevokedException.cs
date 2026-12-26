using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The pipeline of the SDK repository of this API was revoked by who manages it, or by an administrator (EP-007): it reads no contract, and Foundry
/// starts it no more, until it is authorised again. Never told to who asks for the contract, who is refused as anyone else.
/// </summary>
public sealed class SdkPipelineRevokedException(ApiName api) : Exception("SdkPipelineRevoked: " + api.Value);
