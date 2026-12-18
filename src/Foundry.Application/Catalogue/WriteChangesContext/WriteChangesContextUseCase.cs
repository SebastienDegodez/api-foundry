namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteChangesContextQuery"/> (FR-201, FR-301, FR-304, NFR-03, NFR-05): the « Changements » page of an
/// API written in Markdown for an agent, with the words of the page (<see cref="IOperationContextWording"/>).
/// </summary>
public sealed class WriteChangesContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteChangesContextQuery query) => wording.LabelOr(query.Language, string.Empty, string.Empty);
}
