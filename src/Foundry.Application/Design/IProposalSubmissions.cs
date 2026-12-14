using Foundry.Application.Shared.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the submission of a designed example set as a proposal (E4.3), made by Test design's example generations. Test
/// design commits no proposal itself: the composition root answers it through Proposal's <c>SubmitProposalUseCase</c>.
/// Holds only the command Test design sends, and returns nothing.
/// </summary>
public interface IProposalSubmissions
{
    void Submit(SubmitProposalCommand command);

    /// <summary>The asynchronous form of <see cref="Submit"/>, for the generation use cases once they run asynchronously.</summary>
    Task SubmitAsync(SubmitProposalCommand command, CancellationToken cancellationToken);
}
