namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The language a typed client of an API is generated in (FR-410): <c>csharp</c> (.NET), <c>python</c> and <c>java</c> are
/// delivered; any other is refused with <see cref="ClientLanguageNotAvailableException"/>. Written as Kiota names it
/// (<c>-l csharp</c>), compared without regard to case. The SDK repositories (EP-007) serve .NET alone (<see cref="OfSdk"/>).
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

    /// <summary>
    /// Whether the portal offers the client of that language with this proof of the version pinned, or without any (FR-410,
    /// FR-411): Python and Java only once proved. .NET was offered before its first proof, which is shown beside it.
    /// </summary>
    public bool IsOfferedWith(GeneratorProof? proof) => proof is not null || this == CSharp;

    public static ClientLanguage CSharp { get; } = new("csharp", "dotnet");

    public static ClientLanguage Python { get; } = new("python", "python");

    public static ClientLanguage Java { get; } = new("java", "java");

    /// <summary>The languages a client is generated in, .NET first.</summary>
    public static IReadOnlyList<ClientLanguage> Delivered { get; } = [CSharp, Python, Java];

    /// <summary>The language of a client this text names; refused when it is not one delivered.</summary>
    public static ClientLanguage Of(string text) => Among(Delivered, text);

    /// <summary>The language of an SDK repository this text names; refused when Foundry holds no SDK repository in it.</summary>
    public static ClientLanguage OfSdk(string text) => Among([CSharp], text);

    private static ClientLanguage Among(IReadOnlyList<ClientLanguage> delivered, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return delivered.FirstOrDefault(language => string.Equals(text.Trim(), language.Value, StringComparison.OrdinalIgnoreCase))
            ?? throw new ClientLanguageNotAvailableException(text, delivered);
    }
}
