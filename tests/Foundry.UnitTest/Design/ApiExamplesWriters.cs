using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>Double of the APIExamples writer for scenarios that read no examples file: it writes an empty text.</summary>
internal sealed class EmptyApiExamplesWriter : IApiExamplesWriterGateway
{

    public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
    public string Write(ApiIdentity api, ExampleSet examples) => "";
}

/// <summary>Double of the APIExamples writer: the API's display name is the content of the file.</summary>
internal sealed class DisplayNameApiExamplesWriter : IApiExamplesWriterGateway
{

    public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
    public string Write(ApiIdentity api, ExampleSet examples) => api.DisplayName();
}
