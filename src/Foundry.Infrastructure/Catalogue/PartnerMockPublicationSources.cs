using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// What the publication of the mocks of the partners reads (FR-604): the repository, the mocks last written, the companies, the
/// private APIs; the workflow and its script, embedded with this version of Foundry; and the words of its pull requests, from
/// the message files. It forwards, and decides nothing.
/// </summary>
internal sealed class PartnerMockPublicationSources(
    IKeptSandboxRepositoryGateway sandbox, IKeptPartnerMocksGateway mocks, IPartnerCompaniesGateway companies, IKeptVisibilitiesGateway visibilities) : IPartnerMockPublicationSources
{
    private const string Prefix = "sandbox.pull_request.";

    private static readonly MessageBundle Messages = MessageBundle.For(Language.PreferredAmong([]));

    private static readonly SandboxWorkflow Embedded = new(
    [
        new SandboxText(SandboxWorkflow.Path, Text("foundry-mocks.yml")),
        new SandboxText(".github/foundry/mocks.py", Text("mocks.py")),
    ]);

    public Task<SandboxRepository?> CurrentAsync(CancellationToken cancellationToken) => sandbox.CurrentAsync(cancellationToken);

    public Task<PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken) => mocks.MocksOfAsync(company, cancellationToken);

    public Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken) => companies.ReadAsync(cancellationToken);

    public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    public SandboxWorkflow Workflow() => Embedded;

    public SandboxWords WordsOfWorkflow() => new(Messages.Text(Prefix + "workflow.title"), Messages.Text(Prefix + "workflow.body"));

    public SandboxWords WordsOf(IReadOnlyList<string> written, IReadOnlyList<string> removed) =>
        new(Messages.Text(Prefix + "title", written.Count, removed.Count),
            Messages.Text(Prefix + "body") + Listed("written", written) + Listed("removed", removed));

    private static string Listed(string kind, IReadOnlyList<string> mocks) =>
        mocks.Count == 0 ? string.Empty : "\n\n" + Messages.Text(Prefix + kind) + "\n\n" + string.Join('\n', mocks.Select(mock => "- `" + mock + "`"));

    private static string Text(string file)
    {
        using var stream = typeof(PartnerMockPublicationSources).Assembly.GetManifestResourceStream("sandbox/" + file)
            ?? throw new InvalidOperationException("Workflow file not embedded: " + file);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
