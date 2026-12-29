using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.PartnerChanges;

namespace Foundry.UnitTest.PartnerContent;

/// <summary>
/// The texts of a contract a company may not read (<see cref="ContractTexts"/>, FR-602, FR-607), beyond the scenarios: each is left
/// out alone, what makes the shape of the contract stays, and the owner team counts each once, whichever companies do not read it.
/// </summary>
public sealed class ContractTextsTest
{
    private const string Hidden = "hidden";
    private static readonly PartnerCompany Lumen = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly PartnerCompany Norda = new(new PartnerCompanyId("norda-bank"), "Norda Bank");

    [Fact]
    public void A_contract_that_names_nothing_stays_whole()
    {
        var left = Contract("shown").Without(IsHidden);

        Assert.Equal(("shown", "shown", "shown", "shown"), (left.Description, left.License!.Name, left.Operations[0].Description, left.Operations[0].Group));
        Assert.Equal(["apiKey header shown"], left.Operations[0].Security!);
        Assert.True(left.Operations[0].SecurityOptional);
        Assert.Equal(("shown", "shown"), (left.Answers[0].Body!.Description, left.Answers[0].Body!.Fields[0].Type.Unit));
        Assert.Equal(["A", "shown"], left.Operations[0].Fields[0].Rules.Values);
        Assert.Equal(("shown", "shown"), (left.Operations[0].Fields[0].Rules.Pattern, left.Operations[0].Fields[0].Type.Format));
        Assert.Equal(new CatalogueFieldMeaning { Description = "shown", Default = "shown", Example = "shown" }, left.Operations[0].Fields[0].Meaning);
    }

    [Fact]
    public void Each_text_that_names_it_is_left_out_and_the_shape_stays()
    {
        var left = Contract(Hidden).Without(IsHidden);

        var operation = Assert.Single(left.Operations);
        Assert.Equal((null, null, null, null), (left.Description, left.License, operation.Description, operation.Group));
        Assert.Equal((null, false), (operation.Security, operation.SecurityOptional));
        Assert.Equal(("POST /hidden", "hidden.create"), (operation.Key, operation.Id));
        var answer = Assert.Single(left.Answers);
        Assert.Equal(("201", null), (answer.Status, answer.Body!.Description));
        Assert.All([Assert.Single(operation.Fields), Assert.Single(answer.Body.Fields)], field =>
        {
            Assert.Equal((Hidden, "string", null, null, null), (field.Name, field.Type.Kind, field.Type.Format, field.Type.Unit, field.Rules.Pattern));
            Assert.Empty(field.Rules.Values);
            Assert.Equal(new CatalogueBound("1", false), field.Rules.Minimum);
            Assert.Null(field.Meaning);
        });
    }

    [Fact]
    public void A_response_whose_content_was_not_kept_stays()
    {
        var answer = new CatalogueAnswer("GET /refunds", "200", ["id"]);

        Assert.Same(answer, answer.Without(_ => true));
    }

    [Fact]
    public void An_operation_that_asks_for_no_access_keeps_saying_so()
    {
        var operation = new CatalogueOperation("GET /refunds", null, null, []) { Security = [], SecurityOptional = true }.Without(_ => true);

        Assert.Empty(operation.Security!);
        Assert.True(operation.SecurityOptional);
    }

    // The description, the licence, the group once, two descriptions, the accesses of each operation, the response, and six by field.
    [Fact]
    public void Each_text_is_counted_once_and_a_group_whatever_the_operations_that_bear_it()
    {
        var contract = Contract("text");

        var texts = ContractTexts.Of(contract with { Operations = [.. contract.Operations, contract.Operations[0] with { Key = "GET /hidden", Fields = [] }] }).ToList();

        Assert.Equal(8 + (2 * 7), texts.Count);
        Assert.Equal(2, texts.Count(text => text.SequenceEqual(["A", "text"])));
        Assert.Equal(["text", "text "], texts.Take(2).Select(text => text[0]));
        Assert.Empty(ContractTexts.Of(new CatalogueOperationDescription([new CatalogueOperation("GET /refunds", null, null, [Bare]), new CatalogueOperation("PUT /refunds", null, null, [])])));
    }

    [Fact]
    public void The_owner_team_counts_a_text_that_a_single_company_does_not_read_and_one_that_none_reads_once()
    {
        var api = Api(new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", null, null, [Bare with { Rules = Bare.Rules with { Values = ["CUSTOMER", "norda-bank"] } }])
        {
            Description = "Voir ledger-team.",
        }])
        {
            Description = "Rembourse.",
        });
        var names = KnownNames.Of(InternalCatalogue.Of([], default), ["ledger-team"], PartnerCompanies.Of([Declared(Lumen), Declared(Norda)]));

        Assert.Equal((2, 0), api.WithheldFrom([ViewOf(Lumen), ViewOf(Norda)], names));
        Assert.Equal((1, 0), api.WithheldFrom([ViewOf(Norda)], names));
        Assert.Equal((3, 0), api.WithheldFrom([ViewOf(Lumen), ViewOf(Norda)], null));
        Assert.Equal((0, 0), api.WithheldFrom([], names));
    }

    [Fact]
    public void An_API_whose_contract_says_nothing_needs_no_name()
    {
        Assert.False(Api(new CatalogueOperationDescription([new CatalogueOperation("GET /refunds", null, null, [Bare])])).NeedsNames);
        Assert.True(Api(new CatalogueOperationDescription([]) { Description = "Rembourse." }).NeedsNames);
    }

    private static bool IsHidden(string text) => text.Contains(Hidden, StringComparison.Ordinal);

    private static CatalogueField Bare => new("id", "body", new CatalogueFieldType("string", null, null, null), false, new CatalogueFieldRules([], null, null, null, null, null, null, null));

    /// <summary>A contract that writes this text wherever it may.</summary>
    private static CatalogueOperationDescription Contract(string text) => new(
    [
        new CatalogueOperation("POST /hidden", "hidden.create", text, [Field(text)]) { Description = text, Security = ["apiKey header " + text], SecurityOptional = true },
    ])
    {
        Description = text,
        License = new CatalogueLicense(text, null),
        Answers = [new CatalogueAnswer("POST /hidden", "201", [Hidden]) { Body = new CatalogueAnswerBody(true, null, [Field(text)]) { Description = text } }],
    };

    private static CatalogueField Field(string text) =>
        new(Hidden, "body", new CatalogueFieldType("string", null, text, text), true, new CatalogueFieldRules(["A", text], new CatalogueBound("1", false), null, null, null, text, null, null))
        {
            Meaning = new CatalogueFieldMeaning { Description = text, Default = text, Example = text },
        };

    private static OpenApi Api(CatalogueOperationDescription contract) => new(
        new MaskedDescription(contract, ApiExamples.Of([]), Domain.Catalogue.PartnerMasks.None),
        new PartnerApiContent(new ApiName("acme-payments"), contract, PartnerExamples.Of([])), []);

    private static PartnerCatalogue ViewOf(PartnerCompany company) => PartnerCatalogue.Of(company.Id, []);

    private static PartnerDeclaration Declared(PartnerCompany company) => new(new FederatedCompany(company, new PartnerFederation(PartnerIssuer.Of($"https://sso.{company.Id.Value}.example"), null)), null);
}
