using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A <see cref="Phrase"/> said in a language with the words of the portal (<see cref="IOperationContextWording"/>): a text
/// as it is, a label with its parameters said first, a label or its fallback, or phrases said one after another. The
/// context of an operation, that of an API and the index of the catalogue say their phrases so.
/// </summary>
internal static class PhraseSaying
{

    public static string Said(this IOperationContextWording wording, Phrase phrase, Language language) => phrase switch
    {
        Written written => written.Value,
        Labelled labelled => wording.Label(language, labelled.Key, [.. labelled.Parameters.Select(parameter => wording.Said(parameter, language))]),
        LabelledOr labelled => wording.LabelOr(language, labelled.Key, labelled.Fallback),
        LabelledIfAny labelled => wording.Has(language, labelled.Key)
            ? wording.Said(Phrase.Label(labelled.Key, [.. labelled.Parameters]), language)
            : wording.Said(labelled.Otherwise, language),
        _ => string.Concat(((Sequence)phrase).Parts.Select(part => wording.Said(part, language))),
    };
}
