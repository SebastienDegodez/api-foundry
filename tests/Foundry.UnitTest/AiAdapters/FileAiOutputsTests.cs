using System.Diagnostics;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// The AI outputs on disk (E1.7, PRD §11 Isolation, §11 Scalability): written once per team space, provider and API
/// version, read again by another replica, changed atomically under a lock so that two generations keep each other's
/// outputs, and a document that cannot be trusted counting as no output. Real temporary directories, no double.
/// </summary>
public sealed class FileAiOutputsTests : IDisposable
{
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly AiProvider OpenAi = new("openai");
    private static readonly ApiIdentity ClaimsApi = ApiIdentity.Of("Claims API", "1.0");
    private static readonly ValueOrigin Origin = ValueOrigin.SuggestedBy(Copilot, "gpt-4.1");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-ai-outputs-").FullName;
    private readonly List<string> skipped = [];
    private readonly List<string> pipes = [];

    public void Dispose()
    {
        foreach (var pipe in pipes.Where(File.Exists))
        {
            // Lets go of a reader waiting on a pipe, should a test have failed on one.
            using var released = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", "exec 3<>\"$0\"", pipe]) { UseShellExecute = false })!;
            released.WaitForExit();
        }

        Directory.Delete(directory, recursive: true);
    }

    private FileAiOutputs Outputs() => new(directory, skipped.Add);

    private static AnsweredOperation Operation(string key, string digestSeed, string amount = "120.00") =>
        new(
            new OperationPrint(new OperationKey(key), OperationPrint.Sha256(digestSeed)),
            new Dictionary<ValuePath, GapAnswer>
            {
                [new ValuePath("request.body.amount")] = new(amount, Origin),
                [new ValuePath("request.body.motif")] = new("\"Grêle\"", Origin),
            });

    private static WrittenAiOutputs Declare => new([Operation("POST /claims", "declare")]);

    private string[] Documents(TeamSpaceId teamSpaceId) =>
        Directory.Exists(Path.Combine(directory, teamSpaceId.Value, "ai-outputs"))
            ? Directory.GetFiles(Path.Combine(directory, teamSpaceId.Value, "ai-outputs"))
            : [];

    [Fact]
    public async Task AnotherReplicaReadsTheOutputsWrittenAfterARestart()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);

        var read = (await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations;

        var operation = Assert.Single(read);
        Assert.Equal(Declare.Operations[0].Print, operation.Print);
        Assert.Equal(Declare.Operations[0].Answers.OrderBy(answer => answer.Key.Text), operation.Answers.OrderBy(answer => answer.Key.Text));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task NothingIsWrittenForAnApiNobodyAskedAbout()
    {
        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task AChangeStartsFromWhatAnotherReplicaWroteMeanwhile()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var seen = new List<WrittenAiOutputs>();

        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, current =>
        {
            seen.Add(current);
            return current;
        }, TestContext.Current.CancellationToken);

        Assert.Equal([Declare.Operations[0].Print], seen.Single().Operations.Select(operation => operation.Print));
    }

    [Fact]
    public async Task EachTeamSpaceProviderApiAndVersionKeepsItsOwnOutputs()
    {
        var outputs = Outputs();
        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);

        Assert.Empty((await outputs.WrittenAsync(Payments, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.Empty((await outputs.WrittenAsync(Claims, OpenAi, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.Empty((await outputs.WrittenAsync(Claims, Copilot, ApiIdentity.Of("Order API", "1.0"), TestContext.Current.CancellationToken)).Operations);
        Assert.Empty((await outputs.WrittenAsync(Claims, Copilot, ApiIdentity.Of("Claims API", "2.0"), TestContext.Current.CancellationToken)).Operations);
        Assert.Single((await outputs.WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    [Fact]
    public async Task AnApiNamedWithSeparatorsOrDotsStaysInsideItsTeamSpace()
    {
        var unsafeName = ApiIdentity.Of("../../etc/passwd \\ \0 ? *", "1/0");

        await Outputs().UpdateAsync(Claims, Copilot, unsafeName, _ => Declare, TestContext.Current.CancellationToken);

        Assert.Single((await Outputs().WrittenAsync(Claims, Copilot, unsafeName, TestContext.Current.CancellationToken)).Operations);
        var document = Assert.Single(Documents(Claims));
        Assert.Matches(@"\A[0-9a-f]{64}\.json\z", Path.GetFileName(document));
        Assert.Equal(["claims-team"], Directory.GetDirectories(directory).Select(Path.GetFileName));
    }

    [Fact]
    public async Task TheNextOutputsReplaceTheFormerAndLeaveNoTemporaryFile()
    {
        var outputs = Outputs();
        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);

        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), TestContext.Current.CancellationToken);

        Assert.Empty((await outputs.WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.All(Documents(Claims), file => Assert.EndsWith(".json", file, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TwoConcurrentChangesKeepEachOthersOutputs()
    {
        var outputs = Outputs();
        var other = Outputs();
        using var barrier = new Barrier(2);

        await Task.WhenAll(
            Task.Run(async () => await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, current =>
            {
                barrier.SignalAndWait(TimeSpan.FromMilliseconds(200));
                return new WrittenAiOutputs([.. current.Operations, Operation("POST /claims", "declare")]);
            }, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken),
            Task.Run(async () => await other.UpdateAsync(Claims, Copilot, ClaimsApi, current =>
            {
                barrier.SignalAndWait(TimeSpan.FromMilliseconds(200));
                return new WrittenAiOutputs([.. current.Operations, Operation("GET /claims/{id}", "read")]);
            }, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken));

        Assert.Equal(["GET /claims/{id}", "POST /claims"], (await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations.Select(operation => operation.Print.Operation.Value).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task ManyConcurrentChangesAcrossStoresLoseNone()
    {
        const int count = 24;

        await Task.WhenAll(Enumerable.Range(0, count).Select(index => Task.Run(async () =>
            await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, current =>
                new WrittenAiOutputs([.. current.Operations, Operation("GET /claims/" + index, "read" + index)]), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken)));

        Assert.Equal(count, (await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations.Count);
    }

    [Fact]
    public async Task AnUnreadableDocumentCountsAsNoOutputAndTheNextOutputsReplaceIt()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        File.WriteAllText(Documents(Claims).Single(), "{ not json");

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.Contains(skipped, message => message.Contains("unreadable", StringComparison.Ordinal));

        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, current =>
        {
            Assert.Empty(current.Operations);
            return Declare;
        }, TestContext.Current.CancellationToken);
        Assert.Single((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    [Theory]
    [InlineData("""{"provider":"openai","api":"Claims API","version":"1.0","operations":[]}""")]
    [InlineData("""{"provider":"copilot-cli","api":"Order API","version":"1.0","operations":[]}""")]
    [InlineData("""{"provider":"copilot-cli","api":"Claims API","version":"2.0","operations":[]}""")]
    public async Task ADocumentWrittenForAnotherProviderApiOrVersionCountsAsNoOutput(string other)
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        File.WriteAllText(Documents(Claims).Single(), other);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.Contains(skipped, message => message.Contains("another provider", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ADocumentWithAnInvalidPrintCountsAsNoOutput()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        File.WriteAllText(Documents(Claims).Single(),
            """{"provider":"copilot-cli","api":"Claims API","version":"1.0","operations":[{"operation":"POST /claims","digest":"nope","answers":[]}]}""");

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    [Fact]
    public async Task ADocumentWithUnknownFieldsIsStillRead()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var document = Documents(Claims).Single();
        File.WriteAllText(document, File.ReadAllText(document).Replace("{\"provider\"", "{\"added\":1,\"provider\"", StringComparison.Ordinal));

        Assert.Single((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    [Fact]
    public async Task AnOversizedDocumentCountsAsNoOutputWithoutBeingRead()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        using (var stream = new FileStream(Documents(Claims).Single(), FileMode.Open, FileAccess.Write))
        {
            stream.SetLength(FileAiOutputs.LargestDocument + 1);
        }

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.Contains(skipped, message => message.Contains("larger than", StringComparison.Ordinal));
    }

    [Fact]
    public async Task OutputsBeyondTheLargestDocumentAreNotKept()
    {
        var huge = new string('x', FileAiOutputs.LargestDocument);
        var outputs = Outputs();
        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);

        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => new WrittenAiOutputs([Operation("POST /claims", "declare", huge)]), TestContext.Current.CancellationToken);

        Assert.Equal(Declare.Operations[0].Answers.Values.Select(answer => answer.Json).Order(StringComparer.Ordinal),
            (await outputs.WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations.Single().Answers.Values.Select(answer => answer.Json).Order(StringComparer.Ordinal));
        Assert.Contains(skipped, message => message.Contains("Did not keep", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ADocumentThatIsALinkIsNeverReadNorReplaced()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var document = Documents(Claims).Single();
        var elsewhere = Path.Combine(directory, "elsewhere.json");
        File.Move(document, elsewhere);
        File.CreateSymbolicLink(document, elsewhere);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        await Assert.ThrowsAsync<IOException>(async () => await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), TestContext.Current.CancellationToken));
        Assert.Contains("claims", File.ReadAllText(elsewhere), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("POST /claims", File.ReadAllText(elsewhere), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ATeamFolderThatIsALinkIsNeverUsed()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        var elsewhere = Directory.CreateDirectory(Path.Combine(directory, "elsewhere")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(directory, Claims.Value), elsewhere);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        await Assert.ThrowsAsync<IOException>(async () => await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken));
        Assert.Empty(Directory.GetFileSystemEntries(elsewhere));
    }

    [Fact]
    public async Task AFolderWhereTheDocumentShouldBeIsNoOutput()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var document = Documents(Claims).Single();
        File.Delete(document);
        Directory.CreateDirectory(document);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    [Theory]
    [InlineData("""{"provider":"copilot-cli","api":"Claims API","version":"1.0","operations":[null]}""")]
    [InlineData("""{"provider":"copilot-cli","api":"Claims API","version":"1.0","operations":[{"operation":"POST /claims","digest":"0000000000000000000000000000000000000000000000000000000000000000","answers":[null]}]}""")]
    public async Task ADocumentWithANullItemIsUnreadableAndTheNextOutputsReplaceIt(string document)
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        File.WriteAllText(Documents(Claims).Single(), document);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.Contains(skipped, message => message.Contains("unreadable", StringComparison.Ordinal));
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, current =>
        {
            Assert.Empty(current.Operations);
            return Declare;
        }, TestContext.Current.CancellationToken);
        Assert.Single((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    [Fact]
    public async Task APipeAsTheDocumentIsNoOutputAndTheNextOutputsReplaceIt()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var document = Documents(Claims).Single();
        File.Delete(document);
        Mkfifo(document);

        var read = Task.Run(async () => await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);

        Assert.True(await Ended(read), "reading waits for a writer of the pipe");
        Assert.Empty((await read).Operations);
        var written = Task.Run(async () => await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
        Assert.True(await Ended(written), "the update waits for a writer of the pipe");
        await written;
        Assert.Single((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    [Fact]
    public async Task APipeAsTheLockFileIsReplacedWithoutBeingOpened()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        File.Delete(guard);
        Mkfifo(guard);

        var updated = Task.Run(async () => await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);

        Assert.True(await Ended(updated), "the update waits for a writer of the pipe");
        await updated;
        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.True(new FileInfo(guard).Length > 0, "the lock was not published again");
    }

    [Fact]
    public async Task AnEmptyLockFileLeftByACrashDoesNotStopTheChanges()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        File.WriteAllBytes(guard, []);

        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), TestContext.Current.CancellationToken);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        Assert.Empty(Directory.GetFiles(Path.Combine(directory, Claims.Value), "*.tmp"));
    }

    [Fact]
    public async Task ManyFirstChangesOfATeamSpaceNeverSeeAnUnfinishedLockFile()
    {
        await Task.WhenAll(Enumerable.Range(0, 16).Select(index => Task.Run(async () =>
            await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, current => new WrittenAiOutputs([.. current.Operations, Operation("GET /claims/" + index, "read" + index)]), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken)));

        Assert.Equal(16, (await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations.Count);
        Assert.Empty(Directory.GetFiles(Path.Combine(directory, Claims.Value), "*.tmp"));
    }

    [Fact]
    public async Task ALinkPlantedAtAFormerTemporaryNameIsNeverWrittenThrough()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var victim = Path.Combine(directory, "victim.txt");
        File.WriteAllText(victim, "another team's file");
        File.CreateSymbolicLink(Documents(Claims).Single() + ".tmp", victim);

        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), TestContext.Current.CancellationToken);

        Assert.Equal("another team's file", File.ReadAllText(victim));
        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    [Fact]
    public async Task AChangeWaitsForTheLockAnotherReplicaHoldsAndThenGoesOn()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        var held = new FileStream(guard, FileMode.Open, FileAccess.Write, FileShare.None);
        Task updated;
        try
        {
            updated = Task.Run(async () => await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
            await Task.Delay(500, TestContext.Current.CancellationToken);
            Assert.False(updated.IsCompleted, "the change went on while another replica held the lock");
            Assert.Single((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
        }
        finally
        {
            await held.DisposeAsync();
        }

        Assert.True(await Ended(updated), "the change did not go on once the lock was free");
        await updated;
        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations);
    }

    private static async Task<bool> Ended(Task task) => await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken)) == task;

    private void Mkfifo(string pipe)
    {
        using var made = Process.Start(new ProcessStartInfo("/usr/bin/mkfifo", [pipe]) { UseShellExecute = false })!;
        made.WaitForExit();
        Assert.Equal(0, made.ExitCode);
        pipes.Add(pipe);
    }
}
