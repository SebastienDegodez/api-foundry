using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « Write this generated document as YAML text. » The keys in their order, nothing added nor reordered; the same
/// document gives the same bytes.
/// </summary>
public interface IGeneratedDocumentWriterGateway
{
    ValueTask<string> WriteAsync(DocumentMapping document, CancellationToken cancellationToken);
}
