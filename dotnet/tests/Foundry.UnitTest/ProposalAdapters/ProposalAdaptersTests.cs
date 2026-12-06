using System.IO.Compression;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The adapters the proposal routes of the host compose (EP-014-S04): the team bindings an administrator sets, the
/// examples archive, the pull request's words from the message files.
/// </summary>
public sealed class ProposalAdaptersTests
{
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");

    [Fact]
    public void A_team_space_reaches_the_repositories_bound_to_it_and_owns_them()
    {
        var bindings = ConfiguredTeamBindings.Of("payments-team=payments/*, claims-team=claims/claim-api", "payments-team=contoso/Payments/*");

        Assert.True(bindings.RepositoriesOf(new TeamSpaceId("payments-team")).Covers(OrderApi));
        Assert.False(bindings.RepositoriesOf(new TeamSpaceId("claims-team")).Covers(OrderApi));
        Assert.Equal([new TeamSpaceId("payments-team")], bindings.Owners().OwnerOf(OrderApi).Teams);
    }

    [Fact]
    public void Without_binding_a_team_space_reaches_no_repository()
    {
        var bindings = ConfiguredTeamBindings.Of(null, " ");

        Assert.False(bindings.RepositoriesOf(new TeamSpaceId("payments-team")).Covers(OrderApi));
    }

    [Fact]
    public void A_malformed_binding_stops_the_start_naming_its_setting()
    {
        var refused = Assert.Throws<ArgumentException>(() => ConfiguredTeamBindings.Of("payments/order-api", null));

        Assert.StartsWith("foundry.github.team-bindings: each entry is", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_archive_holds_each_file_at_its_path_and_the_same_files_give_the_same_bytes()
    {
        var files = new ProposedFiles([new ProposedFile("examples/order-api-1.3.examples.yaml", "kind: APIExamples\n"), new ProposedFile("README.md", "é")]);

        var archive = new ZipArchiveWriter().Pack(files);

        Assert.Equal(archive, new ZipArchiveWriter().Pack(files));
        using var zip = new ZipArchive(new MemoryStream(archive));
        Assert.Equal(["examples/order-api-1.3.examples.yaml", "README.md"], zip.Entries.Select(entry => entry.FullName));
        using var reader = new StreamReader(zip.Entries[1].Open());
        Assert.Equal("é", reader.ReadToEnd());
    }

    [Fact]
    public void The_pull_request_is_worded_from_the_message_files_of_its_language()
    {
        var wording = new MessagesPullRequestWording();

        Assert.Equal(MessageBundle.For(Language.French).Text("pr.title", "Order API 1.3"), wording.Title(Language.French, "Order API 1.3"));
        Assert.Equal(MessageBundle.For(Language.English).Text("pr.group.breaking", 2), wording.GroupHeading(Language.English, Severity.Breaking, 2));
    }
}
