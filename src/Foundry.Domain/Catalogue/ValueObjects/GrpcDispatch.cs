namespace Foundry.Domain.Catalogue;

/// <summary>How the mock of a gRPC method chooses, among its examples, the one it answers a message with.</summary>
public enum GrpcDispatch
{
    /// <summary>By the values of some fields of the message; it answers with one of its examples all the same when it recognises none.</summary>
    Fields,

    /// <summary>It does not tell the messages apart: the same example answers each of them.</summary>
    Same,

    /// <summary>By a rule its team wrote in Microcks, or by a contract Foundry could not read: it does not know.</summary>
    Untold,
}
