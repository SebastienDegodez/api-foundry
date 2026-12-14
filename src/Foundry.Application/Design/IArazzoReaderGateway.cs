using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « Read the workflows of this existing Arazzo document. » (E3.8): each workflow's id and steps, each step's
/// <c>stepId</c>, its <c>operationId</c> or <c>operationPath</c>, its parameter values, outputs and success criteria as
/// written. The document is untrusted: bounded, checked by <c>arazzo-1.1</c> first, and nothing it references is fetched.
/// Refuses a document it cannot read so with <see cref="ArazzoNotReadableException"/>.
/// </summary>
public interface IArazzoReaderGateway
{
    WrittenWorkflows Read(ArazzoDocument document);

    /// <summary>The async twin of <see cref="Read"/>: the same workflows, read without blocking.</summary>
    ValueTask<WrittenWorkflows> ReadAsync(ArazzoDocument document, CancellationToken cancellationToken);
}
