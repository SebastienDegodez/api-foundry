using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.ContractAudits.ContractFixtures;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Ports SecurityRulesTest.java: one rule per OWASP API Security Top 10 category (E1.18).</summary>
public sealed class SecurityRulesTests
{
    private static readonly Site GetClaim = Site.Operation(new OperationKey("GET /claims/{claimId}"));
    private static readonly Site PostClaims = Site.Operation(new OperationKey("POST /claims"));
    private static readonly Site Server = Site.Component("#/servers/0");
    private static readonly Site Claim = Site.Component("#/components/schemas/Claim");

    [Fact]
    public void TheSecuritySetCoversTheTenCategoriesInOrder()
    {
        Assert.Equal(
            Enumerable.Range(1, 10).Select(number => "API" + number + ":2023"),
            RuleGroup.Security.Rules().Select(rule => rule.Category?.Identifier ?? "none"));
        Assert.Equal(["none"], RuleGroup.Foundry.Rules().Select(rule => rule.Category?.Identifier ?? "none").Distinct());
    }

    [Fact]
    public void EachRuleIsVersionedInTheSecurityFamilyAtItsDefaultLevel()
    {
        var expected = new (SecurityRule Rule, string Identity, string Level)[]
        {
            (SecurityRules.ObjectIdentifiers, "security.object-identifiers v1", "warning"),
            (SecurityRules.Authentication, "security.authentication v1", "error"),
            (SecurityRules.OpenSchemas, "security.open-schemas v1", "warning"),
            (SecurityRules.UnboundedInputs, "security.unbounded-inputs v1", "warning"),
            (SecurityRules.ForbiddenResponses, "security.forbidden-responses v1", "warning"),
            (SecurityRules.RateLimits, "security.rate-limits v1", "warning"),
            (SecurityRules.UrlInputs, "security.url-inputs v1", "warning"),
            (SecurityRules.Transport, "security.transport v1", "error"),
            (SecurityRules.ServerInventory, "security.server-inventory v1", "warning"),
            (SecurityRules.RemoteReferences, "security.remote-references v1", "warning"),
        };

        foreach (var (rule, identity, level) in expected)
        {
            Assert.Equal([identity, "security", level], [rule.Descriptor.Identity.Text(), rule.Descriptor.Family.Identifier, rule.Level.Identifier]);
        }
    }

    [Fact]
    public void OperationRulesFindTheOperationsTheirTraitsName()
    {
        var contract = Outline(
            [
                Operation(GetClaim, 8, [OperationTrait.Unsecured, OperationTrait.NumericIdentifier], "200"),
                Operation(PostClaims, 20, [OperationTrait.ChangesState], "201", "4XX"),
            ],
            [],
            [],
            []);

        Assert.Equal(["API1:2023 GET /claims/{claimId} 8"], Found(SecurityRules.ObjectIdentifiers, contract));
        Assert.Equal(["API2:2023 GET /claims/{claimId} 8"], Found(SecurityRules.Authentication, contract));
        Assert.Empty(Found(SecurityRules.ForbiddenResponses, contract));
        Assert.Empty(Found(SecurityRules.RateLimits, contract));
    }

    [Fact]
    public void AnOperationDeclaredPublicWithItsOwnEmptySecurityIsNotAnAuthenticationFinding()
    {
        var contract = Outline([Operation(GetClaim, 8, [OperationTrait.Unsecured, OperationTrait.Public], "200")], [], [], []);

        Assert.Empty(Found(SecurityRules.Authentication, contract));
        Assert.Empty(Found(SecurityRules.ForbiddenResponses, contract));
    }

    [Fact]
    public void ASecuredOperationWithout403AndAStateChangeWithout429AreFound()
    {
        var contract = Outline(
            [
                Operation(GetClaim, 8, [], "200", "404"),
                Operation(PostClaims, 20, [OperationTrait.ChangesState], "201", "403"),
            ],
            [],
            [],
            []);

        Assert.Equal(["API5:2023 GET /claims/{claimId} 8"], Found(SecurityRules.ForbiddenResponses, contract));
        Assert.Equal(["API6:2023 POST /claims 20"], Found(SecurityRules.RateLimits, contract));
        Assert.Empty(Found(SecurityRules.Authentication, contract));
        Assert.Empty(Found(SecurityRules.ObjectIdentifiers, contract));
    }

