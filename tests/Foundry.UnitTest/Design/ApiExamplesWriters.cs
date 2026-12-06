using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>Double of the APIExamples writer for scenarios that read no examples file: it writes an empty text.</summary>
internal sealed class EmptyApiExamplesWriter : IApiExamplesWriterGateway
{
    public string Write(ApiIdentity api, ExampleSet examples) => "";
}

/// <summary>Double of the APIExamples writer: the Java scenarios wrote <c>api.displayName()</c> as the content of the file.</summary>
internal sealed class DisplayNameApiExamplesWriter : IApiExamplesWriterGateway
{
    public string Write(ApiIdentity api, ExampleSet examples) => api.DisplayName();
}
