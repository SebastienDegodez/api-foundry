using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The name of the host a recorded call reached, or a contract is served at, lower-case and without port:
/// <c>api-pastry.preprod.local</c> (E2.17).
/// </summary>
public sealed record HostName
{
    /// <summary>The reason given when the name is blank.</summary>
    public const string Blank = "host-name-blank";

    public HostName(string value)
    {
        var name = PlainText.LowerCaseRoot(PlainText.Strip(value));
        Value = name.Length == 0 ? throw new ArgumentException(Blank, nameof(value)) : name;
    }

    public string Value { get; }
}