    [Fact]
    public void MarkRulesFindTheirMarksTheUnboundedOnesAsOneFinding()
    {
        var contract = Outline(
            [],
            [
                Mark(MarkKind.OpenSchema, Claim, 40),
                Mark(MarkKind.UnboundedSchema, Claim, 42),
                Mark(MarkKind.UnboundedSchema, PostClaims, 25),
                Mark(MarkKind.PlainHttpServer, Server, 5),
                Mark(MarkKind.UndescribedServer, Server, 5),
            ],
            [],
            []);

        Assert.Equal(["API3:2023 #/components/schemas/Claim 40"], Found(SecurityRules.OpenSchemas, contract));
        Assert.Equal(["API4:2023 #/components/schemas/Claim 42, POST /claims 25"], Found(SecurityRules.UnboundedInputs, contract));
        Assert.Equal(["API8:2023 #/servers/0 5"], Found(SecurityRules.Transport, contract));
        Assert.Equal(["API9:2023 #/servers/0 5"], Found(SecurityRules.ServerInventory, contract));
    }

    [Fact]
    public void AContractWithoutMarkGivesNoUnboundedFinding()
    {
        Assert.Empty(Found(SecurityRules.UnboundedInputs, Outline([], [], [], [])));
    }

    [Fact]
    public void UrlNamesAndPlainHttpReferencesAreNamed()
    {
        var contract = Outline(
            [],
            [
                Mark(MarkKind.InputName, PostClaims, 22),
                Mark(MarkKind.InputName, PostClaims, 23),
                Mark(MarkKind.InputName, Claim, 52),
                Mark(MarkKind.InputName, Claim, 51),
                Mark(MarkKind.InputName, Claim, 53),
            ],
            [
                new Reference("HTTP://schemas.example.com/claim.yaml", Location.Of(Claim, 44)),
                new Reference("https://schemas.example.com/claim.yaml", Location.Of(Claim, 45)),
                new Reference("#/components/schemas/Claim", Location.Of(PostClaims, 24)),
            ],
            [
                Name("callbackUrl", PostClaims, 22),
                Name("redirect_uri", PostClaims, 23),
                Name("callbackUrl", Claim, 50),
                Name("urlencoded", Claim, 51),
                Name("webhook", Claim, 52),
                Name("claimId", Claim, 53),
                Name("redirectUrl", Claim, 54),
            ]);

        Assert.Equal(
            ["API7:2023 callbackUrl POST /claims 22", "API7:2023 redirect_uri POST /claims 23", "API7:2023 webhook #/components/schemas/Claim 52"],
            Found(SecurityRules.UrlInputs, contract));
        Assert.Equal(["API10:2023 HTTP://schemas.example.com/claim.yaml #/components/schemas/Claim 44"], Found(SecurityRules.RemoteReferences, contract));
    }

    [Theory]
    [InlineData("403", "403", true)]
    [InlineData("4XX", "403", true)]
    [InlineData("4xx", "429", true)]
    [InlineData("404", "403", false)]
    [InlineData("5XX", "403", false)]
    [InlineData("default", "403", false)]
    public void AResponseAnswersItsStatusOrItsRange(string status, string answered, bool answers)
    {
        Assert.Equal(answers, new DeclaredResponse(status, ResponseBody.None).Answers(answered));
    }

    [Fact]
    public void EverySecurityRuleIsHeldOnlyOnceTheSecuritySetIsOn()
    {
        var foundry = new RuleGroups([RuleGroup.Foundry]);
        var security = new RuleGroups([RuleGroup.Foundry, RuleGroup.Security]);

        Assert.Equal([false, true], [foundry.Hold("security.authentication"), security.Hold("security.authentication")]);
        Assert.Equal(SecurityRules.All.Count, SecurityRules.All.Count(rule => security.Hold(rule.Descriptor.Identity.Id)));
        Assert.True(foundry.Hold("audit.naming"));
    }

    private static List<string> Found(SecurityRule rule, ContractOutline contract) =>
        [.. rule.Observe(contract).Select(observation =>
            string.Join(' ', observation.Arguments.Values) + " "
            + string.Join(", ", observation.Locations.Values.Select(location => location.Site.Name + " " + location.Line.Number)))];
}
