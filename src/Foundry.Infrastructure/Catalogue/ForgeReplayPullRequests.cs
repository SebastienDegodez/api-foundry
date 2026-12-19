using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Messages;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IReplayPullRequestsGateway"/> (FR-302): the replay pull request handed to the forges that
/// deliver the proposals (GitHub, Azure DevOps), as the delivery of one APIExamples file of the version replayed,
/// <c>examples/&lt;api&gt;-&lt;version&gt;.examples.yaml</c>, in the format of the delivered examples of phase 1. Its
/// branch, <c>foundry/replay/&lt;api&gt;-&lt;version&gt;</c>, starts from the branch the proposing pull request
/// targets; its title and body are in the pull request language of the owner team (« Rejeu acme-payments 3.0.0 »). A
/// replay already opened from that branch is not opened again: its address is given back. The version proposed again
/// before its merge (Q2), the replay pull request open from that branch is rewritten: the examples file pushed again
/// there as one more commit, the body counting the examples written and those left out (Q1). The traffic samples of the
/// touched operations (EP-003-S04) are written in the same file, after the verified examples of their operation, and
/// listed in the body with the algorithm that produced them. A forge that does not answer, or a proposing pull request
/// no longer open, is the catalogue's <see cref="CatalogueRepositoryUnavailableException"/>: the next pass tries again.
/// </summary>
internal sealed class ForgeReplayPullRequests(
    Func<PullRequestDelivery, CancellationToken, ValueTask<Uri>> open,
    Func<RepositoryName, BranchName, CancellationToken, ValueTask<Uri?>> addressOf,
    Func<PullRequestDelivery, CancellationToken, ValueTask<Uri?>> update,
    IRepositoryPullRequestsGateway pullRequests,
    ITeamSpaceSettings settings) : IReplayPullRequestsGateway
{
    private const string BranchPrefix = "foundry/replay/";

    public async ValueTask<Uri> OpenAsync(ReplayDelivery delivery, CancellationToken cancellationToken)
    {
        try
        {
            if (await addressOf(delivery.ProposedBy.Repository, BranchOf(delivery), cancellationToken).ConfigureAwait(false) is { } opened)
            {
                return opened;
            }

            return await open(await PullRequestOfAsync(delivery, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
        }
        catch (RepositoryUnavailableException unavailable)
        {
            throw new CatalogueRepositoryUnavailableException(unavailable);
        }
    }

    public async ValueTask<Uri?> UpdateAsync(ReplayDelivery delivery, CancellationToken cancellationToken)
    {
        try
        {
            return await update(await PullRequestOfAsync(delivery, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
        }
        catch (RepositoryUnavailableException unavailable)
        {
            throw new CatalogueRepositoryUnavailableException(unavailable);
        }
    }

    /// <summary><c>foundry/replay/&lt;api&gt;-&lt;version&gt;</c>.</summary>
    private static BranchName BranchOf(ReplayDelivery delivery) => new(BranchPrefix + Domain.Design.ApiSlug.Of(delivery.Replayed).Value);

    /// <summary>
    /// The replay pull request of this delivery, from the branch the proposing pull request targets, in the language of the
    /// owner team: its one examples file, its title and its body.
    /// </summary>
    private async Task<PullRequestDelivery> PullRequestOfAsync(ReplayDelivery delivery, CancellationToken cancellationToken)
    {
        var repository = delivery.ProposedBy.Repository;
        var proposing = await ProposingAsync(delivery.ProposedBy, cancellationToken).ConfigureAwait(false);
        var bundle = MessageBundle.For(await LanguageOfAsync(delivery.Owner, cancellationToken).ConfigureAwait(false));
        var file = new ProposedFile(new Domain.Design.ExamplesFileName(Domain.Design.ApiSlug.Of(delivery.Replayed)).Path(), FileText(delivery));
        return new PullRequestDelivery(
            new PullRequestBranches(new RepositoryBranch(repository, new BranchName(proposing.Base)), BranchOf(delivery)),
            new PullRequestChange(CommitFiles.Of(new ProposedFiles([file])), Text(bundle, delivery, proposing.Address)));
    }

    /// <summary>The proposing pull request, still open, with the branch it targets; refused when it is no longer open or names no target.</summary>
    private async Task<OpenPullRequest> ProposingAsync(PullRequestKey proposedBy, CancellationToken cancellationToken) =>
        (await pullRequests.OpenOnAsync(proposedBy.Repository, cancellationToken).ConfigureAwait(false))
            .FirstOrDefault(pullRequest => pullRequest.Number == proposedBy.Number.Value && pullRequest.Base.Length > 0)
        ?? throw new CatalogueRepositoryUnavailableException();

    /// <summary>The pull request language of the owner team; English for an API of no team.</summary>
    private async Task<Language> LanguageOfAsync(ApiOwner owner, CancellationToken cancellationToken) =>
        owner.Teams.Count == 0
            ? Language.English
            : Language.PreferredAmong([await settings.PullRequestLanguageOfAsync(owner.Teams[0], cancellationToken).ConfigureAwait(false)]);

    private static PullRequestText Text(MessageBundle bundle, ReplayDelivery delivery, Uri proposing)
    {
        var (name, version) = (delivery.Replayed.Name.Value, delivery.Replayed.Version.Value);
        var (written, withdrawn) = (delivery.Examples.Written.Count, delivery.Examples.Withdrawn);
        var body = bundle.Text("pr.replay.body", written, name, delivery.InForce.Value, version, proposing.AbsoluteUri);
        body = withdrawn == 0 ? body : body + "\n\n" + bundle.Text("pr.replay.withdrawn", withdrawn);
        return new PullRequestText(
            new PullRequestTitle(bundle.Text("pr.replay.title", name, version)),
            new PullRequestBody(body + Samples(bundle, delivery.Examples.Samples)));
    }

    /// <summary>
    /// The traffic samples the pull request writes, one line each: its name, its operation, the calls of its class and
    /// the algorithm that produced it (EP-003-S04); nothing when there is none.
    /// </summary>
    private static string Samples(MessageBundle bundle, IReadOnlyList<TrafficSample> samples)
    {
        if (samples.Count == 0)
        {
            return string.Empty;
        }

        var lines = samples.Select(sample => bundle.Text("pr.replay.sample", sample.Example.Example, sample.Example.Operation, sample.Calls, sample.Algorithm));
        return "\n\n" + bundle.Text("pr.replay.samples") + "\n\n" + string.Join("\n", lines);
    }

    /// <summary>The APIExamples text of the version replayed: each example with its request and its response, in their order.</summary>
    private static string FileText(ReplayDelivery delivery)
    {
        var operations = new YamlMappingNode();
        foreach (var example in delivery.Examples.Written.Concat(delivery.Examples.Samples.Select(sample => sample.Example)))
        {
            YamlApiExamplesWriter.Operation(operations, example.Operation).Add(
                YamlApiExamplesWriter.Key(example.Example),
                new YamlMappingNode { { YamlApiExamplesWriter.Key("request"), Request(example.Request) }, { YamlApiExamplesWriter.Key("response"), Response(example.Response) } });
        }

        return YamlApiExamplesWriter.FileText(delivery.Replayed, operations);
    }

    private static YamlMappingNode Request(ReplayedRequest request)
    {
        var node = new YamlMappingNode();
        Add(node, "parameters", request.Parameters);
        Add(node, "headers", request.Headers);
        Add(node, "body", request.Body);
        return node;
    }

    private static YamlMappingNode Response(ReplayedResponse response)
    {
        var node = new YamlMappingNode { { YamlApiExamplesWriter.Key("status"), YamlApiExamplesWriter.Text(response.Status) } };
        if (response.MediaType.Length > 0)
        {
            node.Add(YamlApiExamplesWriter.Key("mediaType"), YamlApiExamplesWriter.Text(response.MediaType));
        }

        Add(node, "headers", response.Headers);
        Add(node, "body", response.Body);
        return node;
    }

    /// <summary>These values by name under this key; nothing when there is none.</summary>
    private static void Add(YamlMappingNode node, string key, IReadOnlyList<KeyValuePair<string, string>> values)
    {
        if (values.Count > 0)
        {
            node.Add(YamlApiExamplesWriter.Key(key), new YamlMappingNode(values.Select(value =>
                KeyValuePair.Create<YamlNode, YamlNode>(YamlApiExamplesWriter.Key(value.Key), YamlApiExamplesWriter.Text(value.Value)))));
        }
    }

    /// <summary>A body as the YAML of its JSON, or as the text it is; nothing when there is none.</summary>
    private static void Add(YamlMappingNode node, string key, string body)
    {
        if (body.Length > 0)
        {
            node.Add(YamlApiExamplesWriter.Key(key), YamlApiExamplesWriter.ValueOf(body));
        }
    }
}
