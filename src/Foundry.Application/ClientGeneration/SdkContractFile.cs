namespace Foundry.Application.ClientGeneration;

/// <summary>A contract as its repository holds it, byte for byte (EP-007).</summary>
public sealed record SdkContractFile(ReadOnlyMemory<byte> Content);
