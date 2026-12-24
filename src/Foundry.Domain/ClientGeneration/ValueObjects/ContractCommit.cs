namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// A commit of the repository of a contract (EP-007), by its whole identifier: 40 lowercase hexadecimal digits, 64 in a
/// repository that names its objects by SHA-256. A branch, a tag or a short identifier, which another commit may answer to
/// later, is refused with <see cref="ContractCommitInvalidException"/>.
/// </summary>
public sealed record ContractCommit
{
    private const int Sha1 = 40;
    private const int Sha256 = 64;

    public ContractCommit(string value)
    {
        Value = value is { Length: Sha1 or Sha256 } && value.All(char.IsAsciiHexDigitLower) ? value : throw new ContractCommitInvalidException(value);
    }

    public string Value { get; }
}
