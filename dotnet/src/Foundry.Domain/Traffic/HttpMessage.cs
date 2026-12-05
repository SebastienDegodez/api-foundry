namespace Foundry.Domain.Traffic;

/// <summary>What a request or a response carries besides its line: headers and body.</summary>
public sealed record HttpMessage(Headers Headers, MessageBody? Body)
{
    internal IEnumerable<string> ExposedCredentials() => Headers.ExposedCredentials();

    internal HttpMessage WithoutCredentials() => new(Headers.WithoutCredentials(), Body);
}
