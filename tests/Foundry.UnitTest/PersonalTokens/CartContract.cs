using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PersonalTokens;

/// <summary>
/// The contract of cart-api on this branch, which Foundry corrects, or aligns on its traffic, by the same change; and the words of the pull
/// requests, for the scenarios whose subject is who may open them.
/// </summary>
internal sealed class CartContract(RepositoryBranch branch)
    : IContractCorrectionAnswers, IContractTrafficUpdates, IProposedCompatibility, IPullRequestLanguagesGateway, IContractCorrectionWording, IContractUpdateWording, ITeamFolderWording
{
    /// <summary>The key of the contract.</summary>
    public const string Key = "git:openapi.yaml";

    public static readonly ApiIdentity Api = ApiIdentity.Of("cart-api", "1.0");

    /// <summary>What the person saw before opening the pull request.</summary>
    public string Previewed => ContractCorrections.Digest(Changed());

    public ValueTask<ContractCorrectionDraft> CorrectAsync(TeamSpaceId teamSpaceId, string contract, CancellationToken cancellationToken) => ValueTask.FromResult(Changed());

    public ValueTask<ContractCorrectionDraft> UpdateAsync(TeamSpaceId teamSpaceId, ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(Changed());

    public ValueTask<ProposedCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new ProposedCompatibility("diff.classifier v1", "compatible", "1.0", "1.1", []));

    public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Language.French);

    public string Title(Language language, string path) => "Changer " + path;

    public string Body(Language language, string author, ContractCorrectionDraft correction, ProposedCompatibility compatibility) => "Changé par " + author;

    public string Body(Language language, string author, int addedLines, int removedLines) => "Changé par " + author;

    public string Flagged(Language language, string path, string kind) => path;

    private ContractCorrectionDraft Changed() => new(Key, Api, "git", "openapi.yaml", branch, "title: Cart\n", "title: Panier\n",
        [new CorrectionFinding("title", "", [], "info", 1, 1, CorrectionFinding.Corrected, "Panier")]);
}
