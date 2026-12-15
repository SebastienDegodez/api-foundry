using Foundry.Domain.SharedKernel;

namespace Foundry.Application.PipelineGeneration;

/// <summary>Port: reads APIMetadata texts, and adds dispatchers to one of them as text, so that none of its lines changes (#626).</summary>
public interface IApiMetadataText
{
    /// <summary>The operations whose dispatcher this APIMetadata text fixes; none for a text that is not one.</summary>
    ValueList<OperationKey> FixedOperations(string content);

    /// <summary>
    /// The text of the API's APIMetadata file once the dispatchers of the added operations of the proposal are in it, each
    /// copied as the proposal writes it; with no file yet, the proposal itself.
    /// </summary>
    string Merged(string? target, string proposal, ValueList<OperationKey> added);
}
