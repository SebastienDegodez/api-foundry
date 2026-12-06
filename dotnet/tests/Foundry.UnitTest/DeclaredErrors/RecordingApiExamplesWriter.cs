using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DeclaredErrors;

/// <summary>
/// Double of the APIExamples writer: keeps the examples it is asked to write, so a scenario reads their requests and
/// responses, and answers a fixed text. The real YAML writer is proven by the integration tests. Port of
/// RecordingApiExamplesWriter.java.
/// </summary>
internal sealed class RecordingApiExamplesWriter : IApiExamplesWriterGateway
{
    public ExampleSet? Written { get; private set; }

    public string Write(ApiIdentity api, ExampleSet examples)
    {
        Written = examples;
        return "APIExamples of " + api.DisplayName();
    }
}
