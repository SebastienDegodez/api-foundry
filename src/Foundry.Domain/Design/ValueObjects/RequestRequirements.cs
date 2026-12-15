namespace Foundry.Domain.Design;

/// <summary>
/// What a request of an operation must send (#626): the parameters the contract marks required, by name, and the credential
/// its security requires; none of either when the contract asks for nothing.
/// </summary>
public sealed record RequestRequirements(IReadOnlyList<string> Parameters, RequiredCredential? Credential)
{
    public static RequestRequirements None() => new([], null);
}
