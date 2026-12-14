using System.Diagnostics;
using System.Text;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The skills and agents of the company and of a team space read from the team spaces directory (E4.1, §11 Isolation):
/// the reference skills of <c>reference/team-skills/</c> copied under a temporary directory, the company's as the
/// directory's own <c>.foundry/skills/</c>, each folder made a git checkout or not by the test. Team files are untrusted:
/// links, sizes, encodings, front matters, named pipes and refs are each refused without an exception.
/// </summary>
public sealed class FileSystemTeamSkillsTest : IDisposable
{
    private static readonly string Reference = Path.Combine(AppContext.BaseDirectory, "TeamContext", "reference", "team-skills");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private const string Commit = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";
    private const string OtherCommit = "0b1c2d3e4f5a69788796a5b4c3d2e1f00a1b2c3d";

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;
    private readonly FileSystemTeamSkills files;

    public FileSystemTeamSkillsTest()
    {
        Copy(Path.Combine(Reference, "company"), directory);
        Copy(Path.Combine(Reference, "payments-team"), Path.Combine(directory, "payments-team"));
        Copy(Path.Combine(Reference, "claims-team"), Path.Combine(directory, "claims-team"));
        files = new FileSystemTeamSkills(directory);
    }

    [Fact]
    public async Task The_company_skills_then_the_teams_are_read_and_the_malformed_one_is_refused_naming_its_file()
    {
        var skills = TeamSkills.Loaded(await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken));

