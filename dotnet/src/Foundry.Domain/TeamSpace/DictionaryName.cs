namespace Foundry.Domain.TeamSpace;

/// <summary>The file name of a dictionary of a team folder, such as <c>iban-fr.csv</c>.</summary>
public sealed record DictionaryName
{
    public DictionaryName(string value)
    {
        Value = string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("A dictionary has a name", nameof(value)) : value;
    }

    public string Value { get; }
}
