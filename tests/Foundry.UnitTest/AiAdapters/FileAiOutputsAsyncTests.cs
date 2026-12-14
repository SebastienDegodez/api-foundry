using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// The asynchronous members of the AI outputs on disk: the same outputs written, read and replaced under the same lock as the
/// synchronous ones, a document that cannot be trusted counting as no output, and a cancelled caller cancelled. Real temporary
/// directories, no double.
/// </summary>
public sealed class FileAiOutputsAsyncTests : IDisposable
{
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly AiProvider OpenAi = new("openai");
    private static readonly ApiIdentity ClaimsApi = ApiIdentity.Of("Claims API", "1.0");
    private static readonly ValueOrigin Origin = ValueOrigin.SuggestedBy(Copilot, "gpt-4.1");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-ai-outputs-async-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private FileAiOutputs Outputs() => new(directory, skipped.Add);

    private static AnsweredOperation Operation(string key, string amount = "120.00") =>
        new(
            new OperationPrint(new OperationKey(key), OperationPrint.Sha256("declare")),
            new Dictionary<ValuePath, GapAnswer> { [new ValuePath("request.body.amount")] = new(amount, Origin) });

    private static WrittenAiOutputs Declare => new([Operation("POST /claims")]);

    private string Document(TeamSpaceId teamSpaceId) => Directory.GetFiles(Path.Combine(directory, teamSpaceId.Value, "ai-outputs")).Single();

