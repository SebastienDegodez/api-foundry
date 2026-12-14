using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TeamSpace;

/// <summary>
/// Double of the APIExamples writer that writes every designed example as text, so that two generations compare on what
/// the designer produced. The bytes of the real YAML writer are compared by the integration tests. The text of a record
/// is C#'s, deterministic and value-based.
/// </summary>
internal sealed class ExamplesEchoWriter : IApiExamplesWriterGateway
{

    public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
    public string Write(ApiIdentity api, ExampleSet examples) =>
        api.DisplayName() + "\n" + string.Join("\n", examples.Stream().Select(Line));

    private static string Line(Example example) =>
        example.Key() + " " + example.Exchange().Request.Body + " " + example.Exchange().Response;
}
