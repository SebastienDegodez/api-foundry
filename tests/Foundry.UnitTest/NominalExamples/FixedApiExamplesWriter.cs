using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.NominalExamples;

/// <summary>
/// Double of the APIExamples writer: answers a fixed text. The real YAML writer and the v1alpha1 validity of its file are
/// proven by the entry point's integration tests. Port of FixedApiExamplesWriter.java.
/// </summary>
internal sealed class FixedApiExamplesWriter : IApiExamplesWriterGateway
{
    public string Write(ApiIdentity api, ExampleSet examples) => "APIExamples of " + api.DisplayName();
}
