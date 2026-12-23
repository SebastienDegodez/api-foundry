using System.Net;
using System.Net.Http.Headers;
using Foundry.Infrastructure.Http;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.UnitTest.Http;

/// <summary>A read is asked once more after a passing failure, when the server said to; a write never is.</summary>
public sealed class ReadRetryTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly Uri Address = new("https://forge.example/user");

    private readonly FakeTimeProvider clock = new(Now);
    private readonly Scripted server = new();

    public void Dispose() => server.Dispose();

    [Theory]
    [InlineData(null)]
    [InlineData(408)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task A_read_that_meets_a_passing_failure_is_asked_once_more(int? failure)
    {
        server.Answers(failure, null);
        server.Answers(200, null);

        Assert.Equal(HttpStatusCode.OK, await StatusAfterWaitingAsync(HttpMethod.Get, TimeSpan.FromMilliseconds(300)));
        Assert.Equal(2, server.Asked);
    }

    [Fact]
    public async Task A_second_failure_is_the_answer()
    {
        server.Answers(503, null);
        server.Answers(502, null);

        Assert.Equal(HttpStatusCode.BadGateway, await StatusAfterWaitingAsync(HttpMethod.Get, TimeSpan.FromMilliseconds(300)));
        Assert.Equal(2, server.Asked);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(503)]
    public async Task A_read_waits_what_the_server_asks_never_less(int status)
    {
        server.Answers(status, new RetryConditionHeaderValue(TimeSpan.FromSeconds(1)));
        server.Answers(200, null);
        using var client = Client();

        var asking = client.GetAsync(Address, TestContext.Current.CancellationToken);
        clock.Advance(TimeSpan.FromMilliseconds(999));
        var askedTooSoon = server.Asked;
        clock.Advance(TimeSpan.FromMilliseconds(1));
        using var answer = await asking;

        Assert.Equal((1, 2, HttpStatusCode.OK), (askedTooSoon, server.Asked, answer.StatusCode));
    }

    [Fact]
    public async Task A_server_that_asks_for_no_wait_still_gets_a_short_one()
    {
        server.Answers(503, new RetryConditionHeaderValue(TimeSpan.Zero));
        server.Answers(200, null);
        using var client = Client();

        var asking = client.GetAsync(Address, TestContext.Current.CancellationToken);
        clock.Advance(TimeSpan.FromMilliseconds(99));
        var askedTooSoon = server.Asked;
        clock.Advance(TimeSpan.FromMilliseconds(201));
        using var answer = await asking;

        Assert.Equal((1, 2), (askedTooSoon, server.Asked));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-60)]
    public async Task A_date_to_come_back_at_is_a_wait_until_then(int seconds)
    {
        server.Answers(503, new RetryConditionHeaderValue(Now.AddSeconds(seconds)));
        server.Answers(200, null);

        Assert.Equal(HttpStatusCode.OK, await StatusAfterWaitingAsync(HttpMethod.Get, TimeSpan.FromSeconds(1)));
        Assert.Equal(2, server.Asked);
    }

    // A longer wait is not for a person to sit through, and coming back sooner would break what the server asked.
    [Theory]
    [InlineData(429, 2)]
    [InlineData(503, 60)]
    [InlineData(429, null)]
    public async Task An_answer_that_asks_for_a_long_wait_or_a_quota_that_names_none_is_given_as_it_is(int status, int? seconds)
    {
        server.Answers(status, seconds is { } wait ? new RetryConditionHeaderValue(TimeSpan.FromSeconds(wait)) : null);

        Assert.Equal((HttpStatusCode)status, await StatusAfterWaitingAsync(HttpMethod.Get, TimeSpan.Zero));
        Assert.Equal(1, server.Asked);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(302)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task An_answer_that_decides_is_asked_once(int status)
    {
        server.Answers(status, null);

        Assert.Equal((HttpStatusCode)status, await StatusAfterWaitingAsync(HttpMethod.Get, TimeSpan.Zero));
        Assert.Equal(1, server.Asked);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task A_write_is_sent_once_whatever_happens(string method)
    {
        server.Answers(503, new RetryConditionHeaderValue(TimeSpan.Zero));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, await StatusAfterWaitingAsync(new HttpMethod(method), TimeSpan.Zero));
        Assert.Equal(1, server.Asked);
    }

    [Fact]
    public async Task The_callers_token_ends_the_wait()
    {
        server.Answers(503, new RetryConditionHeaderValue(TimeSpan.FromSeconds(1)));
        using var client = Client();
        using var caller = new CancellationTokenSource();

        var asking = client.GetAsync(Address, caller.Token);
        await caller.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => asking);
        Assert.Equal(1, server.Asked);
    }

    private async Task<HttpStatusCode> StatusAfterWaitingAsync(HttpMethod method, TimeSpan wait)
    {
        using var client = Client();
        using var request = new HttpRequestMessage(method, Address);
        var asking = client.SendAsync(request, TestContext.Current.CancellationToken);
        clock.Advance(wait);
        using var answer = await asking;
        return answer.StatusCode;
    }

    private HttpClient Client() => new(new ReadRetry(server, clock), disposeHandler: false);

    /// <summary>A server that gives these answers in turn, at once; no status, a connection that fails.</summary>
    private sealed class Scripted : HttpMessageHandler
    {
        private readonly Queue<(int? Status, RetryConditionHeaderValue? RetryAfter)> answers = new();

        public int Asked { get; private set; }

        public void Answers(int? status, RetryConditionHeaderValue? retryAfter) => answers.Enqueue((status, retryAfter));

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked++;
            var (status, retryAfter) = answers.Dequeue();
            if (status is not { } known)
            {
                return Task.FromException<HttpResponseMessage>(new HttpRequestException("connection reset"));
            }

            var answer = new HttpResponseMessage((HttpStatusCode)known);
            answer.Headers.RetryAfter = retryAfter;
            return Task.FromResult(answer);
        }
    }
}
