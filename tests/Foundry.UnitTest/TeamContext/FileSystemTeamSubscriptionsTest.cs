using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The subscriptions each team space declares in <c>.foundry/subscriptions.yaml</c> (#561, FR-303, Q1, Q4): declared and
/// withdrawn through the use cases, written beside <c>services.yaml</c> and read back by every team space; an entry without
/// an API or a date skipped alone; a file that does not read, or a <c>.foundry</c> folder that is a link, never written.
/// </summary>
public sealed class FileSystemTeamSubscriptionsTest : IDisposable
{
    private static readonly TeamSpaceId Checkout = new("checkout-team");
    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task A_declaration_is_written_dated_and_read_back_by_every_team_space()
    {
        await DeclareAsync(Checkout, "acme-payments", "refunds.create");
        clock.Advance(TimeSpan.FromDays(1));
        await DeclareAsync(new TeamSpaceId("facturation"), "it's-payments", null);
        await DeclareAsync(Checkout, "acme-payments", "refunds.create");

        Assert.Equal(
            [
                new DeclaredSubscription(Checkout, "acme-payments", "refunds.create", new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero)),
                new DeclaredSubscription(new TeamSpaceId("facturation"), "it's-payments", null, new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero)),
            ],
            await new TeamSpaceSubscriptions(Files()).DeclaredAsync(TestContext.Current.CancellationToken));
        Assert.Equal(
            "subscriptions:\n  - api: 'acme-payments'\n    operation: 'refunds.create'\n    declaredAt: '2026-12-10T08:00:00Z'\n",
            await File.ReadAllTextAsync(FileOf(Checkout), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_withdrawal_leaves_the_other_subscriptions_and_the_last_one_leaves_an_empty_list()
    {
        await DeclareAsync(Checkout, "acme-payments", "refunds.create");
        await DeclareAsync(Checkout, "acme-payments", null);

        await WithdrawAsync("acme-payments", "refunds.create");
        Assert.Equal([null], (await Files().DeclaredAsync(TestContext.Current.CancellationToken)).Select(declared => declared.Operation));

        await WithdrawAsync("acme-payments", null);
        Assert.Empty(await Files().DeclaredAsync(TestContext.Current.CancellationToken));
        Assert.Equal("subscriptions: []\n", await File.ReadAllTextAsync(FileOf(Checkout), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_entry_without_an_api_or_a_date_is_skipped_alone_and_a_folder_not_named_as_a_team_space_declares_nothing()
    {
        Write(FileOf(Checkout),
            "subscriptions:\n  - api: acme-payments\n    declaredAt: 2026-12-09T08:00:00+01:00\n  - operation: refunds.create\n    declaredAt: 2026-12-09T08:00:00Z\n"
            + "  - api: acme-orders\n    declaredAt: not a date\n  - api: acme-orders\n");
        Write(Path.Combine(directory, "Not A Team", ".foundry", "subscriptions.yaml"), "subscriptions:\n  - api: ghost\n    declaredAt: 2026-12-09T08:00:00Z\n");
        Write(Path.Combine(directory, "claims-team", ".foundry", "subscriptions.yaml"), "subscriptions: [\n");

        Assert.Equal([new DeclaredSubscription(Checkout, "acme-payments", null, new DateTimeOffset(2026, 12, 9, 7, 0, 0, TimeSpan.Zero))],
            await Files().DeclaredAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_file_that_does_not_read_is_never_overwritten()
    {
        Write(FileOf(Checkout), "subscriptions: [\n");

        await Assert.ThrowsAsync<TeamFolderUnreadableException>(() => DeclareAsync(Checkout, "acme-payments", null));
        Assert.Equal("subscriptions: [\n", await File.ReadAllTextAsync(FileOf(Checkout), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_foundry_folder_linked_elsewhere_is_never_written()
    {
        var elsewhere = Directory.CreateTempSubdirectory("elsewhere").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(directory, Checkout.Value));
            Directory.CreateSymbolicLink(Path.Combine(directory, Checkout.Value, ".foundry"), elsewhere);

            await Assert.ThrowsAsync<TeamFolderUnreadableException>(() => DeclareAsync(Checkout, "acme-payments", null));
            Assert.Empty(Directory.EnumerateFileSystemEntries(elsewhere));
        }
        finally
        {
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    [Fact]
    public async Task A_team_folder_that_cannot_be_written_is_refused()
    {
        Write(Path.Combine(directory, Checkout.Value, ".foundry"), "a file where the folder should be");

        await Assert.ThrowsAsync<TeamFolderNotWritableException>(() => DeclareAsync(Checkout, "acme-payments", null));
    }

    [Fact]
    public async Task A_team_folder_whose_rights_forbid_to_write_is_refused()
    {
        var declare = new DeclareSubscriptionUseCase(new FileSystemTeamSubscriptions("/sys"), clock, Authorization.SignedInUser.MemberOf("kernel"));

        await Assert.ThrowsAsync<TeamFolderNotWritableException>(() =>
            declare.HandleAsync(new DeclareSubscriptionCommand(new TeamSpaceId("kernel"), SubscriptionSubject.Named("acme-payments", null)!), TestContext.Current.CancellationToken));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private Task DeclareAsync(TeamSpaceId team, string api, string? operation) =>
        new DeclareSubscriptionUseCase(Files(), clock, Authorization.SignedInUser.MemberOf(team.Value)).HandleAsync(new DeclareSubscriptionCommand(team, SubscriptionSubject.Named(api, operation)!), TestContext.Current.CancellationToken);

    private Task WithdrawAsync(string api, string? operation) =>
        new WithdrawSubscriptionUseCase(Files(), Authorization.SignedInUser.MemberOf(Checkout.Value)).HandleAsync(new WithdrawSubscriptionCommand(Checkout, SubscriptionSubject.Named(api, operation)!), TestContext.Current.CancellationToken);

    private FileSystemTeamSubscriptions Files() => new(directory);

    private string FileOf(TeamSpaceId team) => Path.Combine(directory, team.Value, ".foundry", "subscriptions.yaml");

    private static void Write(string file, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }
}
