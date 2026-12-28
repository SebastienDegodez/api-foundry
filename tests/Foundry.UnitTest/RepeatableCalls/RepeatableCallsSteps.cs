using System.Globalization;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of repeatable-calls.feature: two replicas on the same files. That the entry point reads the first answer, starts, then ends a
// call in this order, is proved by RepeatableCreationsApiTest. What a person reads is the message of the refusal, in French.
namespace Foundry.UnitTest.RepeatableCalls;

[Binding]
[Scope(Tag = "repeatable-calls")]
public sealed class RepeatableCallsSteps : IDisposable
{
    private const string Checkout = "checkout";
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private static readonly IUserAuthorization Someone = SignedInUser.MemberOf(Checkout);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-repeatable-calls-").FullName;
    private readonly PassTime clock = new();
    private readonly FileRepeatableCalls first;
    private readonly FileRepeatableCalls second;
    private (RepeatableCallId Id, CallPrint Print) running;
    private string? answer;
    private Exception? refusal;

    public RepeatableCallsSteps() => (first, second) = (new FileRepeatableCalls(directory, clock), new FileRepeatableCalls(directory, clock));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(?:que )?nous sommes le (\S+) à (\S+)$")]
    [When(@"^nous sommes le (\S+) à (\S+)$")]
    public void At(string day, string time) =>
        clock.Now = DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    [Given(@"^(?:que )?Karim demande « (.+) » avec la clé « (.+) », sans réponse encore$")]
    public async Task Starts(string content, string key)
    {
        running = (IdOf("Karim", key, Checkout), new CallPrint(content));
        await StartOn(first);
    }

    [Given(@"^(?:que )?Karim a créé « (.+) » avec la clé « (.+) » et lu « (.+) »$")]
    public Task Created(string content, string key, string read) => EndedAsync(content, key, CallAnswer.Of(read));

    [Given(@"^(?:que )?Karim a créé « (.+) » avec la clé « (.+) » et lu un secret$")]
    public Task CreatedASecret(string content, string key) => EndedAsync(content, key, CallAnswer.NeverRepeated);

    [Given(@"^(?:que )?cette demande est refusée$")]
    public Task Refused() => EndAsync(null);

    [When(@"^(?:qu')?il redemande « (.+) » avec la clé « (.+) » sur une autre réplique$")]
    public Task AsksAgain(string content, string key) => Asks("Karim", content, key, Checkout);

    [When(@"^(Lina|Karim) demande « (.+) » avec la clé « (.+) » dans (\S+)$")]
    public async Task Asks(string who, string content, string key, string space) =>
        refusal = await Record.ExceptionAsync(async () => answer = await new ReadFirstAnswerUseCase(second, Someone)
            .HandleAsync(new ReadFirstAnswerQuery(IdOf(who, key, space), new CallPrint(content)), Token));

    [When(@"^la même demande commence sur une autre réplique$")]
    public async Task StartsAtOnce() => refusal = await Record.ExceptionAsync(() => StartOn(second));

    [Then(@"^il lit « (.+) »$")]
    public void Reads(string expected) => Assert.Equal((expected, null), (answer, refusal));

    [Then(@"^rien n'a encore été répondu$")]
    public void NothingYet() => Assert.Equal((null, null), (answer, refusal));

    [Then(@"^il est refusé avec « (.+) »$")]
    public void IsRefused(string said) => Assert.Contains(said, French.Text(Assert.IsType<Exception>(refusal, exactMatch: false).Message), StringComparison.Ordinal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static RepeatableCallId IdOf(string who, string key, string space) =>
        RepeatableCallId.Of(new KeyHolder(new PersonId("https://id.acme.example", who), space == "aucun" ? null : new TeamSpaceId(space)), IdempotencyKey.Read(key)!);

    private Task StartOn(IRepeatableCallRepository replica) =>
        new StartRepeatableCallUseCase(replica, clock, Someone).HandleAsync(new StartRepeatableCallCommand(running.Id, running.Print), Token);

    private async Task EndedAsync(string content, string key, CallAnswer given)
    {
        await Starts(content, key);
        await EndAsync(given);
    }

    private Task EndAsync(CallAnswer? given) => new EndRepeatableCallUseCase(first, clock, Someone).HandleAsync(new EndRepeatableCallCommand(running.Id, running.Print, given), Token);
}
