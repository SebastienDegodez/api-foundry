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
    public void AnotherReplicaReadsTheOutputsWrittenAfterARestart()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);

        var read = Outputs().Written(Claims, Copilot, ClaimsApi).Operations;

        var operation = Assert.Single(read);
        Assert.Equal(Declare.Operations[0].Print, operation.Print);
        Assert.Equal(Declare.Operations[0].Answers.OrderBy(answer => answer.Key.Text), operation.Answers.OrderBy(answer => answer.Key.Text));
        Assert.Empty(skipped);
    }

    [Fact]
    public void NothingIsWrittenForAnApiNobodyAskedAbout()
    {
        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.Empty(skipped);
    }

    [Fact]
    public void AChangeStartsFromWhatAnotherReplicaWroteMeanwhile()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var seen = new List<WrittenAiOutputs>();

        Outputs().Update(Claims, Copilot, ClaimsApi, current =>
        {
            seen.Add(current);
            return current;
        });

        Assert.Equal([Declare.Operations[0].Print], seen.Single().Operations.Select(operation => operation.Print));
    }

    [Fact]
    public void EachTeamSpaceProviderApiAndVersionKeepsItsOwnOutputs()
    {
        var outputs = Outputs();
        outputs.Update(Claims, Copilot, ClaimsApi, _ => Declare);

        Assert.Empty(outputs.Written(Payments, Copilot, ClaimsApi).Operations);
        Assert.Empty(outputs.Written(Claims, OpenAi, ClaimsApi).Operations);
        Assert.Empty(outputs.Written(Claims, Copilot, ApiIdentity.Of("Order API", "1.0")).Operations);
        Assert.Empty(outputs.Written(Claims, Copilot, ApiIdentity.Of("Claims API", "2.0")).Operations);
        Assert.Single(outputs.Written(Claims, Copilot, ClaimsApi).Operations);
    }

    [Fact]
    public void AnApiNamedWithSeparatorsOrDotsStaysInsideItsTeamSpace()
    {
        var unsafeName = ApiIdentity.Of("../../etc/passwd \\ \0 ? *", "1/0");

        Outputs().Update(Claims, Copilot, unsafeName, _ => Declare);

        Assert.Single(Outputs().Written(Claims, Copilot, unsafeName).Operations);
        var document = Assert.Single(Documents(Claims));
        Assert.Matches(@"\A[0-9a-f]{64}\.json\z", Path.GetFileName(document));
        Assert.Equal(["claims-team"], Directory.GetDirectories(directory).Select(Path.GetFileName));
    }

    [Fact]
    public void TheNextOutputsReplaceTheFormerAndLeaveNoTemporaryFile()
    {
        var outputs = Outputs();
        outputs.Update(Claims, Copilot, ClaimsApi, _ => Declare);

        outputs.Update(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None());

        Assert.Empty(outputs.Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.All(Documents(Claims), file => Assert.EndsWith(".json", file, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TwoConcurrentChangesKeepEachOthersOutputs()
    {
        var outputs = Outputs();
        var other = Outputs();
        using var barrier = new Barrier(2);

        await Task.WhenAll(
            Task.Run(() => outputs.Update(Claims, Copilot, ClaimsApi, current =>
            {
                barrier.SignalAndWait(TimeSpan.FromMilliseconds(200));
                return new WrittenAiOutputs([.. current.Operations, Operation("POST /claims", "declare")]);
            }), TestContext.Current.CancellationToken),
            Task.Run(() => other.Update(Claims, Copilot, ClaimsApi, current =>
            {
                barrier.SignalAndWait(TimeSpan.FromMilliseconds(200));
                return new WrittenAiOutputs([.. current.Operations, Operation("GET /claims/{id}", "read")]);
            }), TestContext.Current.CancellationToken));

        Assert.Equal(["GET /claims/{id}", "POST /claims"], Outputs().Written(Claims, Copilot, ClaimsApi).Operations.Select(operation => operation.Print.Operation.Value).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task ManyConcurrentChangesAcrossStoresLoseNone()
    {
        const int count = 24;

        await Task.WhenAll(Enumerable.Range(0, count).Select(index => Task.Run(() =>
            Outputs().Update(Claims, Copilot, ClaimsApi, current =>
                new WrittenAiOutputs([.. current.Operations, Operation("GET /claims/" + index, "read" + index)])), TestContext.Current.CancellationToken)));

        Assert.Equal(count, Outputs().Written(Claims, Copilot, ClaimsApi).Operations.Count);
    }

    [Fact]
    public void AnUnreadableDocumentCountsAsNoOutputAndTheNextOutputsReplaceIt()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        File.WriteAllText(Documents(Claims).Single(), "{ not json");

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.Contains(skipped, message => message.Contains("unreadable", StringComparison.Ordinal));

        Outputs().Update(Claims, Copilot, ClaimsApi, current =>
        {
            Assert.Empty(current.Operations);
            return Declare;
        });
        Assert.Single(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
    }

    [Theory]
    [InlineData("""{"provider":"openai","api":"Claims API","version":"1.0","operations":[]}""")]
    [InlineData("""{"provider":"copilot-cli","api":"Order API","version":"1.0","operations":[]}""")]
    [InlineData("""{"provider":"copilot-cli","api":"Claims API","version":"2.0","operations":[]}""")]
    public void ADocumentWrittenForAnotherProviderApiOrVersionCountsAsNoOutput(string other)
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        File.WriteAllText(Documents(Claims).Single(), other);

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.Contains(skipped, message => message.Contains("another provider", StringComparison.Ordinal));
    }

    [Fact]
    public void ADocumentWithAnInvalidPrintCountsAsNoOutput()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        File.WriteAllText(Documents(Claims).Single(),
            """{"provider":"copilot-cli","api":"Claims API","version":"1.0","operations":[{"operation":"POST /claims","digest":"nope","answers":[]}]}""");

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
    }

    [Fact]
    public void ADocumentWithUnknownFieldsIsStillRead()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var document = Documents(Claims).Single();
        File.WriteAllText(document, File.ReadAllText(document).Replace("{\"provider\"", "{\"added\":1,\"provider\"", StringComparison.Ordinal));

        Assert.Single(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
    }

    [Fact]
    public void AnOversizedDocumentCountsAsNoOutputWithoutBeingRead()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        using (var stream = new FileStream(Documents(Claims).Single(), FileMode.Open, FileAccess.Write))
        {
            stream.SetLength(FileAiOutputs.LargestDocument + 1);
        }

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.Contains(skipped, message => message.Contains("larger than", StringComparison.Ordinal));
    }

    [Fact]
    public void OutputsBeyondTheLargestDocumentAreNotKept()
    {
        var huge = new string('x', FileAiOutputs.LargestDocument);
        var outputs = Outputs();
        outputs.Update(Claims, Copilot, ClaimsApi, _ => Declare);

        outputs.Update(Claims, Copilot, ClaimsApi, _ => new WrittenAiOutputs([Operation("POST /claims", "declare", huge)]));

        Assert.Equal(Declare.Operations[0].Answers.Values.Select(answer => answer.Json).Order(StringComparer.Ordinal),
            outputs.Written(Claims, Copilot, ClaimsApi).Operations.Single().Answers.Values.Select(answer => answer.Json).Order(StringComparer.Ordinal));
        Assert.Contains(skipped, message => message.Contains("Did not keep", StringComparison.Ordinal));
    }

    [Fact]
    public void ADocumentThatIsALinkIsNeverReadNorReplaced()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var document = Documents(Claims).Single();
        var elsewhere = Path.Combine(directory, "elsewhere.json");
        File.Move(document, elsewhere);
        File.CreateSymbolicLink(document, elsewhere);

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.Throws<IOException>(() => Outputs().Update(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None()));
        Assert.Contains("claims", File.ReadAllText(elsewhere), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("POST /claims", File.ReadAllText(elsewhere), StringComparison.Ordinal);
    }

    [Fact]
    public void ATeamFolderThatIsALinkIsNeverUsed()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        var elsewhere = Directory.CreateDirectory(Path.Combine(directory, "elsewhere")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(directory, Claims.Value), elsewhere);

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.Throws<IOException>(() => Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare));
        Assert.Empty(Directory.GetFileSystemEntries(elsewhere));
    }

    [Fact]
    public void AFolderWhereTheDocumentShouldBeIsNoOutput()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var document = Documents(Claims).Single();
        File.Delete(document);
        Directory.CreateDirectory(document);

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
    }

    [Theory]
    [InlineData("""{"provider":"copilot-cli","api":"Claims API","version":"1.0","operations":[null]}""")]
    [InlineData("""{"provider":"copilot-cli","api":"Claims API","version":"1.0","operations":[{"operation":"POST /claims","digest":"0000000000000000000000000000000000000000000000000000000000000000","answers":[null]}]}""")]
    public void ADocumentWithANullItemIsUnreadableAndTheNextOutputsReplaceIt(string document)
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        File.WriteAllText(Documents(Claims).Single(), document);

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.Contains(skipped, message => message.Contains("unreadable", StringComparison.Ordinal));
        Outputs().Update(Claims, Copilot, ClaimsApi, current =>
        {
            Assert.Empty(current.Operations);
            return Declare;
        });
        Assert.Single(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
    }

    [Fact]
    public async Task APipeAsTheDocumentIsNoOutputAndTheNextOutputsReplaceIt()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var document = Documents(Claims).Single();
        File.Delete(document);
        Mkfifo(document);

        var read = Task.Run(() => Outputs().Written(Claims, Copilot, ClaimsApi), TestContext.Current.CancellationToken);

        Assert.True(await Ended(read), "reading waits for a writer of the pipe");
        Assert.Empty((await read).Operations);
        var written = Task.Run(() => Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare), TestContext.Current.CancellationToken);
        Assert.True(await Ended(written), "the update waits for a writer of the pipe");
        await written;
        Assert.Single(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
    }

    [Fact]
    public async Task APipeAsTheLockFileIsReplacedWithoutBeingOpened()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        File.Delete(guard);
        Mkfifo(guard);

        var updated = Task.Run(() => Outputs().Update(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None()), TestContext.Current.CancellationToken);

        Assert.True(await Ended(updated), "the update waits for a writer of the pipe");
        await updated;
        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.True(new FileInfo(guard).Length > 0, "the lock was not published again");
    }

    [Fact]
    public void AnEmptyLockFileLeftByACrashDoesNotStopTheChanges()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        File.WriteAllBytes(guard, []);

        Outputs().Update(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None());

        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        Assert.Empty(Directory.GetFiles(Path.Combine(directory, Claims.Value), "*.tmp"));
    }

    [Fact]
    public async Task ManyFirstChangesOfATeamSpaceNeverSeeAnUnfinishedLockFile()
    {
        await Task.WhenAll(Enumerable.Range(0, 16).Select(index => Task.Run(() =>
            Outputs().Update(Claims, Copilot, ClaimsApi, current => new WrittenAiOutputs([.. current.Operations, Operation("GET /claims/" + index, "read" + index)])), TestContext.Current.CancellationToken)));

        Assert.Equal(16, Outputs().Written(Claims, Copilot, ClaimsApi).Operations.Count);
        Assert.Empty(Directory.GetFiles(Path.Combine(directory, Claims.Value), "*.tmp"));
    }

    [Fact]
    public void ALinkPlantedAtAFormerTemporaryNameIsNeverWrittenThrough()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var victim = Path.Combine(directory, "victim.txt");
        File.WriteAllText(victim, "another team's file");
        File.CreateSymbolicLink(Documents(Claims).Single() + ".tmp", victim);

        Outputs().Update(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None());

        Assert.Equal("another team's file", File.ReadAllText(victim));
        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
    }

    [Fact]
    public async Task AChangeWaitsForTheLockAnotherReplicaHoldsAndThenGoesOn()
    {
        Outputs().Update(Claims, Copilot, ClaimsApi, _ => Declare);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        var held = new FileStream(guard, FileMode.Open, FileAccess.Write, FileShare.None);
        Task updated;
        try
        {
            updated = Task.Run(() => Outputs().Update(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None()), TestContext.Current.CancellationToken);
            await Task.Delay(500, TestContext.Current.CancellationToken);
            Assert.False(updated.IsCompleted, "the change went on while another replica held the lock");
            Assert.Single(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
        }
        finally
        {
            await held.DisposeAsync();
        }

        Assert.True(await Ended(updated), "the change did not go on once the lock was free");
        await updated;
        Assert.Empty(Outputs().Written(Claims, Copilot, ClaimsApi).Operations);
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
