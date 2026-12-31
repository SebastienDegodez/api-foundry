using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerMasks;

/// <summary>
/// The names a text may not write for the partners (FR-602, NFR-07): every usual way to write the name, the path or the field
/// a mask hides, and what tells nothing because a partner still reads it. When in doubt, the text is withheld.
/// </summary>
public sealed class MaskedNamesTest
{
    private static readonly OperationKey Delete = new("DELETE /methods/{id}");
    private static readonly OperationKey Payment = new("GET /payments/{id}");

    /// <summary>methods.delete masked whole, and in payments.get, still shown, the fields internal_note and riskScore and an example.</summary>
    private static readonly MaskableContract Contract = MaskableContract.Of([
        Operation(Delete.Value, "methods.delete", [], []),
        Operation(Payment.Value, "payments.get", [("body", "internal_note"), ("response 200", "riskScore"), ("query", "other")], ["nominal-masque", "nominal"]),
        Operation("GET /methods/{id}/events", "methods.events", [], []),
        Operation("GET /methods/search", "methods.search", [], []),
    ]);

    private static readonly Domain.Catalogue.PartnerMasks Masks = Domain.Catalogue.PartnerMasks.Of([
        new PartnerMask(new MaskedOperation(Delete), new OperationId("methods.delete")),
        new PartnerMask(new MaskedField(Payment, new FieldSpot("body", "internal_note")), new OperationId("payments.get")),
        new PartnerMask(new MaskedField(Payment, new FieldSpot("response 200", "riskScore")), new OperationId("payments.get")),
        new PartnerMask(new MaskedExample(Payment, "nominal-masque"), new OperationId("payments.get")),
    ]);

    [Theory]
    // The operationId, its words in any case and with any separator, in a sentence, a link, a call or an emphasis.
    [InlineData("Voir methods.delete.")]
    [InlineData("METHODS.DELETE")]
    [InlineData("Voir _methods.delete_, __methods.delete__ ou **methods.delete**")]
    [InlineData("[suppr](#operation/methods.delete)")]
    [InlineData("[suppr](#/Methods/methods.delete)")]
    [InlineData("client.methods.delete(id)")]
    [InlineData("methods.delete.v2")]
    [InlineData("methods\\.delete")]
    [InlineData("methods&#46;delete")]
    [InlineData("methods&#x2E;delete")]
    [InlineData("methods&#X2e;delete")]
    [InlineData("methods&period;delete")]
    [InlineData("methods&hyphen;delete, methods&dash;delete")]
    [InlineData("R&D : methods.delete; fin")]
    [InlineData("a&methods.delete;b")]
    [InlineData("&#x110000;methods.delete")]
    [InlineData("methods%2Edelete")]
    [InlineData("Methods-delete, methods_delete")]
    [InlineData("methodsDelete")]
    [InlineData("callMethodsDelete")]
    [InlineData("**methods**.`delete`")]
    [InlineData("methods.\u200Bdelete")]
    // The path, whatever stands before it, whatever the parameter, and at the end of a sentence or of a link.
    [InlineData("DELETE /methods/{id}")]
    [InlineData("L'adresse /methods/{id}.")]
    [InlineData("https://api.acme.example/v1/methods/{id}")]
    [InlineData("`DELETE /v1/methods/{id}`")]
    [InlineData("DELETE /methods/{methodId}")]
    [InlineData("DELETE /methods/:id")]
    [InlineData("DELETE /methods/<id>")]
    [InlineData("DELETE /methods/\\{id\\}")]
    [InlineData("DELETE /methods/%7Bid%7D")]
    [InlineData("DELETE /methods/&#123;id&#125;")]
    [InlineData("DELETE /methods/&lcub;id&rcub;")]
    [InlineData("DELETE /methods/&lbrace;id&rbrace;")]
    [InlineData("DELETE /methods/&lt;id&gt;")]
    [InlineData("DELETE &sol;methods&sol;&colon;id")]
    [InlineData("curl -X DELETE https://api.acme.example/v1/methods/pm_7Hk2?force=true")]
    [InlineData("[le moyen](https://api.acme.example/methods/{id})")]
    [InlineData("<a href=\"/methods/{id}\">le moyen</a>")]
    [InlineData("/methods/{id}<br>")]
    [InlineData("/methods/{id}/")]
    [InlineData("DELETE methods/{id}")]
    [InlineData("/METHODS/{ID}")]
    [InlineData("/methods/{id}/history")]
    // A field, wherever it sits, escaped, in the plural or as people say it.
    [InlineData("le champ internal_note")]
    [InlineData("le champ internal\\_note")]
    [InlineData("Donnez internalNote")]
    [InlineData("internal_notes")]
    [InlineData("internal note")]
    [InlineData("internal&nbsp;note")]
    [InlineData("internal&lowbar;note")]
    [InlineData("payment.internal_note,")]
    [InlineData("getInternalNote()")]
    [InlineData("les riskScores")]
    [InlineData("risk_score")]
    // A comma does not tell two words from a name cut in two: when in doubt, the text is withheld.
    [InlineData("le risk, le score, puis risk, score")]
    [InlineData("riskscore")]
    [InlineData("[note](https://docs.acme.example/internal_note)")]
    // An example.
    [InlineData("Comme l'exemple nominal-masque")]
    public void A_text_that_writes_what_is_masked_in_any_usual_form_tells_it(string text) => Assert.True(Names().ToldBy(text));

