using Foundry.Domain.SharedKernel;

namespace Foundry.Application.PipelineGeneration;

/// <summary>Port: reads APIMetadata texts, and adds dispatchers to one of them as text, so that none of its lines changes (#626).</summary>
public interface IApiMetadataText
{
    /// <summary>
    /// The operations whose dispatcher this APIMetadata text fixes for the API (same <c>metadata.name</c> and
    /// <c>version</c>); none for a text that is not one, or names another API or version.
    /// </summary>
    ValueList<OperationKey> FixedOperations(ApiIdentity api, string content);

    /// <summary>
    /// The text of the API's APIMetadata file once the dispatchers of the added operations of the proposal are in it, each
    /// copied as the proposal writes it; with no file yet, the proposal itself. A file that names another API or version is
    /// refused (<see cref="ExamplesFileNotMergeableException"/>): Microcks would not apply its dispatchers to this API.
    /// </summary>
    string Merged(ApiIdentity api, string? target, string proposal, ValueList<OperationKey> added);
}
