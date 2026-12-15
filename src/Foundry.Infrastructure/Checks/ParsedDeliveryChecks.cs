using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The checks of E1.10 that read file formats: the contract through Microsoft.OpenApi, the APIExamples files against the
/// v1alpha1 JSON schema of Microcks, their operation keys against the contract and their bodies against its schemas, the Arazzo files against the Arazzo JSON
/// schema; the domain adds its checks on the files' text. Nothing is kept between two calls.
/// </summary>
internal sealed class ParsedDeliveryChecks : IAsyncDeliveryChecks
{
    public CheckReport Check(DeliveryCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        return Check(candidate, ParsedContract.Of(candidate.Contract));
    }

    /// <summary>Each candidate against its contract, each contract read once for the call: a preview checks each of its workflows against the same contract.</summary>
    public IReadOnlyList<CheckReport> CheckEach(IReadOnlyList<DeliveryCandidate> candidates)
    {
        var parsed = new Dictionary<SourceContract, ParsedContract>();
        return [.. candidates.Select(candidate => Check(candidate, ParsedFor(parsed, candidate.Contract)))];
    }

    /// <summary>The async twin of <see cref="Check(DeliveryCandidate)"/>: the parsing computes, nothing is waited for.</summary>
    public ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Check(candidate));
    }

    /// <summary>The async twin of <see cref="CheckEach"/>.</summary>
    public ValueTask<IReadOnlyList<CheckReport>> CheckEachAsync(IReadOnlyList<DeliveryCandidate> candidates, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(CheckEach(candidates));
    }

    private static ParsedContract ParsedFor(Dictionary<SourceContract, ParsedContract> parsed, SourceContract? contract)
    {
        if (contract is null)
        {
            return ParsedContract.Of(null);
        }

        if (!parsed.TryGetValue(contract, out var known))
        {
            known = parsed[contract] = ParsedContract.Of(contract);
        }

        return known;
    }

    private static CheckReport Check(DeliveryCandidate candidate, ParsedContract contract)
    {
        var files = ApiExamplesFile.Of(candidate.Files());
        return candidate.Report(
        [
            contract.Validity(),
            ApiExamplesSchemaCheck.Check(candidate.Files()),
            contract.OperationKeys(files),
            contract.Bodies(files),
            ArazzoSchemaCheck.Check(candidate.Files()),
        ]);
    }
}
