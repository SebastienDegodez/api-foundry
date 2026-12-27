namespace Foundry.Domain.Design;

/// <summary>
/// What a request of an operation must send (#626): the parameters the contract marks required, by name, and the credential
/// its security requires; none of either when the contract asks for nothing. With them, the headers it declares (#965).
/// </summary>
public sealed record RequestRequirements
{
    private readonly RequestHeaders sent;

    public RequestRequirements(IReadOnlyList<string> parameters, RequiredCredential? credential)
    {
        Parameters = parameters;
        sent = new RequestHeaders(HeaderSpecifications.None(), credential);
    }

    public IReadOnlyList<string> Parameters { get; }

    public RequiredCredential? Credential => sent.Credential;

    /// <summary>The headers a request declares, its credential left out.</summary>
    public HeaderSpecifications Headers
    {
        get => sent.Declared;
        init => sent = sent with { Declared = value };
    }

    public static RequestRequirements None() => new([], null);

    /// <summary>What a request sends as headers: those the contract declares, and its credential.</summary>
    private sealed record RequestHeaders(HeaderSpecifications Declared, RequiredCredential? Credential);
}
