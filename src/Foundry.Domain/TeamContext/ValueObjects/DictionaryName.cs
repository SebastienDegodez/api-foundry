using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The file name of a dictionary of a team folder, such as <c>iban-fr.csv</c>.</summary>
public sealed record DictionaryName
{
    /// <summary>The reason given when a dictionary has no name.</summary>
    public const string Unnamed = "unnamed-dictionary";

    public DictionaryName(string value)
    {
        Value = string.IsNullOrWhiteSpace(value) ? throw new ArgumentException(Unnamed, nameof(value)) : value;
    }

    public string Value { get; }
}
