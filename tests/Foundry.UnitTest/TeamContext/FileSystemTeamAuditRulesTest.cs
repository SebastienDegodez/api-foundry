using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The team's audit rules, <c>.foundry/rules/audit.yaml</c> (E1.18, PRD §10): its version, its sets and its levels as
/// written; no file reads as none; a file of another shape, or one that leaves the team space's folder, is refused
/// (§11 Isolation).
/// </summary>
public sealed class FileSystemTeamAuditRulesTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    [Fact]
    public async Task Reads_the_version_the_sets_and_the_levels_as_written()
    {
        Write("version: 3\nsets: [security]\nlevels:\n  audit.naming: disabled\n  audit.error-responses: warning\n");

        var rules = (await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken))!;

        Assert.Equal(3, rules.Version);
        Assert.Equal(["security"], rules.Sets);
        Assert.Equal(
            [new("audit.naming", "disabled"), new("audit.error-responses", "warning")],
            rules.Levels.ToList<KeyValuePair<string, string>>());
    }

    [Fact]
    public async Task The_asynchronous_reading_gives_the_rules_as_written_and_none_without_a_file()
    {
        Assert.Null(await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken));

        Write("version: 3\nsets: [security]\nlevels:\n  audit.naming: disabled\n");

        var rules = (await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken))!;
        Assert.Equal(3, rules.Version);
        Assert.Equal(["security"], rules.Sets);
        Assert.Equal([new("audit.naming", "disabled")], rules.Levels.ToList<KeyValuePair<string, string>>());
    }

    [Fact]
    public async Task The_asynchronous_reading_refuses_a_file_of_another_shape_and_a_link_out_of_the_team_folder()
    {
        Write("version: 1\nversion: 2\n");
        await Assert.ThrowsAsync<AuditRulesNotReadableException>(() => Rules().ReadAsync(Payments, TestContext.Current.CancellationToken).AsTask());

        var claims = Directory.CreateDirectory(Path.Combine(directory, "claims-team", ".foundry", "rules")).FullName;
        File.WriteAllText(Path.Combine(claims, "audit.yaml"), "version: 2\n");
        File.Delete(Path.Combine(directory, "payments-team", ".foundry", "rules", "audit.yaml"));
        File.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry", "rules", "audit.yaml"), Path.Combine(claims, "audit.yaml"));

        await Assert.ThrowsAsync<AuditRulesNotReadableException>(() => Rules().ReadAsync(Payments, TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task No_file_reads_as_none_and_a_file_without_version_is_version_1()
    {
        Assert.Null(await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken));

        Write("levels: {audit.naming: disabled}\nsets: ~\n");

        var rules = (await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken))!;
        Assert.Equal((1, 0, "disabled"), (rules.Version, rules.Sets.Count, rules.Levels["audit.naming"]));
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("2147483647", int.MaxValue)]
    public async Task A_version_from_1_to_the_largest_int_is_read(string written, int version)
    {
        Write($"version: {written}\n");

        Assert.Equal(version, (await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken))!.Version);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[security]\n")]
    [InlineData("version: 0\n")]
    [InlineData("version: two\n")]
    [InlineData("version: \"2\"\n")]
    [InlineData("version: 1.5\n")]
    [InlineData("version: ~\n")]
    [InlineData("sets: security\n")]
    [InlineData("sets: [{a: b}]\n")]
    [InlineData("sets: [true]\n")]
    [InlineData("levels: [audit.naming]\n")]
    [InlineData("levels: {audit.naming: [off]}\n")]
    [InlineData("levels: {audit.naming: disabled\n")]
    [InlineData("version: 4294967297\n")]
    [InlineData("version: 2147483648\n")]
    [InlineData("version: 2\nversion: 3\n")]
    [InlineData("levels:\n  audit.naming: disabled\n  audit.naming: warning\n")]
    public async Task Refuses_a_file_of_another_shape(string content)
    {
        Write(content);

        await Assert.ThrowsAsync<AuditRulesNotReadableException>(async () => await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Refuses_a_file_linked_to_another_teams_folder()
    {
        var claims = Directory.CreateDirectory(Path.Combine(directory, "claims-team", ".foundry", "rules")).FullName;
        File.WriteAllText(Path.Combine(claims, "audit.yaml"), "version: 2\n");
        var rules = Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "rules")).FullName;
        File.CreateSymbolicLink(Path.Combine(rules, "audit.yaml"), Path.Combine(claims, "audit.yaml"));

        await Assert.ThrowsAsync<AuditRulesNotReadableException>(async () => await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(2, (await Rules().ReadAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken))!.Version);
    }

    [Fact]
    public async Task Refuses_a_link_to_nothing_rather_than_reading_it_as_no_file()
    {
        var rules = Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "rules")).FullName;
        File.CreateSymbolicLink(Path.Combine(rules, "audit.yaml"), Path.Combine(rules, "gone.yaml"));

        await Assert.ThrowsAsync<AuditRulesNotReadableException>(async () => await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Refuses_a_file_that_cannot_be_read_instead_of_failing()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "rules", "audit.yaml"));

        await Assert.ThrowsAsync<AuditRulesNotReadableException>(async () => await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Refuses_a_file_that_is_not_utf8_text()
    {
        var rules = Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "rules")).FullName;
        File.WriteAllBytes(Path.Combine(rules, "audit.yaml"), [0x73, 0x65, 0x74, 0x73, 0x3A, 0x20, 0xC3, 0x28, 0x0A]);

        await Assert.ThrowsAsync<AuditRulesNotReadableException>(async () => await Rules().ReadAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_team_space_is_required() =>
        await Assert.ThrowsAsync<ArgumentNullException>("teamSpaceId", async () => await Rules().ReadAsync(null!, TestContext.Current.CancellationToken));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private FileSystemTeamAuditRules Rules() => new(directory);

    private void Write(string content)
    {
        var rules = Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "rules")).FullName;
        File.WriteAllText(Path.Combine(rules, "audit.yaml"), content);
    }
}
