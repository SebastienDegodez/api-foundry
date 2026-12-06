using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The team folders of an instance, read from disk (teamcontext.md § Gateway): what a team's <c>config.yaml</c> sets for
/// its traffic, and the folder's isolation. Java: <c>FileSystemTeamFolderTest</c> (its traffic tests, and its isolation
/// tests applied to the traffic reads; the other tests come with the team context, M4).
/// </summary>
public sealed class FileSystemTeamFolderTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    [Fact]
    public void Reads_the_body_aliases_and_the_retention_of_its_traffic()
    {
        Write(Payments, "config.yaml", "traffic:\n  bodyAliases:\n    request: [request_body, 42]\n"
            + "    response: [response_body]\n  retentionDays: 3\n");
        Write(Claims, "config.yaml", "traffic:\n  retentionDays: soon\n");

        var payments = Folder().SettingsOf(Payments);

        Assert.Equal(["http.request.body.content", "request_body"], payments.Bodies.Request.Names);
        Assert.Equal(["http.response.body.content", "response_body"], payments.Bodies.Response.Names);
        Assert.Equal(3, payments.Retention.Days);
        Assert.Equal(TrafficSettings.Standard(), Folder().SettingsOf(Claims));
        Assert.Equal(TrafficSettings.Standard(), Folder().SettingsOf(new TeamSpaceId("unknown-team")));
    }

    [Fact]
    public void A_retention_under_one_day_reads_as_seven_days_and_one_day_is_kept()
    {
        Write(Payments, "config.yaml", "traffic:\n  retentionDays: 0\n");
        Write(Claims, "config.yaml", "traffic:\n  retentionDays: 1\n");

        Assert.Equal(7, Folder().SettingsOf(Payments).Retention.Days);
        Assert.Equal(1, Folder().SettingsOf(Claims).Retention.Days);
    }

    [Fact]
    public void A_retention_over_thirty_days_written_by_hand_reads_as_seven_days_and_thirty_is_kept()
    {
        Write(Payments, "config.yaml", "traffic:\n  retentionDays: 45\n");
        Write(Claims, "config.yaml", "traffic:\n  retentionDays: 30\n");

        Assert.Equal(7, Folder().SettingsOf(Payments).Retention.Days);
        Assert.Equal(30, Folder().SettingsOf(Claims).Retention.Days);
    }

    [Fact]
    public void Enabled_false_switches_the_reception_off_and_anything_else_leaves_it_on()
    {
        Write(Payments, "config.yaml", "traffic:\n  enabled: false\n");
        Write(Claims, "config.yaml", "traffic:\n  enabled: \"false\"\n");

        Assert.Equal(ReceptionSwitch.Off, Folder().ReceptionOf(Payments));
        Assert.Equal(ReceptionSwitch.On, Folder().ReceptionOf(Claims));
        Assert.Equal(ReceptionSwitch.On, Folder().ReceptionOf(new TeamSpaceId("unknown-team")));
    }

    [Fact]
    public void Enabled_true_or_no_traffic_key_leaves_the_reception_on()
    {
        Write(Payments, "config.yaml", "traffic:\n  enabled: true\n");
        Write(Claims, "config.yaml", "seed: 42\n");

        Assert.Equal(ReceptionSwitch.On, Folder().ReceptionOf(Payments));
        Assert.Equal(ReceptionSwitch.On, Folder().ReceptionOf(Claims));
    }

    [Fact]
    public void A_configuration_linked_to_another_teams_file_is_not_read()
    {
        Write(Claims, "config.yaml", "traffic:\n  enabled: false\n  retentionDays: 3\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));

        Assert.Equal(ReceptionSwitch.On, Folder().ReceptionOf(Payments));
        Assert.Equal(TrafficSettings.Standard(), Folder().SettingsOf(Payments));
        Assert.Equal(ReceptionSwitch.Off, Folder().ReceptionOf(Claims));
    }

    [Fact]
    public void A_foundry_folder_linked_to_another_teams_folder_is_not_read()
    {
        Write(Claims, "config.yaml", "traffic:\n  enabled: false\n");
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry"), Path.Combine(directory, "claims-team", ".foundry"));

        Assert.Equal(ReceptionSwitch.On, Folder().ReceptionOf(Payments));
    }

    [Fact]
    public void A_link_through_another_teams_folder_then_back_up_is_not_read()
    {
        // payments-team/.foundry/s -> claims-team/.foundry/sub, and config.yaml -> s/../decoy: the file system reads
        // claims-team/.foundry/decoy, not the payments-team decoy a textual ".." would point to
        Write(Claims, "sub/keep.yaml", "x: 1\n");
        Write(Claims, "decoy", "traffic:\n  enabled: false\n");
        Write(Payments, "decoy", "traffic:\n  enabled: true\n");
        var foundry = Path.Combine(directory, "payments-team", ".foundry");
        Directory.CreateSymbolicLink(Path.Combine(foundry, "s"), Path.Combine(directory, "claims-team", ".foundry", "sub"));
        File.CreateSymbolicLink(Path.Combine(foundry, "config.yaml"), Path.Combine("s", "..", "decoy"));

        Assert.Equal(ReceptionSwitch.On, Folder().ReceptionOf(Payments));
    }

    [Fact]
    public void A_configuration_linked_to_a_file_of_its_own_team_space_is_read()
    {
        Write(Payments, "shared/config.yaml", "traffic:\n  enabled: false\n");
        File.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry", "config.yaml"),
            Path.Combine(directory, "payments-team", ".foundry", "shared", "config.yaml"));

        Assert.Equal(ReceptionSwitch.Off, Folder().ReceptionOf(Payments));
    }

    [Fact]
    public void A_configuration_that_is_not_a_regular_file_reads_as_absent()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "config.yaml"));
        var pipe = Path.Combine(directory, "claims-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(pipe)!);
        Assert.Equal(0, Mkfifo(pipe));
        File.CreateSymbolicLink(Path.Combine(directory, "claims-team", ".foundry", "dangling.yaml"), "missing.yaml");

        Assert.Equal(ReceptionSwitch.On, Folder().ReceptionOf(Payments));
        Assert.Equal(TrafficSettings.Standard(), Folder().SettingsOf(Claims));
        Assert.Null(TeamFiles.RegularFile(Path.Combine(directory, "claims-team", ".foundry", "dangling.yaml")));
    }

    [Theory]
    [InlineData(new byte[] { (byte)'t', (byte)'r', (byte)'a', (byte)'f', (byte)'f', (byte)'i', (byte)'c', (byte)':', (byte)' ', 0xC3, 0x28, (byte)'\n' })]
    [InlineData(new byte[] { (byte)'{', (byte)'{', (byte)'{', (byte)' ', (byte)'x' })]
    public void A_configuration_that_is_not_utf8_text_or_not_yaml_is_refused(byte[] content)
    {
        var file = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, content);

        Assert.Throws<IOException>(() => Folder().ReceptionOf(Payments));
        Assert.Throws<IOException>(() => Folder().SettingsOf(Payments));
    }

    [Fact]
    [Trait("Category", "Timing")]
    public void A_small_first_document_followed_by_megabytes_of_garbage_reads_the_first_document()
    {
        var file = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using (var garbage = File.Create(file))
        {
            garbage.Write("traffic:\n  enabled: false\n---\n"u8);
            var line = "]: [ {\n"u8.ToArray();
            for (var written = 0; written < 64 * 1024 * 1024; written += line.Length)
            {
                garbage.Write(line);
            }
        }

        Assert.Equal(ReceptionSwitch.Off, Folder().ReceptionOf(Payments));
    }

    [Fact]
    public void A_configuration_of_more_than_two_gibibytes_reads_its_first_document()
    {
        var file = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using (var sparse = File.Create(file))
        {
            sparse.Write("traffic:\n  enabled: false\n---\n"u8);
            sparse.Write(Enumerable.Repeat((byte)']', 2048).ToArray());
            sparse.SetLength(3L * 1024 * 1024 * 1024);
        }

        Assert.Equal(ReceptionSwitch.Off, Folder().ReceptionOf(Payments));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static int Mkfifo(string path)
    {
        using var process = System.Diagnostics.Process.Start("mkfifo", [path]);
        process.WaitForExit();
        return process.ExitCode;
    }

    private FileSystemTeamFolder Folder() => new(directory);

    private void Write(TeamSpaceId teamSpace, string path, string content)
    {
        var file = Path.Combine(directory, teamSpace.Value, ".foundry", path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }
}
