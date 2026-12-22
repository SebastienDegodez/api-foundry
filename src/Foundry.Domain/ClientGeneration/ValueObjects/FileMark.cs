namespace Foundry.Domain.ClientGeneration;

/// <summary>What tells that a file of a repository changed: two marks of one file differ once it was written, or once it leads elsewhere when it is a link.</summary>
public sealed record FileMark
{
    public FileMark(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }

    public string Value { get; }
}
