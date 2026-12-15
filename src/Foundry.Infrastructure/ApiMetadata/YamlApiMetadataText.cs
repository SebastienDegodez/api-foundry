using Foundry.Application.PipelineGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>Reads APIMetadata texts and adds dispatchers to the API's APIMetadata file as text (#626).</summary>
internal sealed class YamlApiMetadataText : IApiMetadataText
{
    public ValueList<OperationKey> FixedOperations(string content) => [];

    public string Merged(string? target, string proposal, ValueList<OperationKey> added) => string.Empty;
}
