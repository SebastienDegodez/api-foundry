using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// What <see cref="GeneratePipelineExamplesUseCase"/> answers: the draft of the proposal, and the contract it read, which the
/// entry point hands to the report so that the contract is read once; and what it did with the dispatchers (#626).
/// </summary>
public sealed record PipelineExamples(ProposedExamples Draft, IExampleContract Contract)
{
    public DispatchersViewModel Dispatchers { get; init; } = DispatchersViewModel.None;
}
