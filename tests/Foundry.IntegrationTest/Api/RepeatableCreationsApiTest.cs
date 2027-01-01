using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.Access;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The creations asked with an <c>Idempotency-Key</c> through the HTTP API, on two replicas that share their state: the first answer is
/// given again and nothing is made twice, a secret is never kept, and a caller who leaves before the answer finds it when they come back.
/// </summary>
public sealed class RepeatableCreationsApiTest : IDisposable
{
    private const string Key = "8e03978e-40d5-43e8-bc93-6894a57f9324";
    private const string Generation = "/api/proposals";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-repeatable-creations-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly List<FoundryHost> replicas = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        replicas.ForEach(replica => replica.Dispose());
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_same_key_and_content_give_the_first_answer_on_every_replica_and_create_once(string mode)
    {
        var (first, second) = (Started(mode), Started(mode));

        var created = await SendAsync(first, Upload(Proposals.Contract), Key);
        var again = await SendAsync(second, Upload(Proposals.Contract), Key);

        Assert.Equal(HttpStatusCode.Created, created.Status);
        Assert.StartsWith("/api/proposals/", created.Location, StringComparison.Ordinal);
        Assert.Equal(created, again);
        Assert.Equal(1, await OpenAsync(second));
    }

    [Fact]
    public async Task The_same_key_with_another_content_or_address_is_refused_and_creates_nothing()
    {
        var host = Started("file");
        await SendAsync(host, Upload(Proposals.Contract), Key);

        var other = await SendAsync(host, Upload(Proposals.Contract.Replace("1.3", "1.4", StringComparison.Ordinal)), Key);
        var elsewhere = await SendAsync(host, Upload(Proposals.Contract), Key, Generation + "?again=1");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, IdempotencyKeyReusedException.Reason), (other.Status, Reason(other)));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, IdempotencyKeyReusedException.Reason), (elsewhere.Status, Reason(elsewhere)));
        Assert.Equal(1, await OpenAsync(host));
    }

    /// <summary>A generation cannot be tried: its key is not given up for a word it does not read.</summary>
    [Fact]
    public async Task A_creation_that_cannot_be_tried_keeps_its_key()
    {
        var host = Started("file");

        await SendAsync(host, Upload(Proposals.Contract), Key, Generation + "?dryRun=true");
        await SendAsync(host, Upload(Proposals.Contract), Key, Generation + "?dryRun=true");

        Assert.Equal(1, await OpenAsync(host));
    }

    [Fact]
    public async Task Without_a_key_or_with_the_key_of_someone_else_each_request_creates()
    {
        var host = Started("file");

        await SendAsync(host, Upload(Proposals.Contract), null);
        await SendAsync(host, Upload(Proposals.Contract), null);
        await SendAsync(host, Upload(Proposals.Contract), Key);
        await SendAsync(host, Upload(Proposals.Contract), Key, person: "lina");

        Assert.Equal(4, await OpenAsync(host));
    }

    [Fact]
    public async Task A_key_too_long_is_a_bad_request_that_creates_nothing()
    {
        var host = Started("file");

        var refused = await SendAsync(host, Upload(Proposals.Contract), new string('k', IdempotencyKey.Longest + 1));

        Assert.Equal((HttpStatusCode.BadRequest, "TextTooLong"), (refused.Status, Reason(refused)));
        Assert.Contains(RepeatableCreation.Header, refused.Body, StringComparison.Ordinal);
        Assert.Equal(0, await OpenAsync(host));
    }

    [Fact]
    public async Task A_request_that_was_refused_is_made_again_with_the_same_key()
    {
        var host = Started("file");
        var refused = await SendAsync(host, Upload("openapi: 3.0.3\n"), Key);
        var unread = await SendAsync(host, new StringContent("{}", Encoding.UTF8, "application/json"), Key);

        var created = await SendAsync(host, Upload(Proposals.Contract), Key);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, HttpStatusCode.UnsupportedMediaType, HttpStatusCode.Created), (refused.Status, unread.Status, created.Status));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_personal_token_is_created_once_and_its_secret_is_never_kept(string mode)
    {
        var host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, mode), clock);
        replicas.Add(host);
        await host.GiveAsync(SpaceRole.Contributor);
        object asked = new { name = "poste de Karim", space = "checkout", permission = "reading", days = 30 };

        var (created, answer, _) = await host.AsKarimAsync(HttpMethod.Post, PersonalTokenHost.Route, asked, headers: (RepeatableCreation.Header, Key));
        var (again, refusal, _) = await host.AsKarimAsync(HttpMethod.Post, PersonalTokenHost.Route, asked, headers: (RepeatableCreation.Header, Key));
        var (_, list, _) = await host.AsKarimAsync(HttpMethod.Get, PersonalTokenHost.Route);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Conflict, SecretShownOnceException.Reason), (created, again, Proposals.Refusal(refusal)));
        Assert.Single(list.GetProperty("tokens").EnumerateArray());
        var random = answer.GetProperty("token").GetString()!["foundry_pat_".Length..];
        Assert.DoesNotContain(folder.EnumerateFiles("*", SearchOption.AllDirectories), file => ReadShared(file.FullName).Contains(random, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_caller_who_leaves_before_the_answer_finds_it_when_they_come_back()
    {
        SlowForge forge = new();
        var host = Started("file", forge);
        var route = await PullRequestOfAsync(host);
        using CancellationTokenSource leaves = new();
        var left = SendAsync(host, Target(), Key, route, stop: leaves.Token);
        await forge.Asked.Task.WaitAsync(TimeSpan.FromSeconds(30), Stop);

        var meanwhile = await SendAsync(host, Target(), Key, route);
        await leaves.CancelAsync();
        forge.Goes.SetResult();
        await Record.ExceptionAsync(() => left);
        var found = await FirstEndedAsync(() => SendAsync(host, Target(), Key, route));

        Assert.Equal((HttpStatusCode.Conflict, FirstCallRunningException.Reason), (meanwhile.Status, Reason(meanwhile)));
        Assert.Equal((HttpStatusCode.Created, SlowForge.Address), (found.Status, found.Location));
        Assert.Equal(1, forge.Opened);
    }

    [Fact]
    public async Task After_a_failure_nobody_foresaw_the_key_stays_taken_as_what_was_made_is_unknown()
    {
        SlowForge forge = new();
        var host = Started("file", forge);
        var route = await PullRequestOfAsync(host);
        forge.Goes.SetException(new InvalidOperationException("the forge answered what nobody foresaw"));

        var failed = await SendAsync(host, Target(), Key, route);
        var again = await SendAsync(host, Target(), Key, route);

        Assert.Equal(HttpStatusCode.InternalServerError, failed.Status);
        Assert.Equal((HttpStatusCode.Conflict, FirstCallRunningException.Reason), (again.Status, Reason(again)));
    }

    [Fact]
    public async Task A_stop_of_Foundry_lets_the_request_end_and_keeps_its_answer()
    {
        TaskCompletionSource drained = new();
        SlowForge forge = new() { Drained = drained.Task };
        var host = Started("file", forge);
        var route = await PullRequestOfAsync(host);
        var asked = SendAsync(host, Target(), Key, route);
        await forge.Asked.Task.WaitAsync(TimeSpan.FromSeconds(30), Stop);

        host.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        forge.Goes.SetResult();
        var answer = await asked;
        drained.SetResult();
        var found = await SendAsync(Started("file"), Target(), Key, route);

        Assert.Equal((HttpStatusCode.Created, SlowForge.Address), (answer.Status, answer.Location));
        Assert.Equal(answer, found);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static string ReadShared(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, Encoding.Latin1);
        return reader.ReadToEnd();
    }

    /// <summary>The address that opens the pull request of a proposal ready for it.</summary>
    private static async Task<string> PullRequestOfAsync(FoundryHost host)
    {
        var proposal = await Proposals.Seed(host.Services);
        await Proposals.AcceptBoth(host.Services, proposal);
        return $"/api/proposals/{proposal}/pull-request";
    }

    /// <summary>The first answer that is not « still running ».</summary>
    private static async Task<Answer> FirstEndedAsync(Func<Task<Answer>> ask)
    {
        var giveUp = DateTime.UtcNow.AddSeconds(30);
        var answer = await ask();
        while (answer.Status == HttpStatusCode.Conflict && DateTime.UtcNow < giveUp)
        {
            await Task.Delay(20, Stop);
            answer = await ask();
        }

        return answer;
    }

    private static MultipartFormDataContent Upload(string contract) => new()
    {
        { new ByteArrayContent(Encoding.UTF8.GetBytes(contract)), "contract", "order-api.yaml" },
        { new StringContent("nominal"), "technique" },
    };

    private static StringContent Target() => new("""{"repository":"payments/order-api","base":"main"}""", new MediaTypeHeaderValue("application/json"));

    private static string? Reason(Answer answer) => Proposals.Refusal(JsonDocument.Parse(answer.Body).RootElement);

    private static async Task<Answer> SendAsync(
        FoundryHost host, HttpContent content, string? key, string route = Generation, string person = "karim", CancellationToken? stop = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Post, route);
        request.Content = content;
        request.Headers.Add(TestIdentity.SubjectHeader, person);
        request.Headers.Add(TestIdentity.IssuerHeader, "https://id.acme.example");
        if (key is not null)
        {
            request.Headers.TryAddWithoutValidation(RepeatableCreation.Header, key);
        }

        using var response = await client.SendAsync(request, stop ?? Stop);
        return new Answer(response.StatusCode, response.Headers.Location?.OriginalString, response.Content.Headers.ContentType?.ToString(), await response.Content.ReadAsStringAsync(Stop));
    }

    /// <summary>How many proposals wait for a decision.</summary>
    private static async Task<int> OpenAsync(FoundryHost host)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Get, "/api/proposals/open");
        using var response = await client.SendAsync(request, Stop);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(Stop)).RootElement.GetProperty("openProposals").GetInt32();
    }

    private KeptHost Started(string mode, IPullRequestForgeGateway? forge = null)
    {
        KeptHost host = new(PersonalTokenHost.StorageIn(folder.FullName, mode), forge);
        replicas.Add(host);
        return host;
    }

    private sealed record Answer(HttpStatusCode Status, string? Location, string? Type, string Body);

    /// <summary>A replica that keeps its state where the others do.</summary>
    private sealed class KeptHost(IReadOnlyDictionary<string, string> storage, IPullRequestForgeGateway? forge) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => storage;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("foundry:github:team-bindings", "payments-team=payments/order-api");
            builder.ConfigureTestServices(services => _ = forge is null ? services : services
                .AddHostedService(_ => new Drain((forge as SlowForge)?.Drained ?? Task.CompletedTask))
                .AddSingleton<IAsyncDeliveryChecks, Proposals.PassingFormatChecks>().Replace(ServiceDescriptor.Singleton(forge)));
        }
    }

    /// <summary>Waits, at a stop, for the requests still running: the server does it in production, that of the tests does not.</summary>
    private sealed class Drain(Task ended) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => ended.WaitAsync(cancellationToken);
    }

    /// <summary>A forge that opens a pull request once it is told to, and counts them.</summary>
    private sealed class SlowForge : IPullRequestForgeGateway
    {
        public const string Address = "https://github.com/payments/order-api/pull/7";

        public TaskCompletionSource Asked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Goes { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>What a stop waits for: the end of the requests still running.</summary>
        public Task Drained { get; init; } = Task.CompletedTask;

        public int Opened { get; private set; }

        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) => ValueTask.FromResult<Uri?>(null);

        public async ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Asked.TrySetResult();
            await Goes.Task.WaitAsync(cancellationToken);
            Opened++;
            return new OpenedPullRequest(new Uri(Address), delivery.Branch(), new PullRequestPin("7", new MergeCommit("abc123")));
        }
    }
}
