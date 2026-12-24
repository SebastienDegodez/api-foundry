using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Recette;

/// <summary>
/// The edges no scenario of the recette tells (FR-502, NFR-04): the addresses taken and refused, the calls that would leave the
/// declared address, the secrets that can be sent, what counts as a repetition, and the headers that carry no secret.
/// </summary>
public sealed class RecetteValuesTest
{
    [Theory]
    [InlineData("HTTPS://Recette.Acme.Example:8443/v2//", "https://recette.acme.example:8443/v2")]
    [InlineData("https://recette.acme.example", "https://recette.acme.example")]
    [InlineData("https://recette.acme.example:443/", "https://recette.acme.example")]
    [InlineData("https://recette.acme.example/~ines@home", "https://recette.acme.example/~ines@home")]
    [InlineData("https://xn--rectte-dva.example", "https://xn--rectte-dva.example")]
    [InlineData("https://recette.acme.example/a/../v2", "https://recette.acme.example/v2")]
    public void An_address_is_kept_in_one_writing(string written, string kept)
    {
        Assert.Equal(kept, RecetteAddress.Of(written).Value);
        Assert.Equal(RecetteAddress.Of(written), RecetteAddress.Served(kept));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://")]
    [InlineData("https:///v2")]
    [InlineData("https:/recette.acme.example")]
    [InlineData("https://recétte.example")]
    [InlineData("https://recette.acme.example/\u202Ev2")]
    [InlineData("https://recette.acme.example\n")]
    [InlineData(" https://recette.acme.example")]
    [InlineData("https://recette.acme.example:99999")]
    [InlineData("https://recette.acme.example\\@evil.example")]
    public void Any_other_text_is_no_address(string? written)
    {
        Assert.Null(RecetteAddress.Served(written));
        Assert.Throws<RecetteAddressRefusedException>(() => RecetteAddress.Of(written));
    }

    [Fact]
    public void An_address_has_2000_characters_at_most()
    {
        const string start = "https://recette.acme.example/";

        Assert.NotNull(RecetteAddress.Served(start + new string('a', 2000 - start.Length)));
        Assert.Null(RecetteAddress.Served(start + new string('a', 2001 - start.Length)));
    }

    [Theory]
    [InlineData("https://recette.acme.example", "/refunds/rf%201", "a=1", "https://recette.acme.example/refunds/rf%201?a=1")]
    [InlineData("https://recette.acme.example/v2", "/refunds", "", "https://recette.acme.example/v2/refunds")]
    [InlineData("https://recette.acme.example/v2", "/refunds/%2e%2e/admin", "", null)]
    [InlineData("https://recette.acme.example/v2", "//evil.example", "", null)]
    [InlineData("https://recette.acme.example/v2", ".evil.example", "", null)]
    [InlineData("https://recette.acme.example/v2", "/refunds", "a=1#b", null)]
    [InlineData("https://recette.acme.example/v2", "/refunds", "a=\n", null)]
    public void A_call_stays_under_the_declared_address(string recette, string path, string query, string? address) =>
        Assert.Equal(address, RecetteCall.Of(RecetteAddress.Of(recette), path, query)?.Address.AbsoluteUri);

    [Theory]
    [InlineData("1234567", RecetteSecretFlaw.TooShort)]
    [InlineData("", RecetteSecretFlaw.Missing)]
    [InlineData(null, RecetteSecretFlaw.Missing)]
    [InlineData("1234 567", RecetteSecretFlaw.NotSendable)]
    [InlineData("1234567\u007f", RecetteSecretFlaw.NotSendable)]
    [InlineData("12345é78", RecetteSecretFlaw.NotSendable)]
    public void A_text_no_header_carries_or_too_short_is_no_secret(string? written, RecetteSecretFlaw flaw)
    {
        var refused = Assert.Throws<RecetteSecretRefusedException>(() => RecetteSecret.Of(written));

        Assert.Equal((flaw, RecetteSecretRefusedException.Reason), (refused.Flaw, refused.Message));
    }

    // A record prints its members: neither the query nor what the person offered tells the secret, even one that cannot be sent.
    [Fact]
    public void What_a_person_offers_as_a_secret_is_never_told()
    {
        var offered = new OfferedSecret("rct_9Xp2Lm7Q");

        Assert.Equal("***", offered.ToString());
        Assert.True(offered.Usable().IsRepeatedIn("rct_"));
    }

    [Theory]
    [InlineData("GET /refunds", false)]
    [InlineData("HEAD /refunds", false)]
    [InlineData("POST /refunds/search", true)]
    [InlineData("PUT /refunds", true)]
    [InlineData("PATCH /refunds", true)]
    [InlineData("DELETE /refunds", true)]
    [InlineData("OPTIONS /refunds", true)]
    public void Every_verb_but_GET_and_HEAD_writes_and_needs_to_be_allowed(string key, bool writes)
    {
        var name = new OperationName(new OperationKey(key), new OperationId("refunds.any"));
        var operation = new CallableOperation(name, new CallableContract(new CallableFields([]), new DeclaredStatuses(["200"])));

        Assert.Equal(writes, name.Writes());
        Assert.Equal(writes, Record.Exception(() => operation.RequireWriteAllowed(false)) is WriteOnRecetteRefusedException);
        Assert.Null(Record.Exception(() => operation.RequireWriteAllowed(true)));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("abc", false)]
    [InlineData("abc~", true)]
    [InlineData("x!~gh1x", true)]
    [InlineData("gh12", true)]
    [InlineData("ABC~", false)]
    [InlineData("abc ~!", false)]
    public void Four_characters_in_a_row_are_a_repetition_from_the_first_to_the_last(string text, bool repeated)
    {
        var secret = RecetteSecret.Of("abc~!~gh12");

        Assert.Equal(repeated, secret.IsRepeatedIn(text));
        Assert.Equal("***", secret.ToString());
    }

    [Theory]
    [InlineData("", "", false)]
    [InlineData("status ok", "status ", false)]
    [InlineData("status status", "status ", true)]
    [InlineData("status tatu", "status status", false)]
    [InlineData("(recette) rece", "(recette) ", true)]
    [InlineData("stat", "", true)]
    public void The_words_of_the_command_are_no_repetition_unless_the_answer_adds_one(string text, string own, bool repeated) =>
        Assert.Equal(repeated, RecetteSecret.Of("recette-status").IsRepeatedIn(text, own));

    [Theory]
    [InlineData("acme-payments", "FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS")]
    [InlineData("Acme Billing.v2é", "FOUNDRY_RECETTE_SECRET_ACME_BILLING_V2_")]
    public void The_variable_of_the_secret_is_named_after_the_API(string api, string variable) =>
        Assert.Equal(variable, RecetteSecretVariable.Of(new ApiName(api)).Name);

    // The day .NET knows another header, which it may copy into the request that opens a tunnel, this test tells it.
    [Fact]
    public void No_header_the_HTTP_client_of_NET_knows_carries_a_key_but_Authorization()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        var headers = typeof(HttpClient).Assembly.GetType("System.Net.Http.Headers.KnownHeaders", throwOnError: true)!.GetFields(all)
            .Where(field => field.FieldType.Name == "KnownHeader").Select(field => field.GetValue(null)!)
            .Select(header => (string)header.GetType().GetProperty("Name")!.GetValue(header)!).ToList();

        Assert.Contains("User-Agent", headers);
        Assert.Equal(["Authorization"], headers.Where(Carries));
        Assert.All(["X-Api-Key", "Ocp-Apim-Subscription-Key", "apikey", "X-Accept", "Agent"], header => Assert.True(Carries(header), header));

        static bool Carries(string header)
        {
            try
            {
                return DeclaredAccesses.Of(["apiKey header " + header]).First(new ApiName("acme-payments")).Header == header;
            }
            catch (RecetteAccessUnsupportedException)
            {
                return false;
            }
        }
    }

    [Theory]
    [InlineData("apiKey header Accept")]
    [InlineData("apiKey header content-type")]
    [InlineData("apiKey header Cookie")]
    [InlineData("apiKey header user-agent")]
    [InlineData("apiKey header Forwarded")]
    [InlineData("apiKey header Proxy-Api-Key")]
    [InlineData("apiKey header ")]
    [InlineData("apiKey header")]
    [InlineData("undefined oauth2")]
    [InlineData("")]
    public void A_header_that_cannot_carry_the_secret_is_no_access(string declared)
    {
        var refused = Assert.Throws<RecetteAccessUnsupportedException>(() => DeclaredAccesses.Of([declared]).First(new ApiName("acme-payments")));

        Assert.Equal(declared, Assert.Single(refused.Declared));
    }
}
