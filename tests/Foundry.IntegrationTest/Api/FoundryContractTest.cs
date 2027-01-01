using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The contract of the HTTP API says what the host does (#1049): the ways into each route, and the refusals met by a caller who is not signed in,
/// has no right, does not choose among their team spaces, names nothing that exists or sends what cannot be read. Each of these answers is held
/// against the contract as any other of this host (<see cref="ContractWitness"/>).
/// </summary>
public sealed partial class FoundryContractTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const int LeastServed = 220;
    private static readonly FoundryContract Contract = FoundryContract.Read();

    /// <summary>What the server answers when it gives up reading a body.</summary>
    private static readonly string[] Abandoned = ["408", "413"];

    /// <summary>What an operation answers when it does not read what it is sent.</summary>
    private static readonly HttpStatusCode[] Unread = [HttpStatusCode.BadRequest, HttpStatusCode.RequestEntityTooLarge, HttpStatusCode.UnsupportedMediaType, HttpStatusCode.UnprocessableEntity];

    [Fact]
    public void Each_operation_declares_the_ways_in_the_host_opens()
    {
        var untold = Served().Where(one => !IsTold(one));

        AssertNone(untold.Select(one => $"{one.Method} {one.Path}: {string.Join(", ", WaysInto(one))}"));
    }

    [Fact]
    public async Task Each_operation_that_asks_the_team_space_names_its_header()
    {
        var untold = await EachAnswerAsync((one, answer) =>
            Text(answer).Contains(TeamSpaceNotChosenException.Reason, StringComparison.Ordinal) && !Contract.TakesTheHeader(one.Method, one.Path, CallerTeamSpace.Header));

        AssertNone(untold);
    }

    [Fact]
    public async Task No_operation_that_reads_any_type_of_content_declares_to_refuse_one()
    {
        var refusing = await EachAnswerAsync((_, answer) => answer.StatusCode == HttpStatusCode.UnsupportedMediaType);
        var declared = Served().Where(one => Contract.AnswerOf(one.Method, one.Path, "415") is not null).Select(one => $"{one.Method} {one.Path}: 415");

        AssertNone(declared.Except(refusing));
    }

    [Fact]
    public async Task Each_operation_that_refuses_what_it_is_sent_says_why()
    {
        var silent = await EachAnswerAsync((_, answer) => Unread.Contains(answer.StatusCode) && answer.Content.Headers.ContentType?.MediaType != "application/problem+json");

        AssertNone(silent);
    }

    [Fact]
    public void Each_operation_that_reads_a_body_tells_that_it_may_come_too_long_or_too_slowly()
    {
        var silent = Served().Where(one => Contract.TakesABody(one.Method, one.Path))
            .SelectMany(one => Abandoned.Where(status => Contract.AnswerOf(one.Method, one.Path, status) is null).Select(status => $"{one.Method} {one.Path}: {status}"));

        AssertNone(silent);
    }

    [Fact]
    public void The_operations_that_create_are_those_that_take_an_idempotency_key_and_tell_its_refusals()
    {
        var untold = Served().Where(one =>
        {
            var takesAKey = one.Route.Metadata.GetMetadata<RepeatableCreation>() is not null;
            return takesAKey != Contract.TakesTheHeader(one.Method, one.Path, RepeatableCreation.Header)
                || takesAKey != (Contract.AnswerOf(one.Method, one.Path, "201") is not null)
                || (takesAKey && (Contract.AnswerOf(one.Method, one.Path, "409") is null || Contract.AnswerOf(one.Method, one.Path, "422") is null));
        });

        AssertNone(untold.Select(one => $"{one.Method} {one.Path}"));
    }

    private const string Payments = "openapi: 3.0.3\ninfo: {title: payments, version: '1.0'}\npaths:\n  /payments:\n    get:\n      responses:\n        '200':\n          description: ok\n"
        + "          content: {application/json: {schema: {type: object, required: [name], properties: {name: {type: string}, amount: {type: integer}}}}}\n";

    private const string Events = "asyncapi: 2.6.0\ninfo: {title: payments-events, version: 1.0.0}\nchannels:\n  payments/created:\n"
        + "    subscribe: {message: {name: Created, payload: {type: object, required: [amount], properties: {amount: {type: integer}}}}}\n";

    public static TheoryData<string, string, string, string> Contracts() => new()
    {
        { "cut.yaml", "openapi: [", "nominal", "payments-team" },
        { "empty.yaml", "", "nominal", "payments-team" },
        { "no-operation.yaml", "openapi: 3.0.3\ninfo: {title: one, version: '1'}\npaths: {}\n", "nominal", "payments-team" },
        { "elsewhere.yaml", "openapi: 3.0.3\ninfo: {title: one, version: '1'}\npaths:\n  /one: {$ref: 'other.yaml'}\n", "nominal", "payments-team" },
        { "events.yaml", "asyncapi: 2.6.0\ninfo: {title: one, version: '1'}\nchannels: {}\n", "nominal", "payments-team" },
        { "one.graphql", "type Query { one: Boolean }", "nominal", "payments-team" },
        { "one.proto", "syntax = \"proto3\"; package one;", "nominal", "payments-team" },
        { "one.har", """{"log":{"entries":[]}}""", "nominal", "payments-team" },
        { "events.yaml", Events, "declared-error", "payments-team" },
        { "payments.graphql", "# microcksId: payments : 1.0\ntype Query { one: Boolean }" + new string(' ', 3_200_000), "nominal", "payments-team" },
        { "payments.graphql", "# microcksId: payments : 1.0\ntype Query { one: Boolean }", "state-transitions", "payments-team" },
        { "payments.yaml", Payments, "nominal", "payments-team" },
        { "payments.yaml", Payments, "nominal", "checkout-team" },
        { "payments.yaml", Payments, "nominal", "seedless-team" },
        { "payments.yaml", Payments, "nominal", "odd-mode-team" },
        { "payments.yaml", Payments, "nominal", "odd-dictionary-team" },
        { "payments.yaml", Payments, "nominal", "odd-rules-team" },
        { "payments.yaml", Payments, "nominal", "confidence-invalid-team" },
    };

    // The witness of the contract throws at a refusal the operation does not tell.
    [Theory]
    [MemberData(nameof(Contracts))]
    public async Task Each_operation_that_takes_a_contract_tells_why_it_refuses_this_one(string file, string text, string technique, string team)
    {
        using var client = host.CreateClient();
        List<string> untold = [];
        foreach (var (one, form) in Served().Where(TakesAContract).SelectMany(one => Forms(one, technique).Select(form => (one, form))))
        {
            form.Add(new StringContent(text), "contract", file);
            using var call = new HttpRequestMessage(new HttpMethod(one.Method), Parameter().Replace(one.Path, "one")) { Content = form };
            call.Headers.Add(TestIdentity.Header, team);
            call.Headers.Add(TestIdentity.SubjectHeader, Guid.NewGuid().ToString());
            try
            {
                using var answer = await client.SendAsync(call, TestContext.Current.CancellationToken);
            }
            catch (ContractDifferenceException difference)
            {
                untold.Add(difference.Message);
            }
        }

        AssertNone(untold);
    }

    private static bool TakesAContract(ServedOperation one) => Contract.ReceivedBy(one.Method, one.Path).Any(input => input.Place == "form contract");

    /// <summary>A form that gives the contract alone, then one that fills each other field: some contracts are refused after those.</summary>
    private static IEnumerable<MultipartFormDataContent> Forms(ServedOperation one, string technique)
    {
        yield return [];
        var filled = new MultipartFormDataContent();
        foreach (var other in Contract.ReceivedBy(one.Method, one.Path).Where(input => input.Place.StartsWith("form ", StringComparison.Ordinal) && input.Place != "form contract"))
        {
            filled.Add(new StringContent(other.Place == "form technique[]" || other.Place == "form technique" ? technique : "one"), other.Place["form ".Length..].TrimEnd('[', ']'));
        }

        yield return filled;
    }

    /// <summary>Fails with every operation left, each on its line.</summary>
    private static void AssertNone(IEnumerable<string> left)
    {
        var found = string.Join('\n', left);
        Assert.True(found.Length == 0, found);
    }

    /// <summary>A route open to anyone may answer more to a caller signed in: the contract then names those ways in too.</summary>
    private static bool IsTold(ServedOperation one) =>
        Contract.AccessOf(one.Method, one.Path) is { } told
        && (told.SequenceEqual(WaysInto(one)) || (told[0] == FoundryContract.NoSignIn && WaysInto(one)[0] == FoundryContract.NoSignIn));

    /// <summary>The ways into the route, as the host is composed.</summary>
    private static string[] WaysInto(ServedOperation one)
    {
        if (one.Route.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            return [FoundryContract.NoSignIn];
        }

        string[] people = ["identityToken", "browserSession"];
        string[] token = PersonalTokenRoutes.NeededBy(one.Method, one.Route) is null ? [] : ["personalToken"];
        string[] pipeline = one.Route.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(asked => asked.Policy == SdkPipelines.Policy) ? ["pipelineToken"] : [];
        return [.. people, .. token, .. pipeline];
    }

    /// <summary>The operations and statuses of the answers so found, each once.</summary>
    private async Task<IReadOnlyList<string>> EachAnswerAsync(Func<ServedOperation, HttpResponseMessage, bool> found)
    {
        using var client = host.CreateClient();
        var kept = new List<string>();
        foreach (var (one, call) in Served().SelectMany(one => Calls(one).Select(call => (one, call))))
        {
            using var answer = await client.SendAsync(call, TestContext.Current.CancellationToken);
            await answer.Content.LoadIntoBufferAsync(TestContext.Current.CancellationToken);
            kept.AddRange(found(one, answer) ? [$"{one.Method} {one.Path}: {(int)answer.StatusCode}"] : []);
        }

        return [.. kept.Distinct()];
    }

    private static string Text(HttpResponseMessage answer)
    {
        using var reader = new StreamReader(answer.Content.ReadAsStream());
        return reader.ReadToEnd();
    }

    /// <summary>A caller not signed in, one without right, one of two team spaces, then an administrator who sends nothing, an empty body, a body cut short, an empty form, a text and a form cut short.</summary>
    private static IEnumerable<HttpRequestMessage> Calls(ServedOperation one)
    {
        yield return Call(one, null, null);
        yield return Call(one, "checkout-team", Json("{}"));
        yield return Call(one, "checkout-team,payment-team", Json("{}"));
        yield return Call(one, "checkout-team,foundry-admins", null);
        yield return Call(one, "checkout-team,foundry-admins", Json("{}"));
        yield return Call(one, "checkout-team,foundry-admins", Json("{"));
        yield return Call(one, "checkout-team,foundry-admins", new MultipartFormDataContent { { new StringContent("nothing asked"), "note" } });
        yield return Call(one, "checkout-team,foundry-admins", new StringContent("nothing asked", Encoding.UTF8, "text/plain"));
        yield return Call(one, "checkout-team,foundry-admins", new StringContent("no boundary", new MediaTypeHeaderValue("multipart/form-data")));
    }

    private static HttpRequestMessage Call(ServedOperation one, string? groups, HttpContent? body)
    {
        var call = new HttpRequestMessage(new HttpMethod(one.Method), Parameter().Replace(one.Path, "one")) { Content = Contract.TakesABody(one.Method, one.Path) || Contract.AnswerOf(one.Method, one.Path, "415") is not null ? body : null };
        if (groups is not null)
        {
            call.Headers.Add(TestIdentity.Header, groups);
            // A person for each call: one alone would ask more changes than a minute takes.
            call.Headers.Add(TestIdentity.SubjectHeader, Guid.NewGuid().ToString());
        }

        return call;
    }

    private static StringContent Json(string text) => new(text, Encoding.UTF8, new MediaTypeHeaderValue("application/json"));

    private IReadOnlyList<ServedOperation> Served()
    {
        ServedOperation[] served =
        [
            .. from route in host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
               from method in route.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []
               select new ServedOperation(method, route),
        ];
        Assert.InRange(served.Length, LeastServed, int.MaxValue);
        return served;
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex Parameter();

    private sealed record ServedOperation(string Method, RouteEndpoint Route)
    {
        internal string Path => "/" + Route.RoutePattern.RawText!.Trim('/');
    }
}