    [Theory]
    [InlineData("")]
    [InlineData("Liste les moyens de paiement.")]
    [InlineData("Les methods, puis on delete")]
    [InlineData("undeletedmethods, methodsdeleted")]
    [InlineData("GET /methods")]
    [InlineData("GET /methods/{id}/events")]
    [InlineData("https://api.acme.example/v1/methods/pm_7Hk2/events?page=2")]
    [InlineData("GET /methods/&lcub;id&rcub;/events")]
    [InlineData("GET /methods/&lbrace;id&rbrace;/events")]
    [InlineData("GET /methods/&lt;id&gt;/events")]
    [InlineData("GET /methods/&#0;/events")]
    [InlineData("GET /methods/search")]
    [InlineData("GET /payment-methods/{id}")]
    [InlineData("L'exemple nominal")]
    [InlineData("50 % de remise, 1/2 & co")]
    public void A_text_that_writes_nothing_masked_stays(string text) => Assert.False(Names().ToldBy(text));

    [Theory]
    [InlineData("Voir /methods/{id}", false)]
    [InlineData("Appelez DELETE /methods/{id}", true)]
    [InlineData("Pour /methods/{id}, le verbe `delete`", true)]
    [InlineData("Voir methods.delete", true)]
    public void A_path_another_operation_still_shows_tells_the_masked_one_only_beside_its_verb(string text, bool told)
    {
        var contract = MaskableContract.Of([Operation(Delete.Value, "methods.delete", [], []), Operation("GET /methods/{methodId}", "methods.get", [], [])]);

        Assert.Equal(told, MaskedNames.In(contract, Masked(new MaskedOperation(Delete))).ToldBy(text));
    }

    [Fact]
    public void A_masked_path_more_precise_than_one_shown_is_told_and_a_shown_one_more_precise_is_not()
    {
        var precise = MaskableContract.Of([Operation("GET /refunds/export", "x", [], []), Operation("GET /refunds/{id}", "y", [], [])]);

        Assert.True(MaskedNames.In(precise, Masked(new MaskedOperation(new OperationKey("GET /refunds/export")))).ToldBy("GET /refunds/export"));
        Assert.False(MaskedNames.In(precise, Masked(new MaskedOperation(new OperationKey("GET /refunds/{id}")))).ToldBy("GET /refunds/export"));
        Assert.True(MaskedNames.In(precise, Masked(new MaskedOperation(new OperationKey("GET /refunds/{id}")))).ToldBy("GET /refunds/1"));
    }

