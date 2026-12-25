using System.Diagnostics;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The sandbox repository of the mocks of the partners (FR-604) as a git repository of the test, and its CI replayed by the test
/// (<see cref="MinuteAsync"/>): the very commands the delivered workflow runs, on the merge of the pull request then on the
/// default branch, against a real Microcks. The merge of a pull request is refused unless its check succeeded on its head, as a
/// forge does; the real GitHub adapter is proven by its own tests.
/// </summary>
internal sealed partial class SandboxFolder(IReadOnlyDictionary<string, string> environment) : ISandboxRepositoryForgeGateway, IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-sandbox-");
    private readonly SemaphoreSlim gate = new(1, 1);
    private SandboxPullRequest? workflow;
    private readonly SortedDictionary<string, Proposed> open = new(StringComparer.Ordinal);
    private string? imported;

    /// <summary>What the last command of the workflow printed, and its outcome.</summary>
    internal string Log { get; private set; } = string.Empty;

    /// <summary>The paths of the default branch.</summary>
    internal async Task<IReadOnlyList<string>> FilesAsync() => [.. (await InsideAsync(FilesOfMainAsync)).Select(file => file.Path)];

    internal async Task CreateAsync() => await InsideAsync(async () =>
    {
        await GitAsync("init", "--quiet", "--initial-branch=main");
        await File.WriteAllTextAsync(Path.Combine(folder.FullName, "README.md"), "# sandbox\n");
        await GitAsync("add", "--all");
        return await GitAsync("commit", "--quiet", "--message=README");
    });

    /// <summary>Thomas reviews the pull request of the workflow and merges it; false while there is none.</summary>
    internal async Task<bool> MergeWorkflowAsync() => await InsideAsync(async () =>
    {
        if (workflow is not { } asked)
        {
            return false;
        }

        await WriteAsync(asked);
        return true;
    });

    /// <summary>These files on the default branch, as if they had been merged.</summary>
    internal Task HoldAsync(IReadOnlyList<SandboxText> files) => InsideAsync(async () =>
    {
        await WriteAsync(new SandboxPullRequest(SandboxPullRequest.MocksBranch, new SandboxWords("Mocks", string.Empty), files, []));
        return true;
    });

    /// <summary>The default branch without this folder.</summary>
    internal Task RemoveAsync(string path) => InsideAsync(async () =>
    {
        await GitAsync("rm", "-r", "--quiet", path);
        return await GitAsync("commit", "--quiet", "--message=Remove");
    });

    /// <summary>The import of the default branch once more, as its schedule does.</summary>
    internal Task ImportAgainAsync() => InsideAsync(async () =>
    {
        Assert.True(await RunAsync("import"), Log);
        return true;
    });

    /// <summary>What the CI does of what is there: the check of the pull request, then the import of the default branch, once each.</summary>
    internal async Task MinuteAsync() => await InsideAsync(async () =>
    {
        foreach (var branch in open.Where(proposed => proposed.Value.Succeeded is null).Select(proposed => proposed.Key).ToList())
        {
            await CheckAsync(branch);
        }

        var main = await GitAsync("rev-parse", "main");
        if (File.Exists(Path.Combine(folder.FullName, SandboxWorkflow.Path)) && main != imported)
        {
            Assert.True(await RunAsync("import"), Log);
            imported = main;
        }

        return true;
    });

    /// <summary>What the check of the workflow says of this pull request, by another person or by Foundry.</summary>
    internal async Task<bool> ChecksAsync(IReadOnlyList<SandboxText> written, IReadOnlyList<string> removed)
    {
        await ProposeAsync(null!, new SandboxPullRequest(SandboxPullRequest.MocksBranch, new SandboxWords("Mocks", string.Empty), written, removed), CancellationToken.None);
        return await InsideAsync(() => CheckAsync(SandboxPullRequest.MocksBranch.Value));
    }

    public Task RequireRightsAsync(RepositoryName repository, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<SandboxReading> ReadAsync(RepositoryName repository, BranchName workflow, CancellationToken cancellationToken) => InsideAsync(async () =>
    {
        var proposals = new List<SandboxProposal>();
        foreach (var (branch, (head, succeeded)) in open)
        {
            var state = succeeded switch { null => SandboxProposalState.Waiting, true => SandboxProposalState.Ready, false => SandboxProposalState.Refused };
            proposals.Add(new SandboxProposal(new BranchName(branch), 1, head, new Uri("https://github.com/acme-org/sandbox/pull/1"), await ChangeOfAsync(head), state));
        }

        return new SandboxReading(SandboxTree.Of(await FilesOfMainAsync()), proposals, this.workflow?.Branch == workflow ? new Uri("https://github.com/acme-org/sandbox/pull/2") : null);
    });

    public Task ProposeAsync(RepositoryName repository, SandboxPullRequest pullRequest, CancellationToken cancellationToken) => InsideAsync(async () =>
    {
        if (!SandboxPullRequest.IsOfMocks(pullRequest.Branch))
        {
            workflow = pullRequest;
            return true;
        }

        await GitAsync("checkout", "--quiet", "-B", pullRequest.Branch.Value, "main");
        await WriteAsync(pullRequest);
        open[pullRequest.Branch.Value] = new Proposed(await GitAsync("rev-parse", pullRequest.Branch.Value), null);
        await GitAsync("checkout", "--quiet", "main");
        return true;
    });

    public Task MergeAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken) => InsideAsync(async () =>
    {
        if (open.GetValueOrDefault(proposal.Branch.Value) is { Succeeded: true } proposed && proposed.Head == proposal.Head)
        {
            await GitAsync("merge", "--quiet", "--message=merge", proposal.Head);
            open.Remove(proposal.Branch.Value);
        }

        return true;
    });

    public Task CloseAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken) => InsideAsync(() => Task.FromResult(open.Remove(proposal.Branch.Value)));

    public void Dispose()
    {
        gate.Dispose();
        folder.Delete(recursive: true);
    }

    /// <summary>The job of the pull request, on its merge into the default branch.</summary>
    private async Task<bool> CheckAsync(string branch)
    {
        var head = open[branch].Head;
        await GitAsync("checkout", "--quiet", "--detach", "main");
        await GitAsync("merge", "--quiet", "--no-ff", "--message=merge", head);
        var succeeded = await RunAsync("foundry-mocks");
        open[branch] = new Proposed(head, succeeded);
        await GitAsync("checkout", "--quiet", "main");
        return succeeded;
    }

    private async Task<T> InsideAsync<T>(Func<Task<T>> act)
    {
        await gate.WaitAsync();
        try
        {
            return await act();
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task WriteAsync(SandboxPullRequest asked)
    {
        foreach (var file in asked.Written)
        {
            var path = Path.Combine(folder.FullName, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, file.Text);
        }

        foreach (var path in asked.Removed)
        {
            File.Delete(Path.Combine(folder.FullName, path));
        }

        await GitAsync("add", "--all");
        await GitAsync("commit", "--quiet", "--message=" + asked.Words.Title);
    }

    private async Task<List<SandboxFile>> FilesOfMainAsync() =>
        [.. Lines(await GitAsync("ls-tree", "-r", "main")).Select(line => line.Split('\t')).Select(entry => new SandboxFile(entry[1], new BlobId(entry[0].Split(' ')[2])))];

    private async Task<SandboxChange> ChangeOfAsync(string head)
    {
        var changed = Lines(await GitAsync("diff", "--raw", "--no-renames", "--no-abbrev", "main..." + head)).Select(line => line.Split('\t')).Select(entry => (Path: entry[1], Told: entry[0].Split(' '))).ToList();
        return new SandboxChange(
            changed.Where(file => file.Told[4] != "D").Select(file => new SandboxFile(file.Path, new BlobId(file.Told[3]))).ToValueList(),
            changed.Where(file => file.Told[4] == "D").Select(file => file.Path).ToValueList());
    }

    /// <summary>Runs the command of this job of the workflow, as the workflow says it, and tells whether it succeeded.</summary>
    private async Task<bool> RunAsync(string job)
    {
        var text = await File.ReadAllTextAsync(Path.Combine(folder.FullName, SandboxWorkflow.Path));
        var command = Command().Match(text[text.IndexOf("\n  " + job + ":\n", StringComparison.Ordinal)..]).Groups[1].Value;
        var (code, output) = await StartAsync("bash", ["-c", command], job == "import" ? environment : new Dictionary<string, string>());
        Log = command + " → " + code + "\n" + output;
        return code == 0;
    }

    private async Task<string> GitAsync(params string[] arguments)
    {
        var (code, output) = await StartAsync("git", ["-c", "user.name=acme-foundry[bot]", "-c", "user.email=foundry@example.test", "-c", "commit.gpgsign=false", "-c", "core.autocrlf=false", .. arguments], new Dictionary<string, string>());
        Assert.True(code == 0, "git " + string.Join(' ', arguments) + " → " + code + "\n" + output);
        return output.Trim();
    }

    private async Task<(int Code, string Output)> StartAsync(string program, IEnumerable<string> arguments, IReadOnlyDictionary<string, string> variables)
    {
        var start = new ProcessStartInfo(program, arguments) { WorkingDirectory = folder.FullName, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var (name, value) in variables)
        {
            start.Environment[name] = value;
        }

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await output + await errors);
    }

    private static string[] Lines(string text) => text.Split('\n', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The head of a pull request open, and what its check said there; nothing yet.</summary>
    private sealed record Proposed(string Head, bool? Succeeded);

    [GeneratedRegex("- run: (.+)")]
    private static partial Regex Command();
}
