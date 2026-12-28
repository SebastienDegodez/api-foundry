namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The language a typed client of an API is generated in (FR-410): <see cref="Delivered"/>, each language Kiota writes a client
/// in; any other is refused with <see cref="ClientLanguageNotAvailableException"/>. Written as Kiota names it
/// (<c>-l csharp</c>), compared without regard to case. The SDK repositories (EP-007) serve some of them (<see cref="OfSdk"/>).
/// </summary>
public sealed record ClientLanguage
{
    private ClientLanguage(string value, string stack)
    {
        Value = value;
        Stack = stack;
    }

    /// <summary>The language as Kiota names it.</summary>
    public string Value { get; }

    /// <summary>The stack of the SDK of that language, as its branch and its button name it: <c>dotnet</c> (EP-007).</summary>
    public string Stack { get; }

    public static ClientLanguage CSharp { get; } = new("csharp", "dotnet");

    public static ClientLanguage Java { get; } = new("java", "java");

    public static ClientLanguage Python { get; } = new("python", "python");

    public static ClientLanguage TypeScript { get; } = new("typescript", "typescript");

    public static ClientLanguage Go { get; } = new("go", "go");

    public static ClientLanguage Php { get; } = new("php", "php");

    public static ClientLanguage Ruby { get; } = new("ruby", "ruby");

    public static ClientLanguage Dart { get; } = new("dart", "dart");

    /// <summary>The languages a client is generated in, in the order the portal shows them: .NET first.</summary>
    public static IReadOnlyList<ClientLanguage> Delivered { get; } = [CSharp, Java, Python, TypeScript, Go, Php, Ruby, Dart];

    /// <summary>The language of a client this text names; refused when it is not one delivered.</summary>
    public static ClientLanguage Of(string text) => Among(Delivered, text);

    /// <summary>The language of an SDK repository this text names; refused when Foundry holds no SDK repository in it.</summary>
    public static ClientLanguage OfSdk(string text) => Among(SdkLayout.Languages, text);

    private static ClientLanguage Among(IReadOnlyList<ClientLanguage> delivered, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return delivered.FirstOrDefault(language => string.Equals(text.Trim(), language.Value, StringComparison.OrdinalIgnoreCase))
            ?? throw new ClientLanguageNotAvailableException(text, delivered);
    }
}
