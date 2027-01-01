using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.Design;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.HarImport;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// How long what the API receives may be (#1204): the contract says it for each text and each list, the host reads up to it, and refuses one more
/// with the name of the field and its limit, before the route runs.
/// </summary>
public sealed class ReceivedSizesTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private static readonly FoundryContract Contract = FoundryContract.Read();

    /// <summary>The inputs whose value is held shorter by the domain than by the host, each with what reads it.</summary>
    private static readonly Dictionary<string, Func<string, object?>> Kept = new()
    {
        ["form features"] = files => ScenarioFileBounds.Bounded([.. files.Select(_ => new FeatureDocument("a.feature", "Feature: A"))]),
        ["POST /api/my-tokens json name"] = text => TokenName.Named(text),
        ["POST /api/admin/team-spaces json space"] = text => NamedSpace.Typed(text, "Payments").Creatable([]),
        ["POST /api/admin/team-spaces json name"] = text => SpaceName.Named(text),
        ["PUT /api/admin/team-spaces/{space} json name"] = text => SpaceName.Named(text),
        ["PUT /api/admin/team-spaces/{space}/roles json name"] = text => GroupName.Named(text),
        ["PUT /api/admin/team-spaces/{space}/api-rights json name"] = text => GroupName.Named(text),
        ["POST /api/my-agents/connections json client"] = text => AgentClient.Named(text),
        ["POST /api/my-agents/refusals json client"] = text => AgentClient.Named(text),
        ["POST /api/admin/trusted-forges json name"] = text => ForgeOrganisationName.Named(text),
        ["PUT /api/team-space/setup json contractFiles"] = text => new ContractFilePattern(text),
        ["GET /api/team-space/setup/contracts query files"] = text => new ContractFilePattern(text),
        ["PUT /api/proposals/{id}/pull-request-description json title"] = text => new PullRequestTitle(text),
        ["PUT /api/proposals/{id}/pull-request-description json body"] = text => new PullRequestBody(text),
        ["POST /api/portal/apis/{name}/operations/{operation}/examples/{example}/try json body"] = text => new TrialChanges(new TrialAddressChanges(new Dictionary<string, string>(), null), text).BodyOn("{}"),
        ["POST /api/portal/apis/{name}/subscriptions json operation"] = text => SubscriptionSubject.Named("payments", text),
        ["DELETE /api/portal/apis/{name}/subscriptions query operation"] = text => SubscriptionSubject.Named("payments", text),
        ["POST /api/team-folder/memory/preview json field"] = text => MemoryField.Named(text),
        ["POST /api/team-folder/memory/preview json value"] = text => MemoryValue.Named(text),
        ["POST /api/team-folder/memory/pull-request json field"] = text => MemoryField.Named(text),
        ["POST /api/team-folder/memory/pull-request json value"] = text => MemoryValue.Named(text),
        // No longer value is ever proposed: the traffic and the memory hold none.
        ["POST /api/team-folder/dictionary-value/preview json field"] = text => MemoryField.Named(text),
        ["POST /api/team-folder/dictionary-value/preview json value"] = text => MemoryValue.Named(text),
        ["POST /api/team-folder/dictionary-value/pull-request json field"] = text => MemoryField.Named(text),
        ["POST /api/team-folder/dictionary-value/pull-request json value"] = text => MemoryValue.Named(text),
    };

    [Fact]
    public void Each_text_and_each_list_received_says_how_long_it_may_be()
    {
        var silent = Received().Where(one => one.Input.Most is null && !one.Input.IsOfAKnownSize).Select(one => one.Name);

        AssertNone(silent);
    }

    [Fact]
    public async Task What_is_received_is_read_up_to_its_limit()
    {
        var refused = await EachAsync(0, (one, answer) => answer.Contains("TextTooLong", StringComparison.Ordinal) || answer.Contains("ListTooLong", StringComparison.Ordinal));

        AssertNone(refused);
    }

    [Fact]
    public async Task One_more_is_refused_with_the_name_of_the_field_and_its_limit()
    {
        var accepted = await EachAsync(1, (one, answer) => !Kept.Keys.Any(one.Name.EndsWith) && !answer.Contains(one.Refusal, StringComparison.Ordinal));

        AssertNone(accepted);
    }

    [Fact]
    public void A_limit_the_value_itself_keeps_is_the_one_told()
    {
        var wrong = Kept.Where(one => LimitOf(one.Key) is not { } most || !IsRead(one.Value, most) || IsRead(one.Value, most + 1)).Select(one => one.Key);

        AssertNone(wrong);
    }

    [Fact]
    public void The_calls_of_a_browser_session_told_are_those_an_instance_reads_unless_it_is_set_otherwise() =>
        Assert.Equal(HarLimits.Standard.MaxEntries, Contract.ReceivedBy("POST", "/api/traffic/har").Single(one => one.Place == "file log.entries").Most);

    /// <summary>Fails with every input left, each on its line.</summary>
    private static void AssertNone(IEnumerable<string> left)
    {
        var found = string.Join('\n', left);
        Assert.True(found.Length == 0, found);
    }

    private static int? LimitOf(string name) => Received().First(one => one.Name.EndsWith(name, StringComparison.Ordinal)).Input.Most;

    private static bool IsRead(Func<string, object?> value, int length)
    {
        try
        {
            return value(new string('a', length)) is not null;
        }
        catch (Exception refused) when (refused is not InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>The inputs for which the answer to a value this much over its limit is as told, with the answer.</summary>
    private async Task<IReadOnlyList<string>> EachAsync(int over, Func<ReceivedBy, string, bool> found)
    {
        using var client = host.CreateClient();
        List<string> kept = [];
        foreach (var one in Received().Where(one => one.Input.Most is not null))
        {
            using var call = one.With(one.Input.Most!.Value + over);
            // Someone else for each operation: together they ask more in a minute than one person may.
            call.Headers.Add(TestIdentity.SubjectHeader, $"caller of {one.Method} {one.Path}");
            try
            {
                using var answer = await client.SendAsync(call, TestContext.Current.CancellationToken);
                var text = await answer.TextAsync();
                kept.AddRange(found(one, text) ? [$"{one.Name}: {(int)answer.StatusCode} {text[..Math.Min(text.Length, 200)]}"] : []);
            }
            catch (ContractDifferenceException untold)
            {
                kept.Add($"{one.Name}: {untold.Message}");
            }
        }

        return kept;
    }

    private static List<ReceivedBy> Received() => [.. Contract.Operations().SelectMany(one => Contract.ReceivedBy(one.Method, one.Path).Select(input => new ReceivedBy(one.Method, one.Path, input)))
        // A file of calls has a format and limits of its own.
        .Where(one => one.Path != "/api/traffic/har" || one.Input.Place.StartsWith("header", StringComparison.Ordinal))];

    /// <summary>An input of an operation, and a call that sends it alone.</summary>
    private sealed record ReceivedBy(string Method, string Path, ReceivedInput Input)
    {
        private const string One = "one";

        internal string Name => $"{Method} {Path} {Input.Place}";

        private string Way => Input.Place.Split(' ')[0];

        private string Field => Input.Place.Contains(' ') ? Input.Place[(Input.Place.IndexOf(' ', StringComparison.Ordinal) + 1)..] : Input.Place;

        /// <summary>The refusal of the value that is too long.</summary>
        internal string Refusal => $"\"reason\":\"{(Input.Kind == "array" ? "ListTooLong" : "TextTooLong")}\",\"parameters\":[\"{(Way == "json" ? Field.Replace("[]", "[0]", StringComparison.Ordinal) : Field.Replace("[]", "", StringComparison.Ordinal))}\",\"{Input.Most}\"]";

        internal HttpRequestMessage With(int size)
        {
            var asked = Path.Replace($"{{{Field}}}", Way == "path" ? new string('a', size) : One, StringComparison.Ordinal);
            var call = new HttpRequestMessage(new HttpMethod(Method), FilledIn(asked) + (Way == "query" ? "?" + string.Join('&', Values(size).Select(value => $"{Field.TrimEnd('[', ']')}={value}")) : string.Empty));
            call.Headers.Add(TestIdentity.Header, "checkout-team,foundry-admins");
            if (Way == "header")
            {
                call.Headers.TryAddWithoutValidation(Field, new string('a', size));
            }

            call.Content = Way switch { "json" => Json(size), "form" => Form(size), _ => null };
            return call;
        }

        private static string FilledIn(string path) => System.Text.RegularExpressions.Regex.Replace(path, @"\{\w+}", One);

        private IEnumerable<string> Values(int size) => Input.Kind == "array" ? Enumerable.Repeat("a", size) : [new string('a', size)];

        private MultipartFormDataContent Form(int size)
        {
            var form = new MultipartFormDataContent();
            foreach (var value in Values(size))
            {
                form.Add(new StringContent(value), Field.TrimEnd('[', ']'));
            }

            return form;
        }

        private StringContent Json(int size)
        {
            JsonNode value = Input.Kind == "array" ? new JsonArray([.. Enumerable.Range(0, size).Select(_ => (JsonNode)new JsonObject())]) : new string('a', size);
            foreach (var step in Field.Replace("[]", ".[]", StringComparison.Ordinal).Split('.').Reverse())
            {
                value = step == "[]" ? new JsonArray(value) : new JsonObject { [step] = value };
            }

            return new StringContent(value.ToJsonString(), Encoding.UTF8, "application/json");
        }
    }
}
