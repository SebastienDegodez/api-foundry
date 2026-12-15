using Foundry.Infrastructure.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The team folders of an instance, read from disk (teamcontext.md § Gateway): what a team's <c>config.yaml</c> sets for
/// its traffic, its configuration, its dictionaries and its memory, and the folder's isolation. The behaviour of each
/// member, in temporary directories.
/// </summary>
public sealed class FileSystemTeamFolderTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    [Fact]
    public async Task Reads_the_body_aliases_and_the_retention_of_its_traffic()
    {
        Write(Payments, "config.yaml", "traffic:\n  bodyAliases:\n    request: [request_body, 42]\n"
            + "    response: [response_body]\n  retentionDays: 3\n");
        Write(Claims, "config.yaml", "traffic:\n  retentionDays: soon\n");

        var payments = await Folder().SettingsOfAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["http.request.body.content", "request_body"], payments.Bodies.Request.Names);
        Assert.Equal(["http.response.body.content", "response_body"], payments.Bodies.Response.Names);
        Assert.Equal(3, payments.Retention.Days);
        Assert.Equal(TrafficSettings.Standard(), await Folder().SettingsOfAsync(Claims, TestContext.Current.CancellationToken));
        Assert.Equal(TrafficSettings.Standard(), await Folder().SettingsOfAsync(new TeamSpaceId("unknown-team"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_reads_give_the_settings_and_the_reception_and_the_standard_ones_without_a_file()
    {
        Write(Payments, "config.yaml", "traffic:\n  enabled: false\n  retentionDays: 3\n");
        var cancellation = TestContext.Current.CancellationToken;

        Assert.Equal(3, (await Folder().SettingsOfAsync(Payments, cancellation)).Retention.Days);
        Assert.Equal(ReceptionSwitch.Off, await Folder().ReceptionOfAsync(Payments, cancellation));
        Assert.Equal(TrafficSettings.Standard(), await Folder().SettingsOfAsync(Claims, cancellation));
        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Claims, cancellation));
    }

    [Fact]
    public async Task A_retention_under_one_day_reads_as_seven_days_and_one_day_is_kept()
    {
        Write(Payments, "config.yaml", "traffic:\n  retentionDays: 0\n");
        Write(Claims, "config.yaml", "traffic:\n  retentionDays: 1\n");

        Assert.Equal(7, (await Folder().SettingsOfAsync(Payments, TestContext.Current.CancellationToken)).Retention.Days);
        Assert.Equal(1, (await Folder().SettingsOfAsync(Claims, TestContext.Current.CancellationToken)).Retention.Days);
    }

    [Fact]
    public async Task A_retention_over_thirty_days_written_by_hand_reads_as_seven_days_and_thirty_is_kept()
    {
        Write(Payments, "config.yaml", "traffic:\n  retentionDays: 45\n");
        Write(Claims, "config.yaml", "traffic:\n  retentionDays: 30\n");

        Assert.Equal(7, (await Folder().SettingsOfAsync(Payments, TestContext.Current.CancellationToken)).Retention.Days);
        Assert.Equal(30, (await Folder().SettingsOfAsync(Claims, TestContext.Current.CancellationToken)).Retention.Days);
    }

    [Fact]
    public async Task Enabled_false_switches_the_reception_off_and_anything_else_leaves_it_on()
    {
        Write(Payments, "config.yaml", "traffic:\n  enabled: false\n");
        Write(Claims, "config.yaml", "traffic:\n  enabled: \"false\"\n");

        Assert.Equal(ReceptionSwitch.Off, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Claims, TestContext.Current.CancellationToken));
        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(new TeamSpaceId("unknown-team"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Enabled_true_or_no_traffic_key_leaves_the_reception_on()
    {
        Write(Payments, "config.yaml", "traffic:\n  enabled: true\n");
        Write(Claims, "config.yaml", "seed: 42\n");

        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_linked_to_another_teams_file_is_not_read()
    {
        Write(Claims, "config.yaml", "traffic:\n  enabled: false\n  retentionDays: 3\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));

        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(TrafficSettings.Standard(), await Folder().SettingsOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(ReceptionSwitch.Off, await Folder().ReceptionOfAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_foundry_folder_linked_to_another_teams_folder_is_not_read()
    {
        Write(Claims, "config.yaml", "traffic:\n  enabled: false\n");
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry"), Path.Combine(directory, "claims-team", ".foundry"));

        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_link_through_another_teams_folder_then_back_up_is_not_read()
    {
        // payments-team/.foundry/s -> claims-team/.foundry/sub, and config.yaml -> s/../decoy: the file system reads
        // claims-team/.foundry/decoy, not the payments-team decoy a textual ".." would point to
        Write(Claims, "sub/keep.yaml", "x: 1\n");
        Write(Claims, "decoy", "traffic:\n  enabled: false\n");
        Write(Payments, "decoy", "traffic:\n  enabled: true\n");
        var foundry = Path.Combine(directory, "payments-team", ".foundry");
        Directory.CreateSymbolicLink(Path.Combine(foundry, "s"), Path.Combine(directory, "claims-team", ".foundry", "sub"));
        File.CreateSymbolicLink(Path.Combine(foundry, "config.yaml"), Path.Combine("s", "..", "decoy"));

        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_linked_to_a_file_of_its_own_team_space_is_read()
    {
        Write(Payments, "shared/config.yaml", "traffic:\n  enabled: false\n");
        File.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry", "config.yaml"),
            Path.Combine(directory, "payments-team", ".foundry", "shared", "config.yaml"));

        Assert.Equal(ReceptionSwitch.Off, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_that_is_not_a_regular_file_reads_as_absent()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "config.yaml"));
        var pipe = Path.Combine(directory, "claims-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(pipe)!);
        Assert.Equal(0, Mkfifo(pipe));
        File.CreateSymbolicLink(Path.Combine(directory, "claims-team", ".foundry", "dangling.yaml"), "missing.yaml");

        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(TrafficSettings.Standard(), await Folder().SettingsOfAsync(Claims, TestContext.Current.CancellationToken));
        Assert.Null(TeamFiles.RegularFile(Path.Combine(directory, "claims-team", ".foundry", "dangling.yaml")));
    }

    [Theory]
    [InlineData(new byte[] { (byte)'t', (byte)'r', (byte)'a', (byte)'f', (byte)'f', (byte)'i', (byte)'c', (byte)':', (byte)' ', 0xC3, 0x28, (byte)'\n' })]
    [InlineData(new byte[] { (byte)'{', (byte)'{', (byte)'{', (byte)' ', (byte)'x' })]
    public async Task A_configuration_that_is_not_utf8_text_or_not_yaml_is_refused(byte[] content)
    {
        var file = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, content);

        await Assert.ThrowsAsync<IOException>(async () => await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<IOException>(async () => await Folder().SettingsOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Category", "Timing")]
    public async Task A_small_first_document_followed_by_megabytes_of_garbage_reads_the_first_document()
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

        Assert.Equal(ReceptionSwitch.Off, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_of_more_than_two_gibibytes_reads_its_first_document()
    {
        var file = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using (var sparse = File.Create(file))
        {
            sparse.Write("traffic:\n  enabled: false\n---\n"u8);
            sparse.Write(Enumerable.Repeat((byte)']', 2048).ToArray());
            sparse.SetLength(3L * 1024 * 1024 * 1024);
        }

        Assert.Equal(ReceptionSwitch.Off, await Folder().ReceptionOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    private static readonly byte[] NotUtf8 = [0xC3, 0x28, (byte)'\n'];

    [Fact]
    public async Task Reads_the_seed_the_language_and_the_examples_mode_of_the_configuration()
    {
        Write(Payments, "config.yaml", "seed: 4211\nprLanguage: fr\nexamples: required-only\n");

        var configuration = await Folder().ConfigurationAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(new Seed("4211"), configuration.Seed);
        Assert.Equal("fr", configuration.PullRequestLanguage.Code);
        Assert.Equal(ExamplesMode.RequiredOnly, configuration.Examples);
    }

    [Fact]
    public async Task A_seed_written_as_a_decimal_or_a_boolean_is_kept_as_text()
    {
        Write(Payments, "config.yaml", "seed: 1.5\n");
        Write(Claims, "config.yaml", "seed: true\n");

        Assert.Equal(new Seed("1.5"), (await Folder().ConfigurationAsync(Payments, TestContext.Current.CancellationToken)).Seed);
        Assert.Equal(new Seed("true"), (await Folder().ConfigurationAsync(Claims, TestContext.Current.CancellationToken)).Seed);
    }

    [Fact]
    public async Task A_configuration_without_folder_file_or_key_reads_without_seed_in_english_with_complete_examples()
    {
        Write(Claims, "config.yaml", "seed: \"  \"\nprLanguage: ~\n");

        foreach (var teamSpace in new[] { Payments, Claims })
        {
            var configuration = await Folder().ConfigurationAsync(teamSpace, TestContext.Current.CancellationToken);
            Assert.Null(configuration.Seed);
            Assert.Equal("en", configuration.PullRequestLanguage.Code);
            Assert.Equal(ExamplesMode.Complete, configuration.Examples);
        }
    }

    [Fact]
    public async Task A_language_or_an_examples_mode_Foundry_does_not_know_is_refused()
    {
        Write(Payments, "config.yaml", "prLanguage: de\n");
        Write(Claims, "config.yaml", "examples: some\n");

        await Assert.ThrowsAsync<PullRequestLanguageNotSupportedException>(async () => await Folder().ConfigurationAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ExamplesModeNotSupportedException>(async () => await Folder().ConfigurationAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_linked_out_of_its_team_space_or_not_yaml_is_absent_or_refused()
    {
        Write(Claims, "config.yaml", "seed: 99\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));
        WriteBytes(new TeamSpaceId("broken-team"), "config.yaml", NotUtf8);

        Assert.Null((await Folder().ConfigurationAsync(Payments, TestContext.Current.CancellationToken)).Seed);
        await Assert.ThrowsAsync<IOException>(async () => await Folder().ConfigurationAsync(new TeamSpaceId("broken-team"), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("disabledAlgorithms: [boundary.values, pairwise]\n", new[] { "boundary.values", "pairwise" })]
    [InlineData("disabledAlgorithms:\n  - boundary.values\n  - pairwise\n", new[] { "boundary.values", "pairwise" })]
    [InlineData("disabledAlgorithms: [a, 42, a, \" \"]\n", new[] { "a" })]
    [InlineData("disabledAlgorithms: boundary.values\n", new string[0])]
    [InlineData("disabledAlgorithms: {a: b}\n", new string[0])]
    [InlineData("seed: 1\n", new string[0])]
    public async Task The_disabled_algorithms_are_the_list_in_flow_or_block_style(string configuration, string[] expected)
    {
        Write(Payments, "config.yaml", configuration);

        Assert.Equal(expected, (await Folder().DisabledAlgorithmsAsync(Payments, TestContext.Current.CancellationToken)).Names.Select(name => name.Value));
    }

    [Fact]
    public async Task No_algorithm_is_disabled_by_a_configuration_absent_linked_out_not_yaml_or_not_utf8()
    {
        Write(Claims, "config.yaml", "disabledAlgorithms: [pairwise]\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));
        Write(new TeamSpaceId("yaml-team"), "config.yaml", "{{{ x");
        WriteBytes(new TeamSpaceId("broken-team"), "config.yaml", NotUtf8);

        Assert.Empty((await Folder().DisabledAlgorithmsAsync(Payments, TestContext.Current.CancellationToken)).Names);
        Assert.Empty((await Folder().DisabledAlgorithmsAsync(new TeamSpaceId("unknown-team"), TestContext.Current.CancellationToken)).Names);
        Assert.Empty((await Folder().DisabledAlgorithmsAsync(new TeamSpaceId("yaml-team"), TestContext.Current.CancellationToken)).Names);
        Assert.Empty((await Folder().DisabledAlgorithmsAsync(new TeamSpaceId("broken-team"), TestContext.Current.CancellationToken)).Names);
        Assert.Equal(["pairwise"], (await Folder().DisabledAlgorithmsAsync(Claims, TestContext.Current.CancellationToken)).Names.Select(name => name.Value));
    }

    [Fact]
    public async Task The_dictionaries_are_the_csv_and_yaml_files_in_file_name_order_but_the_reserved_ones()
    {
        Write(Payments, "dictionaries/prices.csv", "price\n9.90\n");
        Write(Payments, "dictionaries/Zebra.yml", "animal: [zebra]\n");
        Write(Payments, "dictionaries/countries.yaml", "country: [fr]\n");
        Write(Payments, "dictionaries/links.yaml", "links: []\n");
        Write(Payments, "dictionaries/transitions.yaml", "transitions: []\n");
        Write(Payments, "dictionaries/notes.txt", "not a dictionary\n");
        Write(Payments, "dictionaries/.csv", "hidden\n");
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "dictionaries", "folder.csv"));

        Assert.Equal(["Zebra.yml", "countries.yaml", "prices.csv"], (await Folder().DictionariesAsync(Payments, TestContext.Current.CancellationToken)).Select(name => name.Value));
        Assert.Empty(await Folder().DictionariesAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_dictionaries_are_read_with_their_field_and_their_values_as_written()
    {
        Write(Payments, "dictionaries/prices.csv", "\uFEFF price \n\n 9.90 \n\"1,50\"\n\"say \"\"hi\"\"\"\n");
        Write(Payments, "dictionaries/countries.yaml", "country:\n  - fr\n  - 9.90\n  - ~\n  - null\n  - \"null\"\n  -\n  - 'de'\n");

        var dictionaries = await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["countries.yaml", "prices.csv"], dictionaries.Select(dictionary => dictionary.Name.Value));
        Assert.Equal("country", dictionaries[0].Field);
        Assert.Equal(["fr", "9.90", "null", "de"], dictionaries[0].Values);
        Assert.Equal("price", dictionaries[1].Field);
        Assert.Equal(["9.90", "1,50", "say \"hi\""], dictionaries[1].Values);
        Assert.Empty(await Folder().ReadDictionariesAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_dictionary_is_read_again_each_time_it_changes_on_disk()
    {
        Write(Payments, "dictionaries/countries.csv", "country\nfr\n");
        Assert.Equal(["fr"], (await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken)).Single().Values);

        Write(Payments, "dictionaries/countries.csv", "country\nfr\nde\n");

        Assert.Equal(["fr", "de"], (await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken)).Single().Values);
    }

    [Theory]
    [InlineData("countries.csv", "country\na,b\n")]
    [InlineData("countries.csv", "country\nsay \"hi\"\n")]
    [InlineData("countries.csv", "country\n\"a\"b\"\n")]
    [InlineData("countries.yaml", "country: fr\n")]
    [InlineData("countries.yaml", "country: [fr, [de]]\n")]
    [InlineData("countries.yaml", "country: [fr, {a: b}]\n")]
    [InlineData("countries.yaml", "country: [&a fr, *a]\n")]
    [InlineData("countries.yaml", "country: [fr]\nother: [de]\n")]
    [InlineData("countries.yaml", "country: [fr]\n---\nother: [de]\n")]
    [InlineData("countries.yaml", "- fr\n")]
    [InlineData("countries.yaml", "country: [fr")]
    [InlineData("countries.yaml", "country: []\n")]
    public async Task A_dictionary_that_has_no_field_no_value_or_another_shape_is_refused(string file, string content)
    {
        Write(Payments, "dictionaries/" + file, content);

        var refused = await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(file, refused.Name.Value);
    }

    [Fact]
    public async Task An_empty_dictionary_or_memory_file_reads_as_absent_like_an_empty_configuration()
    {
        Write(Payments, "dictionaries/empty.csv", string.Empty);
        Write(Payments, "memory/empty.yaml", string.Empty);

        Assert.Empty(await Folder().DictionariesAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await Folder().ReadMemoryAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_dictionary_the_host_may_not_read_is_an_input_output_error()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess, "Only an unprivileged Unix user is denied a file");
        Write(Payments, "dictionaries/countries.csv", "country\nfr\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(Path.Combine(directory, "payments-team", ".foundry", "dictionaries", "countries.csv"), UnixFileMode.None);
        }

        await Assert.ThrowsAsync<IOException>(async () => await Folder().DictionaryTextAsync(Payments, new DictionaryName("countries.csv"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_dictionary_that_is_not_utf8_text_is_refused_by_every_read()
    {
        WriteBytes(Payments, "dictionaries/countries.csv", NotUtf8);

        await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().DictionaryTextAsync(Payments, new DictionaryName("countries.csv"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_dictionary_linked_to_another_teams_file_is_refused_and_one_linked_inside_its_folder_is_read()
    {
        Write(Claims, "dictionaries/secret.csv", "secret\nvalue\n");
        Write(Payments, "shared/own.csv", "own\nvalue\n");
        var dictionaries = Path.Combine(directory, "payments-team", ".foundry", "dictionaries");
        Directory.CreateDirectory(dictionaries);
        File.CreateSymbolicLink(Path.Combine(dictionaries, "secret.csv"), Path.Combine(directory, "claims-team", ".foundry", "dictionaries", "secret.csv"));
        File.CreateSymbolicLink(Path.Combine(dictionaries, "own.csv"), Path.Combine(directory, "payments-team", ".foundry", "shared", "own.csv"));

        Assert.Equal("own.csv", Assert.Single(await Folder().DictionariesAsync(Payments, TestContext.Current.CancellationToken), name => name.Value == "own.csv").Value);
        await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().DictionaryTextAsync(Payments, new DictionaryName("secret.csv"), TestContext.Current.CancellationToken));
        Assert.Equal("own\nvalue\n", await Folder().DictionaryTextAsync(Payments, new DictionaryName("own.csv"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_text_of_a_dictionary_is_read_only_for_a_dictionary_of_the_team_space()
    {
        Write(Payments, "dictionaries/countries.csv", "country\r\nfr\r\n");
        Write(Claims, "dictionaries/secret.csv", "secret\nvalue\n");
        Write(Payments, "dictionaries/links.yaml", "links: []\n");

        Assert.Equal("country\r\nfr\r\n", await Folder().DictionaryTextAsync(Payments, new DictionaryName("countries.csv"), TestContext.Current.CancellationToken));
        Assert.Null(await Folder().DictionaryTextAsync(Payments, new DictionaryName("secret.csv"), TestContext.Current.CancellationToken));
        Assert.Null(await Folder().DictionaryTextAsync(Payments, new DictionaryName("../../claims-team/.foundry/dictionaries/secret.csv"), TestContext.Current.CancellationToken));
        Assert.Null(await Folder().DictionaryTextAsync(Payments, new DictionaryName("links.yaml"), TestContext.Current.CancellationToken));
        Assert.Null(await Folder().DictionaryTextAsync(Claims, new DictionaryName("countries.csv"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_dictionary_text_is_read_with_the_rules_of_its_extension()
    {
        var csv = await Folder().ReadDictionaryAsync(new DictionaryName("a.csv"), "field\nx\n", TestContext.Current.CancellationToken);
        var yaml = await Folder().ReadDictionaryAsync(new DictionaryName("a.yaml"), "field: [x]\n", TestContext.Current.CancellationToken);

        Assert.Equal(csv.Values, yaml.Values);
        await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().ReadDictionaryAsync(new DictionaryName("a.yaml"), "field\nx\n", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_memory_is_the_yaml_files_of_its_folder_in_file_name_order()
    {
        Write(Payments, "memory/payment.yml", "currency: [eur]\n");
        Write(Payments, "memory/Account.yaml", "iban: [FR76, DE89]\n");
        Write(Payments, "memory/notes.csv", "ignored\n");
        Write(Payments, "memory/notes.txt", "ignored\n");
        Write(Payments, "dictionaries/countries.yaml", "country: [fr]\n");

        var memory = await Folder().ReadMemoryAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["Account.yaml", "payment.yml"], memory.Select(file => file.Name.Value));
        Assert.Equal(["FR76", "DE89"], memory[0].Values);
        Assert.Equal("currency", memory[1].Field);
        Assert.Empty(await Folder().ReadMemoryAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_memory_file_that_cannot_be_read_is_refused_by_name()
    {
        Write(Payments, "memory/shape.yaml", "iban: FR76\n");
        WriteBytes(Claims, "memory/bytes.yaml", NotUtf8);
        Write(Claims, "memory/other.yaml", "iban: [FR76]\n");

        Assert.Equal("shape.yaml", (await Assert.ThrowsAsync<MemoryFileNotReadableException>(async () => await Folder().ReadMemoryAsync(Payments, TestContext.Current.CancellationToken))).Name.Value);
        Assert.Equal("bytes.yaml", (await Assert.ThrowsAsync<MemoryFileNotReadableException>(async () => await Folder().ReadMemoryAsync(Claims, TestContext.Current.CancellationToken))).Name.Value);
        await Assert.ThrowsAsync<MemoryFileNotReadableException>(async () => await Folder().MemoryTextAsync(Claims, new DictionaryName("bytes.yaml"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_memory_file_linked_to_another_teams_file_is_refused()
    {
        Write(Claims, "memory/secret.yaml", "iban: [FR76]\n");
        var memory = Path.Combine(directory, "payments-team", ".foundry", "memory");
        Directory.CreateDirectory(memory);
        File.CreateSymbolicLink(Path.Combine(memory, "secret.yaml"), Path.Combine(directory, "claims-team", ".foundry", "memory", "secret.yaml"));

        await Assert.ThrowsAsync<MemoryFileNotReadableException>(async () => await Folder().ReadMemoryAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<MemoryFileNotReadableException>(async () => await Folder().MemoryTextAsync(Payments, new DictionaryName("secret.yaml"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_text_of_a_memory_file_is_read_only_for_a_file_of_the_team_space()
    {
        Write(Payments, "memory/account.yaml", "iban: [FR76]\n");
        Write(Claims, "memory/secret.yaml", "iban: [DE89]\n");

        Assert.Equal("iban: [FR76]\n", await Folder().MemoryTextAsync(Payments, new DictionaryName("account.yaml"), TestContext.Current.CancellationToken));
        Assert.Null(await Folder().MemoryTextAsync(Payments, new DictionaryName("secret.yaml"), TestContext.Current.CancellationToken));
        Assert.Null(await Folder().MemoryTextAsync(Payments, new DictionaryName("../../claims-team/.foundry/memory/secret.yaml"), TestContext.Current.CancellationToken));
        Assert.Null(await Folder().MemoryTextAsync(Claims, new DictionaryName("account.yaml"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_text_of_the_configuration_is_read_whole_as_utf8()
    {
        Write(Payments, "config.yaml", "\uFEFFseed: 4211\r\n# école\r\n");

        Assert.Equal("\uFEFFseed: 4211\r\n# école\r\n", await Folder().ConfigurationTextOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.False(await Folder().ConfigurationUnreadableAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_empty_configuration_is_an_empty_text_and_not_unreadable()
    {
        Write(Payments, "config.yaml", string.Empty);

        Assert.Equal(string.Empty, await Folder().ConfigurationTextOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.False(await Folder().ConfigurationUnreadableAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null((await Folder().ConfigurationAsync(Payments, TestContext.Current.CancellationToken)).Seed);
    }

    [Fact]
    public async Task An_empty_configuration_linked_out_of_its_team_space_is_unreadable()
    {
        Write(Claims, "config.yaml", string.Empty);
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry"));
        File.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry", "config.yaml"), Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));

        Assert.Null(await Folder().ConfigurationTextOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.True(await Folder().ConfigurationUnreadableAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_absent_configuration_has_no_text_and_is_not_unreadable()
    {
        Assert.Null(await Folder().ConfigurationTextOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.False(await Folder().ConfigurationUnreadableAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_that_is_not_utf8_linked_out_or_not_a_file_has_no_text_and_is_unreadable()
    {
        WriteBytes(Payments, "config.yaml", NotUtf8);
        Write(Claims, "config.yaml", "seed: 1\n");
        var linked = new TeamSpaceId("linked-team");
        Directory.CreateDirectory(Path.Combine(directory, "linked-team", ".foundry"));
        File.CreateSymbolicLink(Path.Combine(directory, "linked-team", ".foundry", "config.yaml"), Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));
        var folder = new TeamSpaceId("folder-team");
        Directory.CreateDirectory(Path.Combine(directory, "folder-team", ".foundry", "config.yaml"));
        var dangling = new TeamSpaceId("dangling-team");
        Directory.CreateDirectory(Path.Combine(directory, "dangling-team", ".foundry"));
        File.CreateSymbolicLink(Path.Combine(directory, "dangling-team", ".foundry", "config.yaml"), "missing.yaml");

        foreach (var teamSpace in new[] { Payments, linked, folder, dangling })
        {
            Assert.Null(await Folder().ConfigurationTextOfAsync(teamSpace, TestContext.Current.CancellationToken));
            Assert.True(await Folder().ConfigurationUnreadableAsync(teamSpace, TestContext.Current.CancellationToken), teamSpace.Value);
        }

        Assert.NotNull(await Folder().ConfigurationTextOfAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_larger_than_the_bound_has_no_text_and_is_unreadable()
    {
        var file = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using (var large = File.Create(file))
        {
            large.SetLength(FileSystemTeamFolder.MaxTextBytes + 1L);
        }

        Assert.Null(await Folder().ConfigurationTextOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.True(await Folder().ConfigurationUnreadableAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_settings_of_a_configuration_text_are_what_the_reception_and_the_pull_requests_apply()
    {
        var folder = Folder();

        Assert.Equal(new ConfiguredSettings(true, "fr", "7", 7), await folder.ReadConfigurationAsync("prLanguage: fr\ntraffic:\n  retentionDays: 7\n", TestContext.Current.CancellationToken));
        Assert.Equal(new ConfiguredSettings(true, null, "7", null), await folder.ReadConfigurationAsync("traffic:\n  retentionDays: \"7\"\n", TestContext.Current.CancellationToken));
        Assert.Equal(new ConfiguredSettings(true, null, "soon", null), await folder.ReadConfigurationAsync("traffic:\n  retentionDays: soon\n", TestContext.Current.CancellationToken));
        Assert.Equal(new ConfiguredSettings(true, null, "0", null), await folder.ReadConfigurationAsync("traffic:\n  retentionDays: 0\n", TestContext.Current.CancellationToken));
        Assert.Equal(new ConfiguredSettings(true, null, "1", 1), await folder.ReadConfigurationAsync("traffic:\n  retentionDays: 1\n", TestContext.Current.CancellationToken));
        Assert.Equal(new ConfiguredSettings(true, null, "45", 45), await folder.ReadConfigurationAsync("traffic:\n  retentionDays: 45\n", TestContext.Current.CancellationToken));
        Assert.Equal(new ConfiguredSettings(true, null, null, null), await folder.ReadConfigurationAsync("seed: 1\n", TestContext.Current.CancellationToken));
        Assert.Equal(new ConfiguredSettings(true, null, null, null), await folder.ReadConfigurationAsync("", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Several_documents_or_a_text_that_is_not_yaml_are_not_one_configuration()
    {
        var folder = Folder();

        Assert.False((await folder.ReadConfigurationAsync("prLanguage: fr\n---\nprLanguage: en\n", TestContext.Current.CancellationToken)).SingleDocument);
        Assert.Equal("fr", (await folder.ReadConfigurationAsync("prLanguage: fr\n---\nprLanguage: en\n", TestContext.Current.CancellationToken)).Language);
        Assert.Equal(ConfiguredSettings.Unread(), await folder.ReadConfigurationAsync("{{{ x", TestContext.Current.CancellationToken));
        Assert.Equal(ConfiguredSettings.Unread(), await folder.ReadConfigurationAsync("a: [1\n---\nb: 2\n", TestContext.Current.CancellationToken));
    }

    [Fact]
    public void A_team_space_that_is_not_a_slug_cannot_leave_the_directory()
    {
        Assert.Throws<ArgumentException>(() => new TeamSpaceId("../claims-team"));
        Assert.Throws<ArgumentException>(() => new TeamSpaceId("/tmp"));
    }

    [Theory]
    [InlineData("7.50", "7.50")]
    [InlineData("1e3", "1e3")]
    [InlineData("0.5", "0.5")]
    [InlineData("7.0", "7.0")]
    public async Task A_decimal_retention_is_written_back_as_written_and_is_no_whole_number(string written, string text)
    {
        var settings = await Folder().ReadConfigurationAsync("traffic:\n  retentionDays: " + written + "\n", TestContext.Current.CancellationToken);

        Assert.Equal(new ConfiguredSettings(true, null, text, null), settings);
    }

    [Fact]
    public async Task A_decimal_seed_is_kept_as_written()
    {
        Write(Payments, "config.yaml", "seed: 7.50\n");

        Assert.Equal(new Seed("7.50"), (await Folder().ConfigurationAsync(Payments, TestContext.Current.CancellationToken)).Seed);
    }

    [Fact]
    public async Task A_dictionary_or_a_memory_file_over_the_bound_is_refused()
    {
        Large("dictionaries/big.csv");
        Large("memory/big.yaml");

        await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().DictionaryTextAsync(Payments, new DictionaryName("big.csv"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<MemoryFileNotReadableException>(async () => await Folder().ReadMemoryAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<MemoryFileNotReadableException>(async () => await Folder().MemoryTextAsync(Payments, new DictionaryName("big.yaml"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_named_pipe_in_the_dictionaries_or_the_memory_is_neither_listed_nor_read()
    {
        Write(Payments, "dictionaries/countries.csv", "country\nfr\n");
        var dictionaries = Path.Combine(directory, "payments-team", ".foundry", "dictionaries");
        var memory = Path.Combine(directory, "payments-team", ".foundry", "memory");
        Directory.CreateDirectory(memory);
        Assert.Equal(0, Mkfifo(Path.Combine(dictionaries, "pipe.csv")));
        Assert.Equal(0, Mkfifo(Path.Combine(memory, "pipe.yaml")));

        Assert.Equal(["countries.csv"], (await Folder().DictionariesAsync(Payments, TestContext.Current.CancellationToken)).Select(name => name.Value));
        Assert.Equal(["fr"], (await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken)).Single().Values);
        Assert.Null(await Folder().DictionaryTextAsync(Payments, new DictionaryName("pipe.csv"), TestContext.Current.CancellationToken));
        Assert.Empty(await Folder().ReadMemoryAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await Folder().MemoryTextAsync(Payments, new DictionaryName("pipe.yaml"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_dictionaries_folder_linked_outside_the_team_space_lists_its_names_but_refuses_to_read_them()
    {
        var outside = Directory.CreateTempSubdirectory("outside").FullName;
        try
        {
            File.WriteAllText(Path.Combine(outside, "secret.csv"), "secret\nvalue\n");
            Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry"));
            Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry", "dictionaries"), outside);

            Assert.Equal(["secret.csv"], (await Folder().DictionariesAsync(Payments, TestContext.Current.CancellationToken)).Select(name => name.Value));
            await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().ReadDictionariesAsync(Payments, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<DictionaryNotReadableException>(async () => await Folder().DictionaryTextAsync(Payments, new DictionaryName("secret.csv"), TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Theory]
    [InlineData("Configuration", "teamSpaceId")]
    [InlineData("DisabledAlgorithms", "teamSpaceId")]
    [InlineData("AiProviderOf", "teamSpaceId")]
    [InlineData("Dictionaries", "teamSpaceId")]
    [InlineData("ReadDictionaries", "teamSpaceId")]
    [InlineData("ReadMemory", "teamSpaceId")]
    [InlineData("DictionaryText", "teamSpaceId")]
    [InlineData("DictionaryText", "dictionary")]
    [InlineData("MemoryText", "teamSpaceId")]
    [InlineData("MemoryText", "file")]
    [InlineData("ConfigurationTextOf", "teamSpaceId")]
    [InlineData("ConfigurationUnreadable", "teamSpaceId")]
    [InlineData("ReadDictionary", "dictionary")]
    [InlineData("ReadDictionary", "text")]
    [InlineData("ReadConfiguration", "text")]
    [InlineData("SettingsOf", "teamSpaceId")]
    [InlineData("ReceptionOf", "teamSpaceId")]
    [InlineData("Repositories", "teamSpaceId")]
    [InlineData("HandlingOf", "teamSpaceId")]
    [InlineData("PrimarySource", "teamSpaceId")]
    public async Task Every_argument_is_required(string member, string parameter)
    {
        var folder = Folder();
        var countries = new DictionaryName("countries.csv");
        Func<Task> call = (member, parameter) switch
        {
            ("Configuration", _) => async () => await folder.ConfigurationAsync(null!, TestContext.Current.CancellationToken),
            ("DisabledAlgorithms", _) => async () => await folder.DisabledAlgorithmsAsync(null!, TestContext.Current.CancellationToken),
            ("AiProviderOf", _) => async () => await folder.AiProviderOfAsync(null!, TestContext.Current.CancellationToken),
            ("Dictionaries", _) => async () => await folder.DictionariesAsync(null!, TestContext.Current.CancellationToken),
            ("ReadDictionaries", _) => async () => await folder.ReadDictionariesAsync(null!, TestContext.Current.CancellationToken),
            ("ReadMemory", _) => async () => await folder.ReadMemoryAsync(null!, TestContext.Current.CancellationToken),
            ("DictionaryText", "teamSpaceId") => async () => await folder.DictionaryTextAsync(null!, countries, TestContext.Current.CancellationToken),
            ("DictionaryText", _) => async () => await folder.DictionaryTextAsync(Payments, null!, TestContext.Current.CancellationToken),
            ("MemoryText", "teamSpaceId") => async () => await folder.MemoryTextAsync(null!, countries, TestContext.Current.CancellationToken),
            ("MemoryText", _) => async () => await folder.MemoryTextAsync(Payments, null!, TestContext.Current.CancellationToken),
            ("ConfigurationTextOf", _) => async () => await folder.ConfigurationTextOfAsync(null!, TestContext.Current.CancellationToken),
            ("ConfigurationUnreadable", _) => async () => await folder.ConfigurationUnreadableAsync(null!, TestContext.Current.CancellationToken),
            ("ReadDictionary", "dictionary") => async () => await folder.ReadDictionaryAsync(null!, "FR;France\n", TestContext.Current.CancellationToken),
            ("ReadDictionary", _) => async () => await folder.ReadDictionaryAsync(countries, null!, TestContext.Current.CancellationToken),
            ("ReadConfiguration", _) => async () => await folder.ReadConfigurationAsync(null!, TestContext.Current.CancellationToken),
            ("SettingsOf", _) => async () => await folder.SettingsOfAsync(null!, TestContext.Current.CancellationToken),
            ("ReceptionOf", _) => async () => await folder.ReceptionOfAsync(null!, TestContext.Current.CancellationToken),
            ("Repositories", _) => async () => await folder.RepositoriesAsync(null!, TestContext.Current.CancellationToken),
            ("HandlingOf", _) => async () => await new FileSystemTeamDivergenceSettings(directory).HandlingOfAsync(null!, TestContext.Current.CancellationToken),
            _ => async () => await folder.PrimarySourceAsync(null!, TestContext.Current.CancellationToken),
        };

        await Assert.ThrowsAsync<ArgumentNullException>(parameter, call);
    }

    [Fact]
    public void The_directory_of_the_team_spaces_is_required() =>
        Assert.Throws<ArgumentNullException>("directory", () => new TeamSpaceFolders(null!));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static int Mkfifo(string path)
    {
        using var process = System.Diagnostics.Process.Start("mkfifo", [path]);
        process.WaitForExit();
        return process.ExitCode;
    }

    [Fact]
    public async Task Sources_primary_microcks_designates_microcks_and_anything_else_the_repository()
    {
        var shop = new TeamSpaceId("shop-team");
        Write(Payments, "config.yaml", "sources:\n  primary: microcks\n");
        Write(Claims, "config.yaml", "sources:\n  primary: gitlab\n");
        Write(shop, "config.yaml", "sources:\n  primary: [microcks]\n");

        Assert.Equal(
            [PrimarySource.Microcks, PrimarySource.Git, PrimarySource.Git, PrimarySource.Git],
            [await Folder().PrimarySourceAsync(Payments, TestContext.Current.CancellationToken), await Folder().PrimarySourceAsync(Claims, TestContext.Current.CancellationToken), await Folder().PrimarySourceAsync(shop, TestContext.Current.CancellationToken), await Folder().PrimarySourceAsync(new TeamSpaceId("unknown-team"), TestContext.Current.CancellationToken)]);
    }

    [Fact]
    public async Task Microcks_in_any_case_is_microcks()
    {
        Write(Payments, "config.yaml", "sources:\n  primary: MicroCKS\n");

        Assert.Same(PrimarySource.Microcks, await Folder().PrimarySourceAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_linked_to_another_teams_file_designates_no_primary_source()
    {
        Write(Claims, "config.yaml", "sources:\n  primary: microcks\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));

        Assert.Same(PrimarySource.Git, await Folder().PrimarySourceAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Same(PrimarySource.Microcks, await Folder().PrimarySourceAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Allows_the_repositories_its_configuration_names_by_forge()
    {
        Write(Payments, "config.yaml", "seed: 4211\nrepositories:\n  github:\n    - payments/order-api\n    - payments/order-api-read-only\n");

        var allowed = await Folder().RepositoriesAsync(Payments, TestContext.Current.CancellationToken);

        Assert.True(allowed.Allows(new RepositoryName(Forge.GitHub, "payments/order-api")));
        Assert.False(allowed.Allows(new RepositoryName(Forge.GitHub, "payments/claims")));
        Assert.Equal(["payments/order-api", "payments/order-api-read-only"], allowed.Names().Select(name => name.Value));
    }

    [Fact]
    public async Task Allows_the_Azure_DevOps_repositories_its_configuration_names_on_Azure_DevOps_only()
    {
        Write(Payments, "config.yaml", "repositories:\n  azure-devops:\n    - contoso/Payments/order-api\n  github:\n    - payments/order-api\n");

        var allowed = await Folder().RepositoriesAsync(Payments, TestContext.Current.CancellationToken);

        Assert.True(allowed.Allows(new RepositoryName(Forge.AzureDevOps, "contoso/Payments/order-api")));
        Assert.False(allowed.Allows(new RepositoryName(Forge.GitHub, "contoso/order-api")));
        Assert.True(allowed.Allows(new RepositoryName(Forge.GitHub, "Payments/Order-API")));
        Assert.Equal([Forge.GitHub, Forge.AzureDevOps], allowed.Names().Select(name => name.Forge));
    }

    [Fact]
    public async Task Allows_no_repository_unless_its_configuration_names_one_its_forge_knows()
    {
        Write(Payments, "config.yaml", "seed: 4211\n");
        Write(Claims, "config.yaml", "repositories:\n  gitlab:\n    - payments/order-api\n  github:\n    - payments\n    - [payments/order-api]\n    - 42\n    - payments/../order-api\n");
        var orderApi = new RepositoryName(Forge.GitHub, "payments/order-api");

        Assert.Empty((await Folder().RepositoriesAsync(Payments, TestContext.Current.CancellationToken)).Names());
        Assert.Empty((await Folder().RepositoriesAsync(Claims, TestContext.Current.CancellationToken)).Names());
        Assert.False((await Folder().RepositoriesAsync(new TeamSpaceId("absent-team"), TestContext.Current.CancellationToken)).Allows(orderApi));
    }

    [Fact]
    public async Task A_configuration_linked_to_another_teams_file_allows_none_of_its_repositories()
    {
        Write(Claims, "config.yaml", "repositories:\n  github:\n    - claims/claims-api\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));

        Assert.Empty((await Folder().RepositoriesAsync(Payments, TestContext.Current.CancellationToken)).Names());
        Assert.Single((await Folder().RepositoriesAsync(Claims, TestContext.Current.CancellationToken)).Names());
    }

    [Fact]
    public async Task A_configuration_that_is_not_YAML_is_refused_when_its_repositories_are_read()
    {
        Write(Payments, "config.yaml", "repositories: [github\n");

        await Assert.ThrowsAsync<IOException>(async () => await Folder().RepositoriesAsync(Payments, TestContext.Current.CancellationToken));
    }

    private FileSystemTeamFolder Folder() => new(directory);

    private void Large(string path)
    {
        var file = Path.Combine(directory, "payments-team", ".foundry", path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var large = File.Create(file);
        large.SetLength(FileSystemTeamFolder.MaxTextBytes + 1L);
    }

    private void WriteBytes(TeamSpaceId teamSpace, string path, byte[] content)
    {
        var file = Path.Combine(directory, teamSpace.Value, ".foundry", path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, content);
    }

    private void Write(TeamSpaceId teamSpace, string path, string content)
    {
        var file = Path.Combine(directory, teamSpace.Value, ".foundry", path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }
}
