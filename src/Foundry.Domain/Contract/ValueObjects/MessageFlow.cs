namespace Foundry.Domain.Contract;

/// <summary>Which way the data of a fact flows (E1.14): in a request, what a client sends; in a response, what it receives.</summary>
public enum MessageFlow
{
    Request,
    Response,

    /// <summary>What a client both sends and receives, told once: a message of a gRPC service.</summary>
    Both,
}
