namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The language a typed client of an API is generated in (FR-410): only <c>csharp</c> is delivered, .NET first; any other
/// language is refused with <see cref="ClientLanguageNotAvailableException"/> until its story delivers it (EP-004-S02 Q1).
/// Written as Kiota names it (<c>-l csharp</c>), compared without regard to case.
/// </summary>
public sealed record ClientLanguage
{
    private const string Delivered = "csharp";

    private ClientLanguage(string value, string stack)
    {
        Value = value;
        Stack = stack;
    }

    /// <summary>The language as Kiota names it.</summary>
    public string Value { get; }

    /// <summary>The stack of the SDK of that language, as its branch and its button name it: <c>dotnet</c> (EP-007).</summary>
    public string Stack { get; }

    /// <summary>.NET, the one language delivered.</summary>
    public static ClientLanguage CSharp { get; } = new(Delivered, "dotnet");

    /// <summary>The language this text names; refused when it is not one delivered.</summary>
    public static ClientLanguage Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return string.Equals(text.Trim(), Delivered, StringComparison.OrdinalIgnoreCase)
            ? CSharp
            : throw new ClientLanguageNotAvailableException(text);
    }
}
