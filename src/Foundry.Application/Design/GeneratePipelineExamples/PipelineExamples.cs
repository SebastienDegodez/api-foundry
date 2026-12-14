using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// What <see cref="GeneratePipelineExamplesUseCase"/> answers: the draft of the proposal, and the contract it read, which the
/// entry point hands to the report so that the contract is read once.
/// </summary>
public sealed record PipelineExamples(ProposedExamples Draft, RestContract Contract);
