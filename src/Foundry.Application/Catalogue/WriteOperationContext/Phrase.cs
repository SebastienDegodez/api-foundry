namespace Foundry.Application.Catalogue;

/// <summary>
/// A phrase of the context of an operation, not yet said in a language: a label of the page with its parameters
/// (« requis », « de {0} à {1} »), a label or, when Foundry has no word for it, the text of the contract, a text as it
/// is (a name, a value of the contract), or phrases said one after another. <see cref="WriteOperationContextUseCase"/>
/// says it with the words of the page (<see cref="IOperationContextWording"/>): the core decides which words, never their
/// text.
/// </summary>
internal abstract record Phrase
{
    public static Phrase Label(string key, params Phrase[] parameters) => new Labelled(key, parameters);

    public static Phrase LabelOr(string key, string fallback) => new LabelledOr(key, fallback);

    /// <summary>A label of the page with its parameters when the language has one, else <paramref name="otherwise"/>.</summary>
    public static Phrase LabelIfAny(string key, IReadOnlyList<Phrase> parameters, Phrase otherwise) => new LabelledIfAny(key, parameters, otherwise);

    public static Phrase Text(string text) => new Written(text);

    public static Phrase Joined(params Phrase[] parts) => new Sequence(parts);

    /// <summary>The phrases one after another, <paramref name="separator"/> between two of them.</summary>
    public static Phrase Separated(Phrase separator, IEnumerable<Phrase> phrases) =>
        new Sequence([.. phrases.SelectMany((phrase, index) => index == 0 ? [phrase] : (Phrase[])[separator, phrase])]);

    public static implicit operator Phrase(string text) => Text(text);
}

/// <summary>A label of the page and its parameters.</summary>
internal sealed record Labelled(string Key, IReadOnlyList<Phrase> Parameters) : Phrase;

/// <summary>A label of the page or, when Foundry has none, the text of the contract.</summary>
internal sealed record LabelledOr(string Key, string Fallback) : Phrase;

/// <summary>A label of the page and its parameters, or another phrase when the language has no such label.</summary>
internal sealed record LabelledIfAny(string Key, IReadOnlyList<Phrase> Parameters, Phrase Otherwise) : Phrase;

/// <summary>A text written as it is.</summary>
internal sealed record Written(string Value) : Phrase;

/// <summary>Phrases said one after another.</summary>
internal sealed record Sequence(IReadOnlyList<Phrase> Parts) : Phrase;
