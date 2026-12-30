namespace Foundry.Domain.Design;

/// <summary>Refusal of a technique that does not suit the methods of a gRPC service.</summary>
public sealed class TechniqueNotForGrpcException(string technique) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TechniqueNotForGrpc";

    public string Technique { get; } = technique;
}