    [Fact]
    public async Task AnotherReplicaReadsTheOutputsWrittenAfterARestart()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);

        var read = (await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations;

        var operation = Assert.Single(read);
        Assert.Equal(Declare.Operations[0].Print, operation.Print);
        Assert.Equal(Declare.Operations[0].Answers.Values.Select(answer => answer.Json), operation.Answers.Values.Select(answer => answer.Json));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task ReadsWhatTheSynchronousMemberWroteAndTheOtherWayRound()
    {
        var outputs = Outputs();
        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, TestContext.Current.CancellationToken);
        Assert.Single((await outputs.WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);

        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, current => new WrittenAiOutputs([.. current.Operations, Operation("POST /claims/{id}")]), Token);

        Assert.Equal(2, (await outputs.WrittenAsync(Claims, Copilot, ClaimsApi, TestContext.Current.CancellationToken)).Operations.Count);
    }

    [Fact]
    public async Task NothingIsWrittenForAnApiNobodyAskedAbout()
    {
        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task AChangeStartsFromWhatAnotherReplicaWroteMeanwhile()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        var seen = new List<WrittenAiOutputs>();

        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, current =>
        {
            seen.Add(current);
            return current;
        }, Token);

        Assert.Equal([Declare.Operations[0].Print], seen.Single().Operations.Select(operation => operation.Print));
    }

    [Fact]
    public async Task EachTeamSpaceProviderAndApiKeepsItsOwnOutputs()
    {
        var outputs = Outputs();
        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);

        Assert.Empty((await outputs.WrittenAsync(Payments, Copilot, ClaimsApi, Token)).Operations);
        Assert.Empty((await outputs.WrittenAsync(Claims, OpenAi, ClaimsApi, Token)).Operations);
        Assert.Single((await outputs.WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
    }

    [Fact]
    public async Task TheNextOutputsReplaceTheFormerAndLeaveNoTemporaryFile()
    {
        var outputs = Outputs();
        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);

        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), Token);

        Assert.Empty((await outputs.WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        Assert.All(Directory.GetFiles(Path.GetDirectoryName(Document(Claims))!), file => Assert.EndsWith(".json", file, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ManyConcurrentChangesAcrossStoresLoseNone()
    {
        const int count = 20;
        var changes = Enumerable.Range(0, count).Select(index => Outputs().UpdateAsync(
            Claims,
            Copilot,
            ClaimsApi,
            current => new WrittenAiOutputs([.. current.Operations, Operation("POST /claims/" + index)]),
            Token).AsTask());

        await Task.WhenAll(changes);

        Assert.Equal(count, (await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations.Count);
    }

    [Fact]
    public async Task AnUnreadableDocumentCountsAsNoOutputAndTheNextOutputsReplaceIt()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        await File.WriteAllTextAsync(Document(Claims), "{ not json", Token);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        Assert.Contains(skipped, message => message.Contains("unreadable", StringComparison.Ordinal));

        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, current =>
        {
            Assert.Empty(current.Operations);
            return Declare;
        }, Token);
        Assert.Single((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
    }

    [Theory]
    [InlineData("""{"provider":"openai","api":"Claims API","version":"1.0","operations":[]}""")]
    [InlineData("""{"provider":"copilot-cli","api":"Order API","version":"1.0","operations":[]}""")]
    [InlineData("""{"provider":"copilot-cli","api":"Claims API","version":"2.0","operations":[]}""")]
    public async Task ADocumentWrittenForAnotherProviderApiOrVersionCountsAsNoOutput(string other)
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        await File.WriteAllTextAsync(Document(Claims), other, Token);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        Assert.Contains(skipped, message => message.Contains("another provider", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ADocumentWithANullItemIsUnreadable()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        await File.WriteAllTextAsync(Document(Claims), """{"provider":"copilot-cli","api":"Claims API","version":"1.0","operations":[null]}""", Token);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        Assert.Contains(skipped, message => message.Contains("unreadable", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnOversizedDocumentCountsAsNoOutputWithoutBeingRead()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        await using (var stream = new FileStream(Document(Claims), FileMode.Open, FileAccess.Write))
        {
            stream.SetLength(FileAiOutputs.LargestDocument + 1);
        }

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        Assert.Contains(skipped, message => message.Contains("larger than", StringComparison.Ordinal));
    }

    [Fact]
    public async Task OutputsBeyondTheLargestDocumentAreNotKept()
    {
        var huge = new string('x', FileAiOutputs.LargestDocument);
        var outputs = Outputs();
        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);

        await outputs.UpdateAsync(Claims, Copilot, ClaimsApi, _ => new WrittenAiOutputs([Operation("POST /claims", huge)]), Token);

        Assert.Equal("120.00", (await outputs.WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations.Single().Answers.Values.Single().Json);
        Assert.Contains(skipped, message => message.Contains("Did not keep", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AFolderWhereTheDocumentShouldBeIsNoOutput()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        var document = Document(Claims);
        File.Delete(document);
        Directory.CreateDirectory(document);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
    }

    [Fact]
    public async Task ADocumentThatIsALinkIsNeverReadNorReplaced()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        var document = Document(Claims);
        var elsewhere = Path.Combine(directory, "elsewhere.json");
        File.Move(document, elsewhere);
        File.CreateSymbolicLink(document, elsewhere);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        await Assert.ThrowsAsync<IOException>(async () => await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), Token));
        Assert.Contains("POST /claims", await File.ReadAllTextAsync(elsewhere, Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnEmptyLockFileLeftByACrashDoesNotStopTheChanges()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        await File.WriteAllBytesAsync(guard, [], Token);

        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), Token);

        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        Assert.Equal(1, new FileInfo(guard).Length);
    }

    [Fact]
    public async Task AChangeWaitsForTheLockAnotherReplicaHoldsAndThenGoesOn()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        var held = new FileStream(guard, FileMode.Open, FileAccess.Write, FileShare.None);
        Task updated;
        try
        {
            updated = Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), Token).AsTask();
            await Task.Delay(500, Token);
            Assert.False(updated.IsCompleted, "the change went on while another replica held the lock");
        }
        finally
        {
            await held.DisposeAsync();
        }

        Assert.Same(updated, await Task.WhenAny(updated, Task.Delay(TimeSpan.FromSeconds(30), Token)));
        await updated;
        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
    }

    [Fact]
    public async Task AChangeStopsWaitingForTheLockWhenItsCallerCancels()
    {
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);
        var guard = Path.Combine(directory, Claims.Value, "ai-outputs.dotnet.lock");
        await using var held = new FileStream(guard, FileMode.Open, FileAccess.Write, FileShare.None);
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(Token);

        var updated = Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), caller.Token).AsTask();
        await Task.Delay(200, Token);
        await caller.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => updated);
        Assert.Single((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
        await held.DisposeAsync();
        var later = Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => WrittenAiOutputs.None(), Token).AsTask();
        Assert.Same(later, await Task.WhenAny(later, Task.Delay(TimeSpan.FromSeconds(30), Token)));
        await later;
        Assert.Empty((await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, Token)).Operations);
    }

    [Fact]
    public async Task ACancelledCallerIsCancelled()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Outputs().WrittenAsync(Claims, Copilot, ClaimsApi, cancelled.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Outputs().UpdateAsync(Claims, Copilot, ClaimsApi, _ => Declare, cancelled.Token));
    }
}
