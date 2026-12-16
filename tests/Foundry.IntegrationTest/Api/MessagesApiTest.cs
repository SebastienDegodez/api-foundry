using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// <c>GET /api/messages</c> (E1.21): the web page's labels, every <c>ui.*</c> key of the message file of the language the
/// request accepts first among French and English (English otherwise), read as a message pattern (<c>''</c> is one quote),
/// its parameters left as <c>{0}</c>, <c>{1}</c>… for the page to fill.
/// </summary>
public sealed class MessagesApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Fact]
    public async Task The_labels_of_the_French_file_for_a_request_that_accepts_French_first()
    {
        var labels = await Messages("de, fr-FR;q=0.9, en;q=0.8");

        Assert.Equal("fr", labels.GetProperty("language").GetString());
        var messages = labels.GetProperty("messages");
        Assert.Equal("Régénérer l'IA", messages.GetProperty("ui.generate.regenerateAi").GetString());
        Assert.Equal("{0} {1} : {2} opération", messages.GetProperty("ui.generate.contract.one").GetString());
        // EP-001-S08 (AC-03): what the panel « Essayer » says of a mock that does not answer, and nothing else.
        Assert.Equal("mock injoignable", messages.GetProperty("ui.operations.try.unreachable").GetString());
    }

    [Fact]
    public async Task The_English_labels_when_no_supported_language_is_accepted_and_only_the_ui_keys()
    {
        var labels = await Messages("de-DE");

        Assert.Equal("en", labels.GetProperty("language").GetString());
        var messages = labels.GetProperty("messages");
        Assert.Equal("{0} {1}: {2} operation", messages.GetProperty("ui.generate.contract.one").GetString());
        Assert.All(messages.EnumerateObject(), label => Assert.StartsWith("ui.", label.Name, StringComparison.Ordinal));
        Assert.Equal(1852, messages.EnumerateObject().Count());
    }

    [Fact]
    public async Task The_quality_of_a_language_orders_the_preferences()
    {
        var labels = await Messages("en;q=0.4, fr;q=0.9");

        Assert.Equal("fr", labels.GetProperty("language").GetString());
    }

    private async Task<JsonElement> Messages(string languages)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/messages");
        request.Headers.Add(TestIdentity.Header, "payments-team");
        request.Headers.Add("Accept-Language", languages);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }
}
