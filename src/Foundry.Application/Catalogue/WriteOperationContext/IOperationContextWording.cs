using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the words of the context of an operation in a language (FR-201, NFR-05): the same labels as the page of the
/// operation, by their keys (<c>ui.operations.*</c>), and those of the Markdown alone; the context of an API and the index of
/// the catalogue read the words of the card in the catalogue (<c>ui.catalogue.*</c>) through it too (EP-002-S02). The entry
/// point owns the message files, the core lays the context out.
/// </summary>
public interface IOperationContextWording
{
    /// <summary>The label of this key with its parameters written in; the key itself when the language has none.</summary>
    string Label(Language language, string key, params string[] parameters);

    /// <summary>The label of this key, or the fallback when the language has none (a technique of no label, shown as is).</summary>
    string LabelOr(Language language, string key, string fallback);

    /// <summary>Whether the language has a label of this key: the page words a change by its verdict only when it has one.</summary>
    bool Has(Language language, string key);
}
