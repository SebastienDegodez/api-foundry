using Foundry.Application.ContractScores;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The contracts scored before their import, two at once on this replica, the others waiting their turn: reading a long one keeps a
/// processor for seconds, and anyone in the company may give one.
/// </summary>
internal sealed class ContractAppraisals : IDisposable
{
    private readonly SemaphoreSlim places = new(2, 2);

    public async Task<ContractAppraisalViewModel> OfAsync(AppraiseContractUseCase appraise, AppraiseContractQuery contract, CancellationToken cancellation)
    {
        await places.WaitAsync(cancellation);
        try
        {
            return appraise.Handle(contract, cancellation);
        }
        finally
        {
            places.Release();
        }
    }

    public void Dispose() => places.Dispose();
}
