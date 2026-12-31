namespace Foundry.Domain.Catalogue;

/// <summary>
/// The <c>grpcurl</c> command that calls a method (FR-105), each text of the contract and of an example within one word of the shell. Without the
/// address of the mock, it reads the one the person gives in <c>MOCK_GRPC</c>, never one Foundry would guess.
/// </summary>
internal static class GrpcCommand
{
    internal static string Of(GrpcMockAddress? mock, string path, string message) =>
        $"grpcurl{(mock is { IsEncrypted: true } ? string.Empty : " -plaintext")} \\\n  -d {ShellWord.Of(message)} \\\n  {(mock is null ? "\"$MOCK_GRPC\"" : ShellWord.Of(mock.Value))} {ShellWord.Of(path)}";
}
