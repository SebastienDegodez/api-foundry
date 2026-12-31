namespace Foundry.Domain.Catalogue;

/// <summary>What the mock of a gRPC method answers to the very message of one of its examples.</summary>
public enum GrpcAnswered
{
    /// <summary>This example, its response or its error.</summary>
    Itself,

    /// <summary>Another example, which it finds first, or for want of one it recognises.</summary>
    Another,

    /// <summary>An error of its own: the response it chooses is no message of the contract, or it received several messages, of which it takes one.</summary>
    Failed,

    /// <summary>Nothing, for no client can send it: it is no message of the contract.</summary>
    Unsent,

    /// <summary>A rule written in Microcks or a value it computes decides it, or Foundry could not read the contract: it does not know.</summary>
    Untold,
}
