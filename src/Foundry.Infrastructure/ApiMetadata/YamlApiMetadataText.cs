using Foundry.Application.PipelineGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>
/// Reads APIMetadata texts, and adds dispatchers to the API's APIMetadata file as text (#626 AC-07), as the examples are
/// added to its examples file (<see cref="OperationsTextMerge"/>): the dispatcher of each added operation is copied from the
/// proposal as Foundry wrote it, at the end of the operation when the file already names it without a dispatcher, else in a
/// new operation at the end of <c>operations</c>; no line of the file changes, and an entry the file already names for the
/// operation is never added again. With no file yet, the file is the proposal, as the generation wrote it.
/// </summary>
internal sealed class YamlApiMetadataText : IApiMetadataText
{
    public ValueList<OperationKey> FixedOperations(string content) =>
        ApiMetadataYaml.Documents(content).SelectMany(ApiMetadataYaml.FixedOperations).ToValueList();

    public string Merged(string? target, string proposal, ValueList<OperationKey> added)
    {
        if (target is null)
        {
            return proposal;
        }

        var existing = ApiExamplesLayout.Of(target);
        return OperationsTextMerge.IntoExisting(existing, ApiExamplesLayout.Of(proposal),
            (operation, entry) => added.Contains(new OperationKey(operation)) && existing.Operation(operation)?.Entries.Any(held => held.Name == entry) != true);
    }
}
