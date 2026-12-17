namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WriteApiContextQuery"/> (FR-201, NFR-02, NFR-03, NFR-05): the card of an API in the catalogue and its
/// page written in Markdown for an agent, with the address of the Markdown of each of its operations.
/// </summary>
public sealed class WriteApiContextUseCase(IOperationContextWording wording)
{
    public string Handle(WriteApiContextQuery query)
    {
        _ = wording;
        _ = query;
        return string.Empty;
    }
}