        Assert.Equal(["acme-contract-numbers", "payments-iban-rules", "reviewer"], skills.Skills.Select(skill => skill.Name.Value));
        var company = skills.Skills[0];
        Assert.Equal(SkillScope.Company, company.Place.Scope);
        Assert.Equal(".foundry/skills/acme-contract-numbers/SKILL.md", company.Place.File);
        Assert.Equal("Contract numbers in the house format", company.Description);
        Assert.Equal("# Contract numbers\n\nEvery `contractNumber` is `CT-`, the year, `-`, then six digits: `CT-2026-000123`.", company.Instructions);
        Assert.Equal(
            [new SkillRefusal(new SkillPlace(SkillScope.Team, ".foundry/skills/broken-skill/SKILL.md"), SkillDefect.DescriptionMissing)],
            skills.Refusals);
    }

    [Fact]
    public async Task An_agent_brings_its_instructions_and_never_its_tools_nor_its_model()
    {
        var agent = TeamSkills.Loaded(await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken)).Cited("reviewer")!;

        Assert.Equal(SkillKind.Agent, agent.Place.Kind());
        Assert.Equal(".foundry/skills/reviewer.agent.md", agent.Place.File);
        Assert.Equal("Prefer values a payments clerk would recognise.", agent.Instructions);
    }

    [Fact]
    public async Task A_team_space_never_reads_the_skills_of_another_team_space()
    {
        Assert.Equal(
            ["acme-contract-numbers", "claims-only"],
            TeamSkills.Loaded(await files.SkillsOfAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken)).Skills.Select(skill => skill.Name.Value));
        Assert.DoesNotContain(await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken), reading => reading.Source.Place.File.Contains("claims", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_team_space_without_folder_reads_the_company_skills_alone()
    {
        Assert.Equal([".foundry/skills/acme-contract-numbers/SKILL.md"], await Files(new TeamSpaceId("new-team")));
        Assert.Empty(await new FileSystemTeamSkills(Path.Combine(directory, "nowhere")).SkillsOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Each_skill_carries_the_commit_its_checkout_is_at_through_its_branch()
    {
        Checkout(Path.Combine(directory, "payments-team"), "ref: refs/heads/main\n");
        Write(Path.Combine(directory, "payments-team/.git/refs/heads/main"), Commit + "\n");

        Assert.Equal(Commit, (await Version("payments-iban-rules")).Commit);
        Assert.Equal(SkillVersion.None(), await Version("acme-contract-numbers"));
    }

    [Fact]
    public async Task A_branch_packed_by_git_and_a_detached_head_give_their_commit()
    {
        Checkout(directory, "ref: refs/heads/main\n");
        Write(Path.Combine(directory, ".git/packed-refs"),
            "# pack-refs with: peeled fully-peeled sorted\n" + OtherCommit + " refs/heads/other\n" + Commit + " refs/heads/main\n");
        Checkout(Path.Combine(directory, "payments-team"), OtherCommit + "\n");

        Assert.Equal(Commit, (await Version("acme-contract-numbers")).Commit);
        Assert.Equal(OtherCommit, (await Version("payments-iban-rules")).Commit);
    }

    [Theory]
    [InlineData("ref: refs/../../../etc/passwd")]
    [InlineData("ref: refs/heads/../../config")]
    [InlineData("ref: heads/main")]
    [InlineData("ref: refs/heads/missing")]
    [InlineData("not a commit")]
    [InlineData("ref: refs//heads")]
    public async Task A_head_that_names_no_commit_or_leaves_git_gives_none(string head)
    {
        Checkout(Path.Combine(directory, "payments-team"), head + "\n");
        Write(Path.Combine(directory, "payments-team/.git/config"), Commit + "\n");

        Assert.Equal(SkillVersion.None(), await Version("payments-iban-rules"));
    }

    [Fact]
    public async Task A_linked_worktree_or_a_linked_head_gives_no_commit()
    {
        Write(Path.Combine(directory, "payments-team/.git"), "gitdir: /elsewhere\n");
        var outside = Path.Combine(directory, "head-elsewhere");
        File.WriteAllText(outside, Commit + "\n");
        Checkout(directory, "unused");
        File.Delete(Path.Combine(directory, ".git/HEAD"));
        File.CreateSymbolicLink(Path.Combine(directory, ".git/HEAD"), outside);

        Assert.Equal(SkillVersion.None(), await Version("payments-iban-rules"));
        Assert.Equal(SkillVersion.None(), await Version("acme-contract-numbers"));
    }

    [Fact]
    public async Task A_ref_folder_linked_outside_git_gives_no_commit()
    {
        Checkout(Path.Combine(directory, "payments-team"), "ref: refs/heads/main\n");
        var outside = Directory.CreateDirectory(Path.Combine(directory, "outside-heads")).FullName;
        Write(Path.Combine(outside, "main"), Commit + "\n");
        Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team/.git/refs/heads"), outside);

        Assert.Equal(SkillVersion.None(), await Version("payments-iban-rules"));
    }

    [Fact]
    public async Task A_skill_folder_or_a_file_linked_elsewhere_is_refused_unread()
    {
        var skills = Path.Combine(directory, "payments-team/.foundry/skills");
        Directory.CreateSymbolicLink(Path.Combine(skills, "claims-copy"), Path.Combine(directory, "claims-team/.foundry/skills/claims-only"));
        Directory.CreateDirectory(Path.Combine(skills, "linked-file"));
        File.CreateSymbolicLink(Path.Combine(skills, "linked-file/SKILL.md"), Path.Combine(directory, "claims-team/.foundry/skills/claims-only/SKILL.md"));
        File.CreateSymbolicLink(Path.Combine(skills, "linked.agent.md"), Path.Combine(skills, "reviewer.agent.md"));

        var readings = await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(
            [".foundry/skills/claims-copy", ".foundry/skills/linked-file/SKILL.md", ".foundry/skills/linked.agent.md"],
            readings.Where(reading => reading.Content is null).Select(reading => reading.Source.Place.File));
    }

    [Fact]
    public async Task A_skills_folder_linked_outside_its_team_space_is_not_read()
    {
        var team = Directory.CreateDirectory(Path.Combine(directory, "linked-team/.foundry")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(team, "skills"), Path.Combine(directory, "claims-team/.foundry/skills"));

        Assert.Equal([".foundry/skills/acme-contract-numbers/SKILL.md"], await Files(new TeamSpaceId("linked-team")));
    }

    [Fact]
    public async Task A_file_beyond_sixty_four_kibibytes_or_not_utf8_is_not_readable()
    {
        var skills = Path.Combine(directory, "payments-team/.foundry/skills");
        Write(Path.Combine(skills, "huge/SKILL.md"), "---\nname: huge\ndescription: Huge\n---\n" + new string('x', 64 * 1024));
        Directory.CreateDirectory(Path.Combine(skills, "latin"));
        File.WriteAllBytes(Path.Combine(skills, "latin/SKILL.md"), Encoding.Latin1.GetBytes("---\nname: latin\ndescription: Déjà\n---\nRègles"));

        Assert.Equal(
            [SkillDefect.FileNotReadable, SkillDefect.FileNotReadable],
            TeamSkills.Loaded(await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken)).Refusals
                .Where(refusal => refusal.Place.File.Contains("huge", StringComparison.Ordinal) || refusal.Place.File.Contains("latin", StringComparison.Ordinal))
                .Select(refusal => refusal.Defect));
    }

    [Fact]
    public async Task The_asynchronous_reading_gives_the_company_then_the_team_skills_as_the_synchronous_one_does()
    {
        var readings = await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["acme-contract-numbers", "payments-iban-rules", "reviewer"], TeamSkills.Loaded(readings).Skills.Select(skill => skill.Name.Value));
        Assert.Equal((await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken)).Select(reading => reading.Source.Place.File), readings.Select(reading => reading.Source.Place.File));
    }

    [Fact]
    public async Task The_asynchronous_reading_never_reads_the_skills_of_another_team_space()
    {
        var skills = TeamSkills.Loaded(await files.SkillsOfAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken));

        Assert.Equal(["acme-contract-numbers", "claims-only"], skills.Skills.Select(skill => skill.Name.Value));
    }

    [Fact]
    public async Task A_named_pipe_reads_as_not_readable_asynchronously_at_once()
    {
        var skill = Directory.CreateDirectory(Path.Combine(directory, "payments-team/.foundry/skills/piped")).FullName;
        Assert.SkipUnless(Mkfifo(Path.Combine(skill, "SKILL.md")) == 0, "mkfifo is available");

        var readings = await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken).AsTask()
            .WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);

        Assert.Null(Assert.Single(readings, reading => reading.Source.Place.File == ".foundry/skills/piped/SKILL.md").Content);
    }

    [Fact]
    public async Task A_named_pipe_reads_as_not_readable_at_once()
    {
        var skill = Directory.CreateDirectory(Path.Combine(directory, "payments-team/.foundry/skills/piped")).FullName;
        Assert.SkipUnless(Mkfifo(Path.Combine(skill, "SKILL.md")) == 0, "mkfifo is available");

        var readings = await Task.Run(async () => await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);

        Assert.Null(Assert.Single(readings, reading => reading.Source.Place.File == ".foundry/skills/piped/SKILL.md").Content);
    }

    [Fact]
    public async Task A_named_pipe_opened_past_every_check_never_blocks_and_reads_as_none()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux() || OperatingSystem.IsMacOS(), "named pipes are opened without blocking on Linux and macOS");
        var pipe = Path.Combine(directory, "SKILL.md");
        Assert.SkipUnless(Mkfifo(pipe) == 0, "mkfifo is available");
        var started = Stopwatch.StartNew();

        var text = await Task.Run(() => PatientFile.Text(pipe, FileSystemTeamSkills.Largest), TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);

        Assert.Null(text);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void A_file_opened_through_a_symbolic_link_past_every_check_reads_as_none()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux() || OperatingSystem.IsMacOS(), "links are never followed when opened on Linux and macOS");
        var target = Path.Combine(directory, "claims-team/.foundry/skills/claims-only/SKILL.md");
        var link = Path.Combine(directory, "swapped.md");
        File.CreateSymbolicLink(link, target);

        Assert.NotNull(PatientFile.Text(target, FileSystemTeamSkills.Largest));
        Assert.Null(PatientFile.Text(link, FileSystemTeamSkills.Largest));
        Assert.Null(PatientFile.Text(Path.Combine(directory, "claims-team"), FileSystemTeamSkills.Largest));
        Assert.Null(PatientFile.Text(Path.Combine(directory, "missing.md"), FileSystemTeamSkills.Largest));
    }

    [Fact]
    public void A_file_of_exactly_the_bound_is_read_and_an_empty_one_is_not()
    {
        var file = Path.Combine(directory, "bound.md");
        File.WriteAllText(file, "abcd");

        Assert.Equal("abcd", PatientFile.Text(file, 4));
        Assert.Null(PatientFile.Text(file, 3));
        File.WriteAllText(file, string.Empty);
        Assert.Null(PatientFile.Text(file, 4));
    }

    [Theory]
    [InlineData("name: plain\ndescription: No marker\n\nDo it")]
    [InlineData("---\nname: plain\ndescription: Never closed\nDo it")]
    [InlineData("---\n- a list\n- not a mapping\n---\nDo it")]
    [InlineData("---\nname: [unclosed\n---\nDo it")]
    [InlineData("---\nname: plain\nname: twice\ndescription: Duplicate keys\n---\nDo it")]
    [InlineData("---\na: &a [x, x, x, x, x, x, x, x, x, x]\nb: &b [*a, *a, *a, *a, *a, *a, *a, *a, *a, *a]\nc: [*b, *b, *b, *b, *b, *b, *b, *b, *b, *b]\nname: plain\ndescription: Aliases\n---\nDo it")]
    [InlineData("---\nname: plain\ndescription: Glued\n---Do it")]
    [InlineData("---\n---\nDo it")]
    public void A_file_whose_front_matter_is_missing_or_not_one_bounded_mapping_is_not_readable(string text)
    {
        Assert.Null(SkillFileText.Content(text));
    }

    [Fact]
    public void A_front_matter_beyond_four_kibibytes_is_not_read()
    {
        Assert.Null(SkillFileText.Content("---\nname: plain\ndescription: " + new string('d', 4096) + "\n---\nDo it"));
    }

    [Fact]
    public void A_front_matter_is_read_with_windows_line_endings_a_byte_order_mark_and_non_text_values()
    {
        var content = SkillFileText.Content("﻿---\r\nname: plain\r\ndescription: 42\r\n---\r\nDo it\r\n")!;

        Assert.Equal("plain", content.Heading.Name);
        Assert.Null(content.Heading.Description);
        Assert.Equal("Do it", content.Instructions);
        Assert.Equal(string.Empty, SkillFileText.Content("---\nname: plain\ndescription: d\n---")!.Instructions);
    }

    [Fact]
    public void A_bomb_of_aliases_in_the_front_matter_is_refused_not_expanded()
    {
        var bomb = "---\n" + string.Concat(Enumerable.Range(0, 12).Select(index => $"a{index}: &a{index} [x]\n"))
            + "b: [" + string.Join(", ", Enumerable.Range(0, 12).Select(index => $"*a{index}")) + "]\nname: plain\ndescription: d\n---\nDo it";

        Assert.Null(SkillFileText.Content(bomb));
    }

    [Fact]
    public async Task Only_the_first_sixty_four_entries_of_a_skills_folder_are_looked_at()
    {
        var skills = Path.Combine(directory, "payments-team/.foundry/skills");
        for (var index = 0; index < 70; index++)
        {
            Write(Path.Combine(skills, $"bulk-{index:00}/SKILL.md"), $"---\nname: bulk-{index:00}\ndescription: Bulk\n---\nDo it");
        }

        var team = (await Files(Payments)).Where(file => !file.Contains("acme", StringComparison.Ordinal)).ToList();

        // README.md and assets/ come first in name order and are no skill.
        Assert.Equal(FileSystemTeamSkills.MostEntries - 2, team.Count);
        Assert.Contains(".foundry/skills/bulk-60/SKILL.md", team);
        Assert.DoesNotContain(".foundry/skills/bulk-61/SKILL.md", team);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private async Task<List<string>> Files(TeamSpaceId teamSpaceId) => [.. (await files.SkillsOfAsync(teamSpaceId, TestContext.Current.CancellationToken)).Select(reading => reading.Source.Place.File)];

    private async Task<SkillVersion> Version(string name) => TeamSkills.Loaded(await files.SkillsOfAsync(Payments, TestContext.Current.CancellationToken)).Cited(name)!.Version;

    private static void Checkout(string folder, string head)
    {
        Directory.CreateDirectory(Path.Combine(folder, ".git/refs"));
        File.WriteAllText(Path.Combine(folder, ".git/HEAD"), head);
    }

    private static void Write(string file, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    private static void Copy(string from, string to)
    {
        foreach (var folder in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, folder)));
        }

        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            File.Copy(file, Path.Combine(to, Path.GetRelativePath(from, file)));
        }
    }

    private static int Mkfifo(string path)
    {
        try
        {
            using var process = Process.Start("mkfifo", [path]);
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return -1;
        }
    }
}
