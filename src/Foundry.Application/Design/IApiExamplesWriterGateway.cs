using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Port: writes examples as the APIExamples v1alpha1 file of an API and returns the file content.</summary>
public interface IApiExamplesWriterGateway
{
    string Write(ApiIdentity api, ExampleSet examples);

    /// <summary>The async twin of <see cref="Write"/>: the same APIExamples text, written without blocking.</summary>
    ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken);
}
