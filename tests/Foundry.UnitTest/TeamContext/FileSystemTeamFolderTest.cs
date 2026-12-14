using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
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
    public async Task The_async_reads_give_the_settings_and_the_reception_of_the_sync_ones_and_the_standard_ones_without_a_file()
    {
        Write(Payments, "config.yaml", "traffic:\n  enabled: false\n  retentionDays: 3\n");
        var cancellation = TestContext.Current.CancellationToken;

        Assert.Equal(3, (await Folder().SettingsOfAsync(Payments, cancellation)).Retention.Days);
        Assert.Equal(ReceptionSwitch.Off, await Folder().ReceptionOfAsync(Payments, cancellation));
        Assert.Equal(TrafficSettings.Standard(), await Folder().SettingsOfAsync(Claims, cancellation));
        Assert.Equal(ReceptionSwitch.On, await Folder().ReceptionOfAsync(Claims, cancellation));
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

    private static readonly byte[] NotUtf8 = [0xC3, 0x28, (byte)'\n'];

    [Fact]
    public void Reads_the_seed_the_language_and_the_examples_mode_of_the_configuration()
    {
        Write(Payments, "config.yaml", "seed: 4211\nprLanguage: fr\nexamples: required-only\n");

        var configuration = Folder().Configuration(Payments);

        Assert.Equal(new Seed("4211"), configuration.Seed);
        Assert.Equal("fr", configuration.PullRequestLanguage.Code);
        Assert.Equal(ExamplesMode.RequiredOnly, configuration.Examples);
    }

    [Fact]
    public void A_seed_written_as_a_decimal_or_a_boolean_is_kept_as_text()
    {
        Write(Payments, "config.yaml", "seed: 1.5\n");
        Write(Claims, "config.yaml", "seed: true\n");

        Assert.Equal(new Seed("1.5"), Folder().Configuration(Payments).Seed);
        Assert.Equal(new Seed("true"), Folder().Configuration(Claims).Seed);
    }

    [Fact]
    public void A_configuration_without_folder_file_or_key_reads_without_seed_in_english_with_complete_examples()
    {
        Write(Claims, "config.yaml", "seed: \"  \"\nprLanguage: ~\n");

        foreach (var teamSpace in new[] { Payments, Claims })
        {
            var configuration = Folder().Configuration(teamSpace);
            Assert.Null(configuration.Seed);
            Assert.Equal("en", configuration.PullRequestLanguage.Code);
            Assert.Equal(ExamplesMode.Complete, configuration.Examples);
        }
    }

    [Fact]
    public void A_language_or_an_examples_mode_Foundry_does_not_know_is_refused()
    {
        Write(Payments, "config.yaml", "prLanguage: de\n");
        Write(Claims, "config.yaml", "examples: some\n");

        Assert.Throws<PullRequestLanguageNotSupportedException>(() => Folder().Configuration(Payments));
        Assert.Throws<ExamplesModeNotSupportedException>(() => Folder().Configuration(Claims));
    }

    [Fact]
    public void A_configuration_linked_out_of_its_team_space_or_not_yaml_is_absent_or_refused()
    {
        Write(Claims, "config.yaml", "seed: 99\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));
        WriteBytes(new TeamSpaceId("broken-team"), "config.yaml", NotUtf8);

        Assert.Null(Folder().Configuration(Payments).Seed);
        Assert.Throws<IOException>(() => Folder().Configuration(new TeamSpaceId("broken-team")));
    }

    [Theory]
    [InlineData("disabledAlgorithms: [boundary.values, pairwise]\n", new[] { "boundary.values", "pairwise" })]
    [InlineData("disabledAlgorithms:\n  - boundary.values\n  - pairwise\n", new[] { "boundary.values", "pairwise" })]
    [InlineData("disabledAlgorithms: [a, 42, a, \" \"]\n", new[] { "a" })]
    [InlineData("disabledAlgorithms: boundary.values\n", new string[0])]
    [InlineData("disabledAlgorithms: {a: b}\n", new string[0])]
    [InlineData("seed: 1\n", new string[0])]
    public void The_disabled_algorithms_are_the_list_in_flow_or_block_style(string configuration, string[] expected)
    {
        Write(Payments, "config.yaml", configuration);

        Assert.Equal(expected, Folder().DisabledAlgorithms(Payments).Names.Select(name => name.Value));
    }

    [Fact]
    public void No_algorithm_is_disabled_by_a_configuration_absent_linked_out_not_yaml_or_not_utf8()
    {
        Write(Claims, "config.yaml", "disabledAlgorithms: [pairwise]\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));
        Write(new TeamSpaceId("yaml-team"), "config.yaml", "{{{ x");
        WriteBytes(new TeamSpaceId("broken-team"), "config.yaml", NotUtf8);

        Assert.Empty(Folder().DisabledAlgorithms(Payments).Names);
        Assert.Empty(Folder().DisabledAlgorithms(new TeamSpaceId("unknown-team")).Names);
        Assert.Empty(Folder().DisabledAlgorithms(new TeamSpaceId("yaml-team")).Names);
        Assert.Empty(Folder().DisabledAlgorithms(new TeamSpaceId("broken-team")).Names);
        Assert.Equal(["pairwise"], Folder().DisabledAlgorithms(Claims).Names.Select(name => name.Value));
    }

    [Fact]
    public void The_dictionaries_are_the_csv_and_yaml_files_in_file_name_order_but_the_reserved_ones()
    {
        Write(Payments, "dictionaries/prices.csv", "price\n9.90\n");
        Write(Payments, "dictionaries/Zebra.yml", "animal: [zebra]\n");
        Write(Payments, "dictionaries/countries.yaml", "country: [fr]\n");
        Write(Payments, "dictionaries/links.yaml", "links: []\n");
        Write(Payments, "dictionaries/transitions.yaml", "transitions: []\n");
        Write(Payments, "dictionaries/notes.txt", "not a dictionary\n");
        Write(Payments, "dictionaries/.csv", "hidden\n");
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "dictionaries", "folder.csv"));

        Assert.Equal(["Zebra.yml", "countries.yaml", "prices.csv"], Folder().Dictionaries(Payments).Select(name => name.Value));
        Assert.Empty(Folder().Dictionaries(Claims));
    }

    [Fact]
    public void The_dictionaries_are_read_with_their_field_and_their_values_as_written()
    {
        Write(Payments, "dictionaries/prices.csv", "\uFEFF price \n\n 9.90 \n\"1,50\"\n\"say \"\"hi\"\"\"\n");
        Write(Payments, "dictionaries/countries.yaml", "country:\n  - fr\n  - 9.90\n  - ~\n  - null\n  - \"null\"\n  -\n  - 'de'\n");

        var dictionaries = Folder().ReadDictionaries(Payments);

        Assert.Equal(["countries.yaml", "prices.csv"], dictionaries.Select(dictionary => dictionary.Name.Value));
        Assert.Equal("country", dictionaries[0].Field);
        Assert.Equal(["fr", "9.90", "null", "de"], dictionaries[0].Values);
        Assert.Equal("price", dictionaries[1].Field);
        Assert.Equal(["9.90", "1,50", "say \"hi\""], dictionaries[1].Values);
        Assert.Empty(Folder().ReadDictionaries(Claims));
    }

    [Fact]
    public void A_dictionary_is_read_again_each_time_it_changes_on_disk()
    {
        Write(Payments, "dictionaries/countries.csv", "country\nfr\n");
        Assert.Equal(["fr"], Folder().ReadDictionaries(Payments).Single().Values);

        Write(Payments, "dictionaries/countries.csv", "country\nfr\nde\n");

        Assert.Equal(["fr", "de"], Folder().ReadDictionaries(Payments).Single().Values);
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
    public void A_dictionary_that_has_no_field_no_value_or_another_shape_is_refused(string file, string content)
    {
        Write(Payments, "dictionaries/" + file, content);

        var refused = Assert.Throws<DictionaryNotReadableException>(() => Folder().ReadDictionaries(Payments));
        Assert.Equal(file, refused.Name.Value);
    }

    [Fact]
    public void An_empty_dictionary_or_memory_file_reads_as_absent_like_an_empty_configuration()
    {
        Write(Payments, "dictionaries/empty.csv", string.Empty);
        Write(Payments, "memory/empty.yaml", string.Empty);

        Assert.Empty(Folder().Dictionaries(Payments));
        Assert.Empty(Folder().ReadDictionaries(Payments));
        Assert.Empty(Folder().ReadMemory(Payments));
    }

    [Fact]
    public void A_dictionary_the_host_may_not_read_is_an_input_output_error()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess, "Only an unprivileged Unix user is denied a file");
        Write(Payments, "dictionaries/countries.csv", "country\nfr\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(Path.Combine(directory, "payments-team", ".foundry", "dictionaries", "countries.csv"), UnixFileMode.None);
        }

        Assert.Throws<IOException>(() => Folder().DictionaryText(Payments, new DictionaryName("countries.csv")));
    }

    [Fact]
    public void A_dictionary_that_is_not_utf8_text_is_refused_by_every_read()
    {
        WriteBytes(Payments, "dictionaries/countries.csv", NotUtf8);

        Assert.Throws<DictionaryNotReadableException>(() => Folder().ReadDictionaries(Payments));
        Assert.Throws<DictionaryNotReadableException>(() => Folder().DictionaryText(Payments, new DictionaryName("countries.csv")));
    }

    [Fact]
    public void A_dictionary_linked_to_another_teams_file_is_refused_and_one_linked_inside_its_folder_is_read()
    {
        Write(Claims, "dictionaries/secret.csv", "secret\nvalue\n");
        Write(Payments, "shared/own.csv", "own\nvalue\n");
        var dictionaries = Path.Combine(directory, "payments-team", ".foundry", "dictionaries");
        Directory.CreateDirectory(dictionaries);
        File.CreateSymbolicLink(Path.Combine(dictionaries, "secret.csv"), Path.Combine(directory, "claims-team", ".foundry", "dictionaries", "secret.csv"));
        File.CreateSymbolicLink(Path.Combine(dictionaries, "own.csv"), Path.Combine(directory, "payments-team", ".foundry", "shared", "own.csv"));

        Assert.Equal("own.csv", Assert.Single(Folder().Dictionaries(Payments), name => name.Value == "own.csv").Value);
        Assert.Throws<DictionaryNotReadableException>(() => Folder().DictionaryText(Payments, new DictionaryName("secret.csv")));
        Assert.Equal("own\nvalue\n", Folder().DictionaryText(Payments, new DictionaryName("own.csv")));
        Assert.Throws<DictionaryNotReadableException>(() => Folder().ReadDictionaries(Payments));
    }

    [Fact]
    public void The_text_of_a_dictionary_is_read_only_for_a_dictionary_of_the_team_space()
    {
        Write(Payments, "dictionaries/countries.csv", "country\r\nfr\r\n");
        Write(Claims, "dictionaries/secret.csv", "secret\nvalue\n");
        Write(Payments, "dictionaries/links.yaml", "links: []\n");

        Assert.Equal("country\r\nfr\r\n", Folder().DictionaryText(Payments, new DictionaryName("countries.csv")));
        Assert.Null(Folder().DictionaryText(Payments, new DictionaryName("secret.csv")));
        Assert.Null(Folder().DictionaryText(Payments, new DictionaryName("../../claims-team/.foundry/dictionaries/secret.csv")));
        Assert.Null(Folder().DictionaryText(Payments, new DictionaryName("links.yaml")));
        Assert.Null(Folder().DictionaryText(Claims, new DictionaryName("countries.csv")));
    }

    [Fact]
    public void A_dictionary_text_is_read_with_the_rules_of_its_extension()
    {
        var csv = Folder().ReadDictionary(new DictionaryName("a.csv"), "field\nx\n");
        var yaml = Folder().ReadDictionary(new DictionaryName("a.yaml"), "field: [x]\n");

        Assert.Equal(csv.Values, yaml.Values);
        Assert.Throws<DictionaryNotReadableException>(() => Folder().ReadDictionary(new DictionaryName("a.yaml"), "field\nx\n"));
    }

    [Fact]
    public void The_memory_is_the_yaml_files_of_its_folder_in_file_name_order()
    {
        Write(Payments, "memory/payment.yml", "currency: [eur]\n");
        Write(Payments, "memory/Account.yaml", "iban: [FR76, DE89]\n");
        Write(Payments, "memory/notes.csv", "ignored\n");
        Write(Payments, "memory/notes.txt", "ignored\n");
        Write(Payments, "dictionaries/countries.yaml", "country: [fr]\n");

        var memory = Folder().ReadMemory(Payments);

        Assert.Equal(["Account.yaml", "payment.yml"], memory.Select(file => file.Name.Value));
        Assert.Equal(["FR76", "DE89"], memory[0].Values);
        Assert.Equal("currency", memory[1].Field);
        Assert.Empty(Folder().ReadMemory(Claims));
    }

    [Fact]
    public void A_memory_file_that_cannot_be_read_is_refused_by_name()
    {
        Write(Payments, "memory/shape.yaml", "iban: FR76\n");
        WriteBytes(Claims, "memory/bytes.yaml", NotUtf8);
        Write(Claims, "memory/other.yaml", "iban: [FR76]\n");

        Assert.Equal("shape.yaml", Assert.Throws<MemoryFileNotReadableException>(() => Folder().ReadMemory(Payments)).Name.Value);
        Assert.Equal("bytes.yaml", Assert.Throws<MemoryFileNotReadableException>(() => Folder().ReadMemory(Claims)).Name.Value);
        Assert.Throws<MemoryFileNotReadableException>(() => Folder().MemoryText(Claims, new DictionaryName("bytes.yaml")));
    }

    [Fact]
    public void A_memory_file_linked_to_another_teams_file_is_refused()
    {
        Write(Claims, "memory/secret.yaml", "iban: [FR76]\n");
        var memory = Path.Combine(directory, "payments-team", ".foundry", "memory");
        Directory.CreateDirectory(memory);
        File.CreateSymbolicLink(Path.Combine(memory, "secret.yaml"), Path.Combine(directory, "claims-team", ".foundry", "memory", "secret.yaml"));

        Assert.Throws<MemoryFileNotReadableException>(() => Folder().ReadMemory(Payments));
        Assert.Throws<MemoryFileNotReadableException>(() => Folder().MemoryText(Payments, new DictionaryName("secret.yaml")));
    }

    [Fact]
    public void The_text_of_a_memory_file_is_read_only_for_a_file_of_the_team_space()
    {
        Write(Payments, "memory/account.yaml", "iban: [FR76]\n");
        Write(Claims, "memory/secret.yaml", "iban: [DE89]\n");

        Assert.Equal("iban: [FR76]\n", Folder().MemoryText(Payments, new DictionaryName("account.yaml")));
        Assert.Null(Folder().MemoryText(Payments, new DictionaryName("secret.yaml")));
        Assert.Null(Folder().MemoryText(Payments, new DictionaryName("../../claims-team/.foundry/memory/secret.yaml")));
        Assert.Null(Folder().MemoryText(Claims, new DictionaryName("account.yaml")));
    }

    [Fact]
    public void The_text_of_the_configuration_is_read_whole_as_utf8()
    {
        Write(Payments, "config.yaml", "\uFEFFseed: 4211\r\n# école\r\n");

        Assert.Equal("\uFEFFseed: 4211\r\n# école\r\n", Folder().ConfigurationTextOf(Payments));
        Assert.False(Folder().ConfigurationUnreadable(Payments));
    }

    [Fact]
    public void An_empty_configuration_is_an_empty_text_and_not_unreadable()
    {
        Write(Payments, "config.yaml", string.Empty);

        Assert.Equal(string.Empty, Folder().ConfigurationTextOf(Payments));
        Assert.False(Folder().ConfigurationUnreadable(Payments));
        Assert.Null(Folder().Configuration(Payments).Seed);
    }

    [Fact]
    public void An_empty_configuration_linked_out_of_its_team_space_is_unreadable()
    {
        Write(Claims, "config.yaml", string.Empty);
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry"));
        File.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry", "config.yaml"), Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));

        Assert.Null(Folder().ConfigurationTextOf(Payments));
        Assert.True(Folder().ConfigurationUnreadable(Payments));
    }

    [Fact]
    public void An_absent_configuration_has_no_text_and_is_not_unreadable()
    {
        Assert.Null(Folder().ConfigurationTextOf(Payments));
        Assert.False(Folder().ConfigurationUnreadable(Payments));
    }

    [Fact]
    public void A_configuration_that_is_not_utf8_linked_out_or_not_a_file_has_no_text_and_is_unreadable()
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
            Assert.Null(Folder().ConfigurationTextOf(teamSpace));
            Assert.True(Folder().ConfigurationUnreadable(teamSpace), teamSpace.Value);
        }

        Assert.NotNull(Folder().ConfigurationTextOf(Claims));
    }

    [Fact]
    public void A_configuration_larger_than_the_bound_has_no_text_and_is_unreadable()
    {
        var file = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using (var large = File.Create(file))
        {
            large.SetLength(FileSystemTeamFolder.MaxTextBytes + 1L);
        }

        Assert.Null(Folder().ConfigurationTextOf(Payments));
        Assert.True(Folder().ConfigurationUnreadable(Payments));
    }

    [Fact]
    public void The_settings_of_a_configuration_text_are_what_the_reception_and_the_pull_requests_apply()
    {
        var folder = Folder();

        Assert.Equal(new ConfiguredSettings(true, "fr", "7", 7), folder.ReadConfiguration("prLanguage: fr\ntraffic:\n  retentionDays: 7\n"));
        Assert.Equal(new ConfiguredSettings(true, null, "7", null), folder.ReadConfiguration("traffic:\n  retentionDays: \"7\"\n"));
        Assert.Equal(new ConfiguredSettings(true, null, "soon", null), folder.ReadConfiguration("traffic:\n  retentionDays: soon\n"));
        Assert.Equal(new ConfiguredSettings(true, null, "0", null), folder.ReadConfiguration("traffic:\n  retentionDays: 0\n"));
        Assert.Equal(new ConfiguredSettings(true, null, "1", 1), folder.ReadConfiguration("traffic:\n  retentionDays: 1\n"));
        Assert.Equal(new ConfiguredSettings(true, null, "45", 45), folder.ReadConfiguration("traffic:\n  retentionDays: 45\n"));
        Assert.Equal(new ConfiguredSettings(true, null, null, null), folder.ReadConfiguration("seed: 1\n"));
        Assert.Equal(new ConfiguredSettings(true, null, null, null), folder.ReadConfiguration(""));
    }

    [Fact]
    public void Several_documents_or_a_text_that_is_not_yaml_are_not_one_configuration()
    {
        var folder = Folder();

        Assert.False(folder.ReadConfiguration("prLanguage: fr\n---\nprLanguage: en\n").SingleDocument);
        Assert.Equal("fr", folder.ReadConfiguration("prLanguage: fr\n---\nprLanguage: en\n").Language);
        Assert.Equal(ConfiguredSettings.Unread(), folder.ReadConfiguration("{{{ x"));
        Assert.Equal(ConfiguredSettings.Unread(), folder.ReadConfiguration("a: [1\n---\nb: 2\n"));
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
    public void A_decimal_retention_is_written_back_as_written_and_is_no_whole_number(string written, string text)
    {
        var settings = Folder().ReadConfiguration("traffic:\n  retentionDays: " + written + "\n");

        Assert.Equal(new ConfiguredSettings(true, null, text, null), settings);
    }

    [Fact]
    public void A_decimal_seed_is_kept_as_written()
    {
        Write(Payments, "config.yaml", "seed: 7.50\n");

        Assert.Equal(new Seed("7.50"), Folder().Configuration(Payments).Seed);
    }

    [Fact]
    public void A_dictionary_or_a_memory_file_over_the_bound_is_refused()
    {
        Large("dictionaries/big.csv");
        Large("memory/big.yaml");

        Assert.Throws<DictionaryNotReadableException>(() => Folder().ReadDictionaries(Payments));
        Assert.Throws<DictionaryNotReadableException>(() => Folder().DictionaryText(Payments, new DictionaryName("big.csv")));
        Assert.Throws<MemoryFileNotReadableException>(() => Folder().ReadMemory(Payments));
        Assert.Throws<MemoryFileNotReadableException>(() => Folder().MemoryText(Payments, new DictionaryName("big.yaml")));
    }

    [Fact]
    public void A_named_pipe_in_the_dictionaries_or_the_memory_is_neither_listed_nor_read()
    {
        Write(Payments, "dictionaries/countries.csv", "country\nfr\n");
        var dictionaries = Path.Combine(directory, "payments-team", ".foundry", "dictionaries");
        var memory = Path.Combine(directory, "payments-team", ".foundry", "memory");
        Directory.CreateDirectory(memory);
        Assert.Equal(0, Mkfifo(Path.Combine(dictionaries, "pipe.csv")));
        Assert.Equal(0, Mkfifo(Path.Combine(memory, "pipe.yaml")));

        Assert.Equal(["countries.csv"], Folder().Dictionaries(Payments).Select(name => name.Value));
        Assert.Equal(["fr"], Folder().ReadDictionaries(Payments).Single().Values);
        Assert.Null(Folder().DictionaryText(Payments, new DictionaryName("pipe.csv")));
        Assert.Empty(Folder().ReadMemory(Payments));
        Assert.Null(Folder().MemoryText(Payments, new DictionaryName("pipe.yaml")));
    }

    [Fact]
    public void A_dictionaries_folder_linked_outside_the_team_space_lists_its_names_but_refuses_to_read_them()
    {
        var outside = Directory.CreateTempSubdirectory("outside").FullName;
        try
        {
            File.WriteAllText(Path.Combine(outside, "secret.csv"), "secret\nvalue\n");
            Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry"));
            Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team", ".foundry", "dictionaries"), outside);

            Assert.Equal(["secret.csv"], Folder().Dictionaries(Payments).Select(name => name.Value));
            Assert.Throws<DictionaryNotReadableException>(() => Folder().ReadDictionaries(Payments));
            Assert.Throws<DictionaryNotReadableException>(() => Folder().DictionaryText(Payments, new DictionaryName("secret.csv")));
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
    public void Every_argument_is_required(string member, string parameter)
    {
        var folder = Folder();
        var countries = new DictionaryName("countries.csv");
        Action call = (member, parameter) switch
        {
            ("Configuration", _) => () => folder.Configuration(null!),
            ("DisabledAlgorithms", _) => () => folder.DisabledAlgorithms(null!),
            ("AiProviderOf", _) => () => folder.AiProviderOf(null!),
            ("Dictionaries", _) => () => folder.Dictionaries(null!),
            ("ReadDictionaries", _) => () => folder.ReadDictionaries(null!),
            ("ReadMemory", _) => () => folder.ReadMemory(null!),
            ("DictionaryText", "teamSpaceId") => () => folder.DictionaryText(null!, countries),
            ("DictionaryText", _) => () => folder.DictionaryText(Payments, null!),
            ("MemoryText", "teamSpaceId") => () => folder.MemoryText(null!, countries),
            ("MemoryText", _) => () => folder.MemoryText(Payments, null!),
            ("ConfigurationTextOf", _) => () => folder.ConfigurationTextOf(null!),
            ("ConfigurationUnreadable", _) => () => folder.ConfigurationUnreadable(null!),
            ("ReadDictionary", "dictionary") => () => folder.ReadDictionary(null!, "FR;France\n"),
            ("ReadDictionary", _) => () => folder.ReadDictionary(countries, null!),
            ("ReadConfiguration", _) => () => folder.ReadConfiguration(null!),
            ("SettingsOf", _) => () => folder.SettingsOf(null!),
            ("ReceptionOf", _) => () => folder.ReceptionOf(null!),
            ("Repositories", _) => () => folder.Repositories(null!),
            ("HandlingOf", _) => () => folder.HandlingOf(null!),
            _ => () => folder.PrimarySource(null!),
        };

        Assert.Throws<ArgumentNullException>(parameter, call);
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
    public void Sources_primary_microcks_designates_microcks_and_anything_else_the_repository()
    {
        var shop = new TeamSpaceId("shop-team");
        Write(Payments, "config.yaml", "sources:\n  primary: microcks\n");
        Write(Claims, "config.yaml", "sources:\n  primary: gitlab\n");
        Write(shop, "config.yaml", "sources:\n  primary: [microcks]\n");

        Assert.Equal(
            [PrimarySource.Microcks, PrimarySource.Git, PrimarySource.Git, PrimarySource.Git],
            [Folder().PrimarySource(Payments), Folder().PrimarySource(Claims), Folder().PrimarySource(shop), Folder().PrimarySource(new TeamSpaceId("unknown-team"))]);
    }

    [Fact]
    public void Microcks_in_any_case_is_microcks()
    {
        Write(Payments, "config.yaml", "sources:\n  primary: MicroCKS\n");

        Assert.Same(PrimarySource.Microcks, Folder().PrimarySource(Payments));
    }

    [Fact]
    public void A_configuration_linked_to_another_teams_file_designates_no_primary_source()
    {
        Write(Claims, "config.yaml", "sources:\n  primary: microcks\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));

        Assert.Same(PrimarySource.Git, Folder().PrimarySource(Payments));
        Assert.Same(PrimarySource.Microcks, Folder().PrimarySource(Claims));
    }

    [Fact]
    public void Allows_the_repositories_its_configuration_names_by_forge()
    {
        Write(Payments, "config.yaml", "seed: 4211\nrepositories:\n  github:\n    - payments/order-api\n    - payments/order-api-read-only\n");

        var allowed = Folder().Repositories(Payments);

        Assert.True(allowed.Allows(new RepositoryName(Forge.GitHub, "payments/order-api")));
        Assert.False(allowed.Allows(new RepositoryName(Forge.GitHub, "payments/claims")));
        Assert.Equal(["payments/order-api", "payments/order-api-read-only"], allowed.Names().Select(name => name.Value));
    }

    [Fact]
    public void Allows_the_Azure_DevOps_repositories_its_configuration_names_on_Azure_DevOps_only()
    {
        Write(Payments, "config.yaml", "repositories:\n  azure-devops:\n    - contoso/Payments/order-api\n  github:\n    - payments/order-api\n");

        var allowed = Folder().Repositories(Payments);

        Assert.True(allowed.Allows(new RepositoryName(Forge.AzureDevOps, "contoso/Payments/order-api")));
        Assert.False(allowed.Allows(new RepositoryName(Forge.GitHub, "contoso/order-api")));
        Assert.True(allowed.Allows(new RepositoryName(Forge.GitHub, "Payments/Order-API")));
        Assert.Equal([Forge.GitHub, Forge.AzureDevOps], allowed.Names().Select(name => name.Forge));
    }

    [Fact]
    public void Allows_no_repository_unless_its_configuration_names_one_its_forge_knows()
    {
        Write(Payments, "config.yaml", "seed: 4211\n");
        Write(Claims, "config.yaml", "repositories:\n  gitlab:\n    - payments/order-api\n  github:\n    - payments\n    - [payments/order-api]\n    - 42\n    - payments/../order-api\n");
        var orderApi = new RepositoryName(Forge.GitHub, "payments/order-api");

        Assert.Empty(Folder().Repositories(Payments).Names());
        Assert.Empty(Folder().Repositories(Claims).Names());
        Assert.False(Folder().Repositories(new TeamSpaceId("absent-team")).Allows(orderApi));
    }

    [Fact]
    public void A_configuration_linked_to_another_teams_file_allows_none_of_its_repositories()
    {
        Write(Claims, "config.yaml", "repositories:\n  github:\n    - claims/claims-api\n");
        var link = Path.Combine(directory, "payments-team", ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, Path.Combine(directory, "claims-team", ".foundry", "config.yaml"));

        Assert.Empty(Folder().Repositories(Payments).Names());
        Assert.Single(Folder().Repositories(Claims).Names());
    }

    [Fact]
    public void A_configuration_that_is_not_YAML_is_refused_when_its_repositories_are_read()
    {
        Write(Payments, "config.yaml", "repositories: [github\n");

        Assert.Throws<IOException>(() => Folder().Repositories(Payments));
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
