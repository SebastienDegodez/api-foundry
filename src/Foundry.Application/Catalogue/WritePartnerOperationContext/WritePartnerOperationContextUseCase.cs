namespace Foundry.Application.Catalogue;

/// <summary>Handles <see cref="WritePartnerOperationContextQuery"/> (FR-607, FR-201, NFR-02).</summary>
public sealed class WritePartnerOperationContextUseCase(IOperationContextWording wording)
{
    public string Handle(WritePartnerOperationContextQuery query)
    {
        _ = (wording, query);
        return string.Empty;
    }
}
