using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the adapters a generation needs past the contract reader until they land (EP-015, PR #388: the APIExamples
/// writer and the seeded draws): a generation that reaches one is answered 501.
/// </summary>
public sealed class PendingGeneration : IApiExamplesWriterGateway, IDrawSource
{
    public string Write(ApiIdentity api, ExampleSet examples) => throw NotPorted("APIExamples writer");

    public IDraws DrawsFor(DrawKey key) => throw NotPorted("seeded draws");

    private static AdapterNotPortedException NotPorted(string adapter) => new(adapter);
}
