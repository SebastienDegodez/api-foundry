using System.Net;
using System.Text.Json;
using Foundry.Api.Security;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Security;
using Foundry.IntegrationTest.Cli;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The personal tokens through the HTTP API and the command line (A6.1, A6.3), on two replicas that share their state, in files and in
/// SQLite: the token is given once and kept nowhere, in no answer nor in any log; each call is bounded by what its person may do now,
/// and every route the command line does not call is closed to it.
/// </summary>
public sealed class PersonalTokensApiTest : IDisposable
{
    private const string Route = PersonalTokenHost.Route;
    private const string Catalogue = "/api/portal/catalogue?scope=mine";
    private static readonly TimeSpan WriteWait = TimeSpan.FromSeconds(10);

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-personal-tokens-api-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly List<PersonalTokenHost> replicas = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        replicas.ForEach(replica => replica.Dispose());
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_token_is_given_once_opens_every_replica_and_is_kept_nowhere(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));

        var (created, answer, cache) = await first.AsKarimAsync(HttpMethod.Post, Route, new { name = " poste de Karim ", space = "checkout", permission = "reading", days = 30 });
        var token = answer.GetProperty("token").GetString()!;
        var (listed, list, listCache) = await second.AsKarimAsync(HttpMethod.Get, Route);
        var (read, catalogue, _) = await second.WithAsync(token, HttpMethod.Get, Catalogue);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.OK, HttpStatusCode.OK), (created, listed, read));
        Assert.Equal(("no-store", "no-store"), (cache, listCache));
        Assert.Matches("^foundry_pat_[0-9a-f]{64}$", token);
        var one = Assert.Single(list.GetProperty("tokens").EnumerateArray());
        Assert.Equal(["id", "name", "space", "permission", "expiresOn", "expired", "asleep", "lastUsedAt", "lastUseUnknown", "revoked"], one.EnumerateObject().Select(field => field.Name));
        Assert.Equal(("poste de Karim", "checkout", "reading", "2027-02-11", false),
            (Text(one, "name"), Text(one, "space"), Text(one, "permission"), Text(one, "expiresOn"), one.GetProperty("expired").GetBoolean()));
        Assert.Equal(clock.GetUtcNow(), list.GetProperty("groupsReadAt").GetDateTimeOffset());
        Assert.Equal(["cart-api"], Names(catalogue));
        AssertKeptNowhere(token);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_role_withdrawn_a_group_left_or_the_last_day_over_closes_the_token_at_the_next_call_on_every_replica(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        var (byName, byGroup) = (await first.CreateAsync("reading"), await first.CreateAsync("reading", "paie", "paiements"));

        await second.GiveAsync(null);
        var (withdrawn, withdrawal, _) = await first.WithAsync(byName, HttpMethod.Get, Catalogue);
        await second.GiveAsync(SpaceRole.Reader);
        var (again, _, _) = await first.WithAsync(byName, HttpMethod.Get, Catalogue);
        clock.Advance(TimeSpan.FromHours(1));
        await second.AsKarimAsync(HttpMethod.Get, "/api/my-team-spaces", groups: "none");
        var (left, leaving, _) = await first.WithAsync(byGroup, HttpMethod.Get, Catalogue);
        clock.SetUtcNow(new DateTimeOffset(2027, 2, 11, 23, 59, 59, TimeSpan.Zero));
        var (lastDay, _, _) = await first.WithAsync(byName, HttpMethod.Get, Catalogue);
        clock.Advance(TimeSpan.FromSeconds(1));
        var (over, expiry, _) = await first.WithAsync(byName, HttpMethod.Get, Catalogue);

        Assert.Equal((HttpStatusCode.Unauthorized, "PersonalTokenRefused"), (withdrawn, Proposals.Refusal(withdrawal)));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (again, lastDay));
        Assert.Equal((HttpStatusCode.Unauthorized, "PersonalTokenRefused"), (left, Proposals.Refusal(leaving)));
        Assert.Equal((HttpStatusCode.Unauthorized, "PersonalTokenExpired"), (over, Proposals.Refusal(expiry)));
        Assert.StartsWith("Jeton expiré", Text(expiry, "detail"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("foundry_pat_0000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("foundry_pat_")]
    [InlineData("FOUNDRY_PAT_x")]
    public async Task A_token_nobody_created_has_one_answer_whatever_it_is_and_never_reads_as_someone_else(string token)
    {
        var host = await StartedAsync("file");
        await host.CreateAsync("reading");

        var (status, refusal, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue, null, (TestIdentity.Header, "foundry-admins,checkout"));
        var (labels, _, _) = await host.WithAsync(token, HttpMethod.Get, "/api/messages");

        Assert.Equal((HttpStatusCode.Unauthorized, "PersonalTokenRefused"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(HttpStatusCode.OK, labels);
        Assert.DoesNotContain(host.Logged, line => token.Length > 20 && line.Contains(token[12..], StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("Origin", "https://foundry.acme.example")]
    [InlineData("Sec-Fetch-Site", "same-origin")]
    public async Task A_token_a_browser_sends_is_refused(string header, string value)
    {
        var host = await StartedAsync("file");

        var (status, refusal, _) = await host.WithAsync(await host.CreateAsync("proposal"), HttpMethod.Get, Catalogue, null, (header, value));

        Assert.Equal((HttpStatusCode.Unauthorized, "PersonalTokenRefused"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_personal_token_asked_of_a_request_that_shows_none_is_refused_all_the_same()
    {
        var host = await StartedAsync("file");
        await using var scope = host.Services.CreateAsyncScope();
        DefaultHttpContext request = new() { RequestServices = scope.ServiceProvider };

        await request.ChallengeAsync(UserAuthorizationModule.PersonalTokens);

        Assert.Equal(StatusCodes.Status401Unauthorized, request.Response.StatusCode);
    }

    [Fact]
    public async Task Every_route_the_table_does_not_open_is_closed_to_the_strongest_token_of_an_administrator()
    {
        var host = await StartedAsync("file");
        await host.GiveAsync(SpaceRole.Administrator);
        await host.AsKarimAsync(HttpMethod.Patch, "/api/admin/personal-token-policy", new { strongestPermission = "administration" }, "foundry-admins");
        var (_, created, _) = await host.AsKarimAsync(HttpMethod.Post, Route, new { name = "tout", space = "checkout", permission = "administration", days = 30 }, "foundry-admins");
        var token = Text(created, "token");
        var served = host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(route => route.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .SelectMany(route => (route.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []).Select(method => (Method: method, Route: route))).ToList();

        var opened = served.Where(one => PersonalTokenRoutes.NeededBy(one.Method, one.Route) is not null).Select(one => $"{one.Method} /{one.Route.RoutePattern.RawText!.Trim('/')}");
        Assert.Equal(PersonalTokenRoutes.All.Order(StringComparer.Ordinal), opened.Order(StringComparer.Ordinal));
        // A route open to an agent that nobody serves any more would read as a right it has.
        Assert.Empty(PersonalTokenRoutes.AllOfAgents.Except(host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(route => (route.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []).Select(method => $"{method} /{route.RoutePattern.RawText!.Trim('/')}"))));
        var closed = served.Where(one => PersonalTokenRoutes.NeededBy(one.Method, one.Route) is null).ToList();
        Assert.True(closed.Count > 60, $"{closed.Count} routes closed");
        Assert.Equal(["DELETE", "GET", "PUT"], closed.Where(one => one.Route.RoutePattern.RawText!.Trim('/') == "api/admin/api-assignments").Select(one => one.Method).Order(StringComparer.Ordinal));
        foreach (var (method, route) in closed)
        {
            var path = "/" + System.Text.RegularExpressions.Regex.Replace(route.RoutePattern.RawText!.Trim('/'), @"\{[^}]+\}", "one");
            var (status, refusal, _) = await host.WithAsync(token, new HttpMethod(method), path, method == "GET" ? null : new { });
            Assert.True(status is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized, $"{method} {path}: {status}");
            Assert.True(status == HttpStatusCode.Unauthorized || Proposals.Refusal(refusal) is "PersonalTokenNotAccepted", $"{method} {path}: {refusal}");
        }
    }

    // #1108: the administration of one space by a token, on the replica that did not take the decisions.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_token_administers_its_space_alone_once_the_instance_allows_it_and_while_its_person_does(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        await first.HoldCatalogueAsync();
        await first.GiveAsync(SpaceRole.Administrator);
        await first.GiveAsync(SpaceRole.Administrator, "paiements");
        object asked = new { name = "script", space = "checkout", permission = "administration", days = 7 };
        var (undecided, notAllowed, _) = await first.AsKarimAsync(HttpMethod.Post, Route, asked);
        await first.AsKarimAsync(HttpMethod.Patch, "/api/admin/personal-token-policy", new { strongestPermission = "administration" }, "foundry-admins");
        var (_, created, _) = await first.AsKarimAsync(HttpMethod.Post, Route, asked);
        var token = Text(created, "token");

        object lina = new { kind = "person", name = "lina@acme.example", role = "reader" };
        var (given, roles, _) = await second.WithAsync(token, HttpMethod.Put, "/api/admin/team-spaces/checkout/roles", lina);
        object right = new { kind = "person", name = "lina@acme.example", api = "cart-api", right = "modify" };
        var (allowed, rights, _) = await second.WithAsync(token, HttpMethod.Put, "/api/admin/team-spaces/checkout/api-rights", right);
        string[] read = ["/api/admin/team-spaces/checkout/roles", "/api/admin/team-spaces/checkout/api-rights", "/api/admin/team-spaces/checkout/api-rights/explained?api=cart-api",
            "/api/portal/apis/cart-api/visibility", "/api/portal/apis/cart-api/calendar"];
        foreach (var route in read)
        {
            var (status, _, _) = await second.WithAsync(token, HttpMethod.Get, route);
            Assert.True(status == HttpStatusCode.OK, $"{route}: {status}");
        }

        // The route is open to the token: it is the version, replaced by no other one, that has no end of service to announce.
        var (ended, notReplaced, _) = await second.WithAsync(token, HttpMethod.Post, "/api/portal/apis/cart-api/calendar/service-end", new { version = "1.0.0", servedUntil = "2027-12-31" });
        var (elsewhere, notMember, _) = await second.WithAsync(token, HttpMethod.Put, "/api/admin/team-spaces/paiements/roles", lina);
        await first.GiveAsync(SpaceRole.Contributor);
        var (lost, noLonger, _) = await second.WithAsync(token, HttpMethod.Delete, "/api/admin/team-spaces/checkout/roles?kind=person&name=lina@acme.example");
        var (again, notTheirs, _) = await second.AsKarimAsync(HttpMethod.Post, Route, asked);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TokenPermissionNotAllowed"), (undecided, Proposals.Refusal(notAllowed)));
        Assert.Equal((HttpStatusCode.OK, true), (given, roles.GetRawText().Contains("lina@acme.example", StringComparison.Ordinal)));
        Assert.Equal((HttpStatusCode.OK, true), (allowed, rights.GetRawText().Contains("lina@acme.example", StringComparison.Ordinal)));
        Assert.Equal((HttpStatusCode.NotFound, "ServiceEndVersionUnknown"), (ended, Proposals.Refusal(notReplaced)));
        Assert.Equal((HttpStatusCode.Forbidden, "NotATeamSpaceMember"), (elsewhere, Proposals.Refusal(notMember)));
        Assert.Equal((HttpStatusCode.Forbidden, "MembersManagementMissing"), (lost, Proposals.Refusal(noLonger)));
        Assert.Equal((HttpStatusCode.Forbidden, "SpaceAdministrationMissing"), (again, Proposals.Refusal(notTheirs)));
    }

    [Theory]
    [InlineData("PUT", "/api/admin/team-spaces/checkout/roles", "proposal", "TokenMayNotAdminister", "Ce jeton ne permet pas d'administrer l'espace")]
    [InlineData("GET", "/api/admin/personal-tokens", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("POST", "/api/proposals/p-1/pull-request", "reading", "TokenMayNotPropose", "Ce jeton ne permet pas de proposer")]
    [InlineData("POST", "/api/proposals/p-1/pull-request", "generation", "TokenMayNotPropose", "Ce jeton ne permet pas de proposer")]
    [InlineData("POST", "/api/proposals/p-1/approval", "generation", "TokenMayNotPropose", "Ce jeton ne permet pas de proposer")]
    [InlineData("POST", "/api/audits/correction/pull-request?contract=git:a", "generation", "TokenMayNotPropose", "Ce jeton ne permet pas de proposer")]
    [InlineData("POST", "/api/proposals", "reading", "TokenMayNotGenerate", "Ce jeton ne permet pas de générer des exemples")]
    [InlineData("POST", "/api/my-tokens", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("GET", "/api/admin/team-spaces", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("POST", "/api/my-join-requests", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("POST", "/api/admin/join-requests/one/acceptance", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("POST", "/api/my-api-claims", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("POST", "/api/admin/api-claims/one/validation", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("POST", "/api/api-claims/one/validation", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("GET", "/api/api-claims", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("GET", "/api/portal/apis/orders-events/channels?operation=SUBSCRIBE%20orders%2Fcreated", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("GET", "/api/portal/apis/films-graph/graphql", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("GET", "/api/portal/apis/films-graph/graphql/operation?operation=QUERY%20film", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("GET", "/api/portal/apis/acme.payments.v1.RefundService/grpc", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    [InlineData("GET", "/api/portal/apis/acme.payments.v1.RefundService/grpc/method?method=CreateRefund", "proposal", "PersonalTokenNotAccepted", "Un jeton personnel n'ouvre pas ceci : faites-le sur la page web de Foundry")]
    public async Task What_the_permission_does_not_give_is_refused_before_anything_else(string method, string route, string permission, string reason, string detail)
    {
        var host = await StartedAsync("file");

        var (status, refusal, _) = await host.WithAsync(await host.CreateAsync(permission), new HttpMethod(method), route);

        Assert.Equal((HttpStatusCode.Forbidden, reason, detail), (status, Proposals.Refusal(refusal), Text(refusal, "detail")));
        Assert.Equal(0, host.Forge.Opened);
    }

    // #1207: closing a pull request asks what opening it did.
    [Theory]
    [InlineData("/api/proposals/p-1/pull-request")]
    [InlineData("/api/audits/correction/pull-request")]
    public async Task A_token_that_proposes_closes_a_pull_request_and_one_that_only_generates_does_not(string asked)
    {
        var host = await StartedAsync("file");

        var (proposes, unknown, _) = await host.WithAsync(await host.CreateAsync("proposal"), HttpMethod.Delete, $"{asked}/never-opened");
        var (generates, refusal, _) = await host.WithAsync(await host.CreateAsync("generation"), HttpMethod.Delete, $"{asked}/never-opened");

        Assert.Equal((HttpStatusCode.NotFound, "PullRequestNotFound"), (proposes, Proposals.Refusal(unknown)));
        Assert.Equal((HttpStatusCode.Forbidden, "TokenMayNotPropose"), (generates, Proposals.Refusal(refusal)));
    }

    // #1207: taking back a proposal is deciding on it, whoever asked for it.
    [Theory]
    [InlineData("/api/proposals")]
    [InlineData("/api/proposals/scenarios")]
    [InlineData("/api/proposals/repository")]
    [InlineData("/api/proposals/microcks")]
    [InlineData("/api/workflows/arazzo-examples")]
    [InlineData("/api/traffic/candidates")]
    public async Task A_token_that_proposes_takes_a_proposal_back_and_one_that_only_generates_does_not(string asked)
    {
        var host = await StartedAsync("file");

        var (proposes, unknown, _) = await host.WithAsync(await host.CreateAsync("proposal"), HttpMethod.Delete, $"{asked}/p-1");
        var (generates, refusal, _) = await host.WithAsync(await host.CreateAsync("generation"), HttpMethod.Delete, $"{asked}/p-1");

        // The token opens the route: what is refused is a proposal nobody asked for.
        Assert.Equal((HttpStatusCode.NotFound, "ProposalNotFound"), (proposes, Proposals.Refusal(unknown)));
        Assert.Equal((HttpStatusCode.Forbidden, "TokenMayNotPropose"), (generates, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task The_other_team_spaces_of_the_person_are_closed_even_when_the_call_names_them()
    {
        var host = await StartedAsync("file");

        var (status, refusal, _) = await host.WithAsync(await host.CreateAsync("proposal"), HttpMethod.Get, "/api/traffic/divergences", null, (CallerTeamSpace.Header, "paiements"));

        Assert.Equal((HttpStatusCode.Forbidden, "NotATeamSpaceMember"), (status, Proposals.Refusal(refusal)));
    }

    // Karim belongs to paiements by his group: signed in to the page he reads its private API, his token for checkout never does.
    [Fact]
    public async Task A_private_API_of_another_team_space_is_hidden_from_a_token_even_when_its_person_reads_it()
    {
        var host = await StartedAsync("file");
        await host.HidePaymentsAsync();
        var token = await host.CreateAsync("proposal");

        var (_, page, _) = await host.AsKarimAsync(HttpMethod.Get, "/api/portal/catalogue?scope=all");
        var (_, catalogue, _) = await host.WithAsync(token, HttpMethod.Get, "/api/portal/catalogue?scope=all");
        var (operations, _, _) = await host.WithAsync(token, HttpMethod.Get, "/api/portal/apis/payments-api/operations");

        Assert.Equal(("cart-api,payments-api", "cart-api", HttpStatusCode.NotFound), (string.Join(',', Names(page)), string.Join(',', Names(catalogue)), operations));
    }

    // A4.1: an assignment comes before the repository of the API, for a token as for its person.
    [Fact]
    public async Task An_API_assigned_to_the_space_of_the_token_is_its_own_and_no_longer_once_assigned_elsewhere()
    {
        var host = await StartedAsync("file");
        var token = await host.CreateAsync("reading");
        await host.GiveAsync(SpaceRole.Contributor, "paiements");
        foreach (var (api, space) in new[] { ("payments-api", "checkout"), ("cart-api", "paiements") })
        {
            var (assigned, _, _) = await host.AsKarimAsync(HttpMethod.Put, "/api/admin/api-assignments", new { api, space }, "foundry-admins");
            Assert.Equal(HttpStatusCode.OK, assigned);
        }

        var (_, mine, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);

        Assert.Equal(["payments-api"], Names(mine));
    }

    [Theory]
    [InlineData("en", "Token expired", "This token does not allow proposing")]
    [InlineData("fr", "Jeton expiré", "Ce jeton ne permet pas de proposer")]
    public async Task The_command_line_reads_with_the_token_and_says_why_it_is_refused(string language, string expired, string noProposal)
    {
        var host = await StartedAsync("file", served: true);
        var variables = new Dictionary<string, string>
        {
            ["FOUNDRY_URL"] = host.ClientOptions.BaseAddress.ToString(),
            ["FOUNDRY_TOKEN"] = await host.CreateAsync("reading"),
            ["LANG"] = language + ".UTF-8",
        };

        var apis = await CliRun.In(variables, "apis", "--mine");
        var pullRequest = await CliRun.In(variables, "pr", "--proposal", "p-1", "--repository", "acme/checkout");
        clock.SetUtcNow(new DateTimeOffset(2027, 2, 12, 0, 0, 0, TimeSpan.Zero));
        var late = await CliRun.In(variables, "apis", "--mine");

        Assert.Equal((0, string.Empty), (apis.ExitCode, apis.Errors));
        Assert.Contains("cart-api", apis.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("payments-api", apis.Output, StringComparison.Ordinal);
        Assert.NotEqual(0, pullRequest.ExitCode);
        Assert.Contains(noProposal, pullRequest.Errors, StringComparison.Ordinal);
        Assert.NotEqual(0, late.ExitCode);
        Assert.Contains(expired, late.Errors, StringComparison.Ordinal);
        Assert.Equal(0, host.Forge.Opened);
        Assert.All([apis, pullRequest, late], run => Assert.DoesNotContain(variables["FOUNDRY_TOKEN"], run.Described, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("personal-tokens.jsonl", false)]
    [InlineData("personal-token-people", true)]
    public async Task A_storage_nobody_can_read_opens_nothing_and_says_so_until_a_new_reading_of_the_person_replaces_theirs(string damaged, bool repaired)
    {
        var host = await StartedAsync("file");
        var token = await host.CreateAsync("reading");
        var path = Path.Combine(folder.FullName, "decisions", ".access", damaged);
        await File.WriteAllTextAsync(Directory.Exists(path) ? Assert.Single(Directory.GetFiles(path)) : path, "{ torn }\n", TestContext.Current.CancellationToken);

        var (status, refusal, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);
        var (labels, _, _) = await host.WithAsync(token, HttpMethod.Get, "/api/messages");
        var (page, _, _) = await host.AsKarimAsync(HttpMethod.Get, Catalogue);
        var (list, _, _) = await host.AsKarimAsync(HttpMethod.Get, Route);
        clock.Advance(TimeSpan.FromHours(1));
        await host.AsKarimAsync(HttpMethod.Get, Catalogue);
        var (after, _, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "PersonalTokensUnreadable"), (status, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (labels, page));
        var expected = repaired ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable;
        Assert.Equal((expected, expected), (list, after));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Tokens_nobody_can_read_take_no_new_one_and_nothing_is_written(string mode)
    {
        var host = await StartedAsync(mode);
        await host.CreateAsync("reading");
        await DamageTokensAsync(mode);
        var kept = await KeptAsync(mode);
        clock.Advance(TimeSpan.FromHours(1));

        var (status, refusal, _) = await host.AsKarimAsync(HttpMethod.Post, Route, new { name = "intégration", space = "checkout", permission = "reading", days = 30 });

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "PersonalTokensUnreadable"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(kept, await KeptAsync(mode));
    }

    // What was just read of Karim cannot be kept: his page answers all the same, and the log says it.
    [Fact]
    public async Task A_reading_that_cannot_be_kept_stops_no_page()
    {
        var host = await StartedAsync("sqlite");
        await host.CreateAsync("reading");
        await SqlAsync("DROP TABLE personal_token_people");
        clock.Advance(TimeSpan.FromHours(1));

        var (page, _, _) = await host.AsKarimAsync(HttpMethod.Get, Catalogue);

        Assert.Equal(HttpStatusCode.OK, page);
        Assert.Contains(host.Logged, line => line.Contains("could not be kept for their personal tokens", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("9223372036854775807")]
    [InlineData("yesterday")]
    public async Task An_identity_that_does_not_say_when_it_was_issued_creates_no_token(string issued)
    {
        var host = await StartedAsync("file");

        var (status, refusal, _) = await host.AsKarimAsync(
            HttpMethod.Post, Route, new { name = "poste", space = "checkout", permission = "reading", days = 30 }, headers: (TestIdentity.IssuedAtHeader, issued));

        Assert.Equal((HttpStatusCode.Forbidden, "WebSignInRequired"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("""{"name":"poste","space":"checkout","permission":"reading"}""", HttpStatusCode.UnprocessableEntity, "TokenDurationRefused")]
    [InlineData("""{"name":"poste","space":"checkout","permission":"reading","days":0}""", HttpStatusCode.UnprocessableEntity, "TokenDurationRefused")]
    [InlineData("""{"name":"poste","space":"checkout","permission":"reading","days":91}""", HttpStatusCode.UnprocessableEntity, "TokenDurationRefused")]
    [InlineData("""{"name":" ","space":"checkout","permission":"reading","days":30}""", HttpStatusCode.UnprocessableEntity, "TokenNameUnreadable")]
    [InlineData("""{"name":"poste","space":"checkout","permission":"everything","days":30}""", HttpStatusCode.UnprocessableEntity, "TokenPermissionUnreadable")]
    [InlineData("""{"name":"poste","space":"livraison","permission":"reading","days":30}""", HttpStatusCode.Forbidden, "NotATeamSpaceMember")]
    [InlineData("""{"name":"poste","permission":"reading","days":30}""", HttpStatusCode.Forbidden, "NotATeamSpaceMember")]
    public async Task What_makes_no_token_is_refused_and_keeps_nothing(string body, HttpStatusCode expected, string reason)
    {
        var host = await StartedAsync("file");

        var (status, refusal, _) = await host.AsKarimAsync(HttpMethod.Post, Route, JsonDocument.Parse(body).RootElement);
        var (_, list, _) = await host.AsKarimAsync(HttpMethod.Get, Route);

        Assert.Equal((expected, reason), (status, Proposals.Refusal(refusal)));
        Assert.Equal((0, JsonValueKind.Null), (list.GetProperty("tokens").GetArrayLength(), list.GetProperty("groupsReadAt").ValueKind));
    }

    [Fact]
    public async Task Someone_else_never_sees_the_tokens_of_Karim_whatever_name_they_take()
    {
        var host = await StartedAsync("file");
        await host.CreateAsync("reading");

        var (status, list, _) = await host.AsKarimAsync(HttpMethod.Get, Route, null, "checkout", (TestIdentity.SubjectHeader, "lina"));
        var (elsewhere, other, _) = await host.AsKarimAsync(HttpMethod.Get, Route, null, "checkout", (TestIdentity.IssuerHeader, "https://other.example"));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (status, elsewhere));
        Assert.Equal((0, 0), (list.GetProperty("tokens").GetArrayLength(), other.GetProperty("tokens").GetArrayLength()));
    }

    private static string Text(JsonElement body, string name) => body.GetProperty(name).GetString()!;

    private static IEnumerable<string> Names(JsonElement catalogue) => catalogue.GetProperty("apis").EnumerateArray().Select(api => Text(api, "name"));

    /// <summary>Neither the files, nor the database, nor one line of the log of a replica holds the token, whole or without its prefix.</summary>
    private void AssertKeptNowhere(string token)
    {
        var random = token["foundry_pat_".Length..];
        Assert.DoesNotContain(folder.EnumerateFiles("*", SearchOption.AllDirectories), file => ReadShared(file.FullName).Contains(random, StringComparison.OrdinalIgnoreCase));
        Assert.All(replicas, replica => Assert.Contains(replica.Logged, line => line.Contains("All hosts are allowed", StringComparison.Ordinal)));
        Assert.DoesNotContain(replicas.SelectMany(replica => replica.Logged), line => line.Contains(random, StringComparison.OrdinalIgnoreCase));
    }

    private string Tokens => Path.Combine(folder.FullName, "decisions", ".access", "personal-tokens.jsonl");

    /// <summary>One line of the tokens becomes unreadable: in a database, one of Karim.</summary>
    private Task DamageTokensAsync(string mode) => mode == "file"
        ? File.AppendAllTextAsync(Tokens, "{ torn }\n", TestContext.Current.CancellationToken)
        : SqlAsync("UPDATE personal_tokens SET line = '{ torn }'");

    private async Task<string?> KeptAsync(string mode) => mode == "file"
        ? await File.ReadAllTextAsync(Tokens, TestContext.Current.CancellationToken)
        : (await SqlAsync("SELECT count(*) FROM personal_tokens"))?.ToString();

    private async Task<object?> SqlAsync(string text)
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Path.Combine(folder.FullName, "foundry.db")};Pooling=False");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = text;
        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The whole file. A replica may still write the last use of the token, in a file it shares with nobody then: the reading
    /// waits for that write, <see cref="WriteWait"/> at most.
    /// </summary>
    private static string ReadShared(string file)
    {
        using var stream = OpenedOnceWritten(file);
        using var text = new StreamReader(stream, System.Text.Encoding.Latin1);
        return text.ReadToEnd();
    }

    private static FileStream OpenedOnceWritten(string file)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            }
            catch (IOException held) when (held is not (FileNotFoundException or DirectoryNotFoundException) && waited.Elapsed < WriteWait)
            {
                Thread.Sleep(20);
            }
        }
    }

    private async Task<PersonalTokenHost> StartedAsync(string mode, bool served = false)
    {
        var host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, mode), clock);
        if (served)
        {
            host.UseKestrel();
            host.StartServer();
        }

        replicas.Add(host);
        await host.GiveAsync(SpaceRole.Contributor);
        await host.HoldCatalogueAsync();
        return host;
    }
}