    [Theory]
    [InlineData("GET /reports/{year}.pdf", "/reports/2026.pdf", true)]
    [InlineData("GET /reports/{year}.pdf", "/reports/2026.csv", false)]
    [InlineData("GET /files/v{version}", "/files/v2", true)]
    [InlineData("GET /files/v{version}", "/files/2", false)]
    [InlineData("GET /files/a{b}a", "/files/a", false)]
    [InlineData("GET /", "GET / rend l'accueil", true)]
    [InlineData("GET /", "GET /refunds rend l'accueil", false)]
    [InlineData("GET /refunds", "les refunds", false)]
    [InlineData("GET /refunds", "refunds/export", false)]
    [InlineData("GET /refunds/", "/refunds", true)]
    [InlineData("SUBSCRIBE payments/created", "le canal payments/created", true)]
    [InlineData("SUBSCRIBE payments/created", "payments", false)]
    public void A_path_is_read_segment_by_segment(string operation, string text, bool told) =>
        Assert.Equal(told, MaskedNames.In(MaskableContract.Of([]), Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedOperation(new OperationKey(operation)), null)])).ToldBy(text));

    [Fact]
    public void A_channel_still_shown_for_the_other_direction_tells_nothing_alone()
    {
        var contract = MaskableContract.Of([Unnamed("SEND payments/created"), Unnamed("RECEIVE payments/created")]);
        var names = MaskedNames.In(contract, Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedOperation(new OperationKey("SEND payments/created")), null)]));

        Assert.False(names.ToldBy("Le canal payments/created"));
        Assert.True(names.ToldBy("SEND payments/created"));
    }

    [Fact]
    public void A_longer_name_still_shown_tells_nothing_of_the_masked_one_it_holds()
    {
        var contract = MaskableContract.Of([
            Operation("GET /refunds", "refunds", [], []), Operation("POST /refunds", "refunds.create", [("body", "customer_id"), ("body", "customer")], []),
        ]);
        var names = MaskedNames.In(contract, Domain.Catalogue.PartnerMasks.Of([
            new PartnerMask(new MaskedOperation(new OperationKey("GET /refunds")), new OperationId("refunds")),
            new PartnerMask(new MaskedField(new OperationKey("POST /refunds"), new FieldSpot("body", "customer")), new OperationId("refunds.create")),
        ]));

        Assert.False(names.ToldBy("Voir refunds.create et customer_id"));
        Assert.True(names.ToldBy("Voir refunds.create, puis refunds"));
        Assert.True(names.ToldBy("Donnez customer_id puis customer"));
    }

    [Fact]
    public void An_example_masked_is_a_hidden_name_unless_one_shown_bears_it_and_judges_no_other_example()
    {
        MaskedExample masked = new(Payment, "nominal");
        var contract = MaskableContract.Of([Operation(Payment.Value, "payments.get", [], ["nominal", "nominal 2"]), Operation("GET /a", "a", [], ["erreur"])]);
        var alike = MaskableContract.Of([.. contract, Operation("GET /b", "b", [], ["Nominal"])]);

        Assert.True(MaskedNames.In(contract, Masked(masked)).AndOfExamples(contract, Masked(masked)).ToldBy("L'exemple nominal"));
        Assert.False(MaskedNames.In(contract, Masked(masked)).AndOfExamples(contract, Masked(masked)).ToldBy("L'exemple erreur"));
        Assert.False(MaskedNames.In(alike, Masked(masked)).AndOfExamples(alike, Masked(masked)).ToldBy("L'exemple nominal"));
        Assert.False(MaskedNames.In(contract, Masked(masked)).ToldBy("nominal 2"));
    }

    [Fact]
    public void A_name_without_letter_nor_digit_is_in_no_text() =>
        Assert.False(MaskedNames.In(Contract, Masked(new MaskedExample(Payment, "—"))).AndOfExamples(Contract, Masked(new MaskedExample(Payment, "—"))).ToldBy("Un texte — sans rien"));

    [Fact]
    public void A_field_only_a_masked_operation_holds_is_a_hidden_name_and_one_another_operation_shows_is_not()
    {
        var contract = MaskableContract.Of([
            Operation(Delete.Value, "methods.delete", [("body", "purgeReason"), ("body", "currency")], []), Operation("GET /customers", "customers.list", [("query", "Currency")], []),
        ]);

        var names = MaskedNames.In(contract, Masked(new MaskedOperation(Delete)));

        Assert.True(names.ToldBy("Donnez purgeReason"));
        Assert.False(names.ToldBy("Donnez currency"));
    }

    [Fact]
    public void The_name_of_a_field_still_shown_in_an_operation_tells_nothing_there()
    {
        MaskableOperation[] operations = [Operation("GET /refunds", "refunds", [("query", "id"), ("body", "id")], []), Operation("GET /customers", "customers.list", [("query", "page")], [])];
        var masks = Masked(new MaskedField(new OperationKey("GET /refunds"), new FieldSpot("body", "id")));

        var names = MaskedNames.In(MaskableContract.Of(operations), masks);

        Assert.True(names.ToldBy("Donnez un id"));
        Assert.False(names.ButThoseLeftIn([operations[0]], masks).ToldBy("Donnez un id"));
        Assert.True(names.ButThoseLeftIn([operations[1]], masks).ToldBy("Donnez un id"));
    }

    [Fact]
    public void The_names_of_what_the_contract_no_longer_holds_stay_untold()
    {
        var names = MaskedNames.In(MaskableContract.Of([]), Domain.Catalogue.PartnerMasks.Of([
            new PartnerMask(new MaskedOperation(Delete), new OperationId("methods.delete")), new PartnerMask(new MaskedField(Payment, new FieldSpot("body", "customer.secretNote")), null),
        ]));

        Assert.True(names.ToldBy("methods.delete est retirée"));
        Assert.True(names.ToldBy("/methods/{id} est retirée"));
        Assert.True(names.ToldBy("secretNote est retiré"));
        Assert.False(names.ToldBy("customer"));
    }

    /// <summary>A text of two million characters made of what is nearly a hidden name: read in a time that grows with its length, not faster:
    /// two seconds alone, more on a loaded machine, and well over the bound for a time that grows with the square of the length.</summary>
    [Theory]
    [InlineData("internal_")]
    [InlineData(" /methods")]
    [InlineData("-")]
    [InlineData("a/")]
    public void A_long_text_is_read_in_a_time_that_follows_its_length(string repeated)
    {
        var text = string.Concat(Enumerable.Repeat(repeated, 2_000_000 / repeated.Length));

        var read = System.Diagnostics.Stopwatch.StartNew();
        var told = Names().ToldBy(text);

        Assert.False(told);
        Assert.InRange(read.Elapsed, TimeSpan.Zero, TimeSpan.FromMinutes(2));
    }

    private static MaskedNames Names() => MaskedNames.In(Contract, Masks).AndOfExamples(Contract, Masks);

    private static Domain.Catalogue.PartnerMasks Masked(MaskedPart part) => Domain.Catalogue.PartnerMasks.Of([new PartnerMask(part, null)]);

    private static MaskableOperation Unnamed(string key) => new(new NamedOperation(new OperationKey(key), null), new MaskableParts([], []));

    private static MaskableOperation Operation(string key, string id, (string Place, string Path)[] fields, string[] examples) =>
        new(new NamedOperation(new OperationKey(key), new OperationId(id)),
            new MaskableParts([.. fields.Select(field => new MaskableField(new FieldSpot(field.Place, field.Path), false))], [.. examples]));
}
