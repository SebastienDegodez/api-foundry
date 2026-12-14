using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>The gap answers of an instance with no AI: no team space allows an AI provider, so the design stands as the designer gives it.</summary>
internal sealed class NoGapAnswers : IExampleGapAnswers
{
    public ValueTask<ExampleDesign> DesignAsync(
        TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, CancellationToken cancellationToken) =>
        ValueTask.FromResult(designer.Design(contract, resolution));
}
