namespace Foundry.Domain.Catalogue;

/// <summary>The call of an example of a gRPC method: its message, as JSON, and what the mock answers to it (FR-104, FR-105).</summary>
public sealed record GrpcExampleCall(string Message, GrpcAnswered Answered)
{
    /// <summary>The call of this method as a command to copy; none when the mock is known to answer it with something else than its example.</summary>
    public string? CommandTo(GrpcMockAddress? mock, string path) =>
        Answered is GrpcAnswered.Itself or GrpcAnswered.Untold ? GrpcCommand.Of(mock, path, Message) : null;
}
