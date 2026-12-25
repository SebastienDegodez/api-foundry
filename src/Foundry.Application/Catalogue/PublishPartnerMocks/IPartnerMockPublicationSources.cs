using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>What the publication of the mocks of the partners reads (FR-604): the repository, the mocks last written, the companies, the private APIs, and what Foundry writes beside the mocks.</summary>
public interface IPartnerMockPublicationSources : IKeptSandboxRepositoryGateway, IKeptPartnerMocksGateway, IPartnerCompaniesGateway
{
    Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken);

    /// <summary>The workflow this version of Foundry gives the sandbox repository.</summary>
    SandboxWorkflow Workflow();

    /// <summary>The title and the text of the pull request of the workflow.</summary>
    SandboxWords WordsOfWorkflow();

    /// <summary>The title and the text of a pull request that writes and removes these mocks.</summary>
    SandboxWords WordsOf(IReadOnlyList<string> written, IReadOnlyList<string> removed);
}
