using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « Write this generated document as YAML text. » The keys in their order, nothing added nor reordered; the same
/// document gives the same bytes.
/// </summary>
public interface IGeneratedDocumentWriterGateway
{
    string Write(DocumentMapping document);

    /// <summary>The async twin of <see cref="Write"/>: the same YAML text, written without blocking.</summary>
    ValueTask<string> WriteAsync(DocumentMapping document, CancellationToken cancellationToken);
}
