using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The values of the traffic proposed to the team's dictionaries (E4.7): counted by exchange, observed at least twice,
/// to the first dictionary that targets their field and lacks them, never discarded; the most observed first. Port of
/// DictionaryProposalsTest.java.
/// </summary>
public sealed class DictionaryProposalsTests
{
    private static readonly DictionaryFile Statuses = new("order-status.csv", "status", ["PENDING", "PAID"]);
    private static readonly ProposalTargets Targets = new([Statuses], []);

    [Fact]
    public void ProposesAValueObservedInSeveralExchangesWithItsCount()
    {
        var proposals = DictionaryProposals.Of(Orders("SHIPPED", 12), Targets);

        var shipped = Proposal("order.status", "SHIPPED", 12, "order-status.csv");
        Assert.Equal([shipped], proposals.Shown());
        Assert.Equal(shipped, proposals.Proposal(new TrafficValue("order.status", "SHIPPED")));
        Assert.Null(proposals.Proposal(new TrafficValue("order.status", "PAID")));
    }

    [Fact]
    public void CountsAnExchangeOnceWhateverTimesItCarriesTheValue()
    {
        var twice = new ExchangeBodies(
            "{\"order\":{\"status\":\"SHIPPED\"}}",
            "[{\"order\":{\"status\":\"SHIPPED\"}},{\"order\":{\"status\":\"SHIPPED\"}}]");

        Assert.Empty(DictionaryProposals.Of([twice], Targets).Shown());
        Assert.Equal([Proposal("order.status", "SHIPPED", 2, "order-status.csv")], DictionaryProposals.Of([twice, twice], Targets).Shown());
    }

    [Fact]
    public void ProposesNeitherAValueHeldSeenOnceDiscardedNorOfAnUntargetedField()
    {
        List<ExchangeBodies> exchanges = [.. Orders("PAID", 5), .. Orders("RETURNED", 1), .. Orders("DELAYED", 2)];
        exchanges.AddRange(Enumerable.Range(0, 3).Select(_ => Response("{\"order\":{\"state\":\"LOST\"}}")));

        var discarding = new ProposalTargets([Statuses], [new TrafficValue("order.status", "DELAYED")]);

        Assert.Empty(DictionaryProposals.Of(exchanges, discarding).Shown());
    }

    [Fact]
    public void ProposesNoSecretMaskedOrSyntheticValue()
    {
        var emails = new DictionaryFile("emails.csv", "email", ["a@payments.fr"]);
        var passwords = new DictionaryFile("passwords.csv", "password", ["changeme"]);
        List<ExchangeBodies> exchanges = [.. Orders("***", 3), .. Orders("ghp_abcdefghijklmnopqrstuvwxyz0123456789AB", 3)];
        exchanges.AddRange(Enumerable.Range(0, 3).Select(_ =>
            Response("{\"customer\":{\"email\":\"lea.durand@example.com\"},\"user\":{\"password\":\"Sup3r-Secret\"}}")));

        Assert.Empty(DictionaryProposals.Of(exchanges, new ProposalTargets([Statuses, emails, passwords], [])).Shown());
    }

    /// <summary>
    /// A glued credential name (userpwd, loginpwd) names a credential, and a dictionary whose own field names one is
    /// never a target: a value of the traffic never reaches a password dictionary, whatever its field is called.
    /// </summary>
    [Fact]
    public void ProposesNoValueToADictionaryOfCredentialsNorOfAGluedCredentialField()
    {
        var passwords = new DictionaryFile("test-logins.yaml", "user.pwd", ["<password>"]);
        var pins = new DictionaryFile("pins.csv", "user.pin", ["0000"]);
        var exchanges = Enumerable.Range(0, 3)
            .Select(_ => Response("{\"login\":{\"userpwd\":\"hunter2\",\"loginpwd\":\"hunter3\"},\"account\":{\"userpin\":\"4321\"}}"))
            .ToList();

        Assert.Empty(DictionaryProposals.Of(exchanges, new ProposalTargets([passwords, pins], [])).Shown());
    }

    [Fact]
    public void ProposesToTheFirstDictionaryTargetingTheFieldByItsNormalizedName()
    {
        var first = new DictionaryFile("a-status.csv", "Status", []);
        var second = new DictionaryFile("b-status.csv", "status", []);
        var holding = new DictionaryFile("0-status.yaml", "STATUS", ["SHIPPED"]);

        Assert.Equal([Proposal("order.status", "SHIPPED", 2, "a-status.csv")],
            DictionaryProposals.Of(Orders("SHIPPED", 2), new ProposalTargets([first, second], [])).Shown());
        Assert.Empty(DictionaryProposals.Of(Orders("SHIPPED", 2), new ProposalTargets([holding, first], [])).Shown());
    }

    [Fact]
    public void OrdersTheMostObservedFirstThenByFieldAndValue()
    {
        List<ExchangeBodies> exchanges = [.. Orders("DELAYED", 2), .. Orders("SHIPPED", 3), .. Orders("CANCELLED", 2)];
        exchanges.AddRange(Enumerable.Range(0, 2).Select(_ => Response("{\"a\":{\"status\":\"ZULU\"}}")));

        Assert.Equal(
            [
                Proposal("order.status", "SHIPPED", 3, "order-status.csv"), Proposal("a.status", "ZULU", 2, "order-status.csv"),
                Proposal("order.status", "CANCELLED", 2, "order-status.csv"), Proposal("order.status", "DELAYED", 2, "order-status.csv"),
            ],
            DictionaryProposals.Of(exchanges, Targets).Shown());
    }

    [Fact]
    public void ShowsAtMostFifty()
    {
        string body = "[" + string.Join(",", Enumerable.Range(0, 60).Select(index => "{\"status\":\"S" + index + "\"}")) + "]";
        var exchanges = Enumerable.Range(0, 2).Select(_ => Response(body)).ToList();

        var proposals = DictionaryProposals.Of(exchanges, Targets);
        Assert.Equal(DictionaryProposals.MostShown, proposals.Shown().Count);
        Assert.Equal(2, proposals.Proposal(new TrafficValue("status", "S59"))!.Observations);
    }

    [Fact]
    public void ABusyFieldOfUniqueValuesNeverKeepsAnotherFieldFromBeingProposed()
    {
        var references = new DictionaryFile("references.csv", "reference", ["R-0"]);
        List<ExchangeBodies> exchanges = [.. Enumerable.Range(0, 10_000).Select(index => Response("{\"order\":{\"reference\":\"R-" + (index + 1) + "\"}}"))];
        exchanges.AddRange(Orders("SHIPPED", 12));

        Assert.Equal([Proposal("order.status", "SHIPPED", 12, "order-status.csv")],
            DictionaryProposals.Of(exchanges, new ProposalTargets([Statuses, references], [])).Shown());
    }

    [Fact]
    public void FieldPathsKeyedByIdentifiersNeverKeepAValueFromBeingProposed()
    {
        List<ExchangeBodies> exchanges = [.. Enumerable.Range(0, 5_000).Select(index => Response("{\"orders\":{\"O-" + index + "\":{\"status\":\"S" + index + "\"}}}"))];
        exchanges.AddRange(Orders("SHIPPED", 12));

        Assert.Equal([Proposal("order.status", "SHIPPED", 12, "order-status.csv")], DictionaryProposals.Of(exchanges, Targets).Shown());
    }

    [Fact]
    public void AFullTallyForgetsTheOldestValueSeenOnceToCountANewOne()
    {
        var tally = new DictionaryValueTally();
        foreach (int index in Enumerable.Range(0, DictionaryValueTally.Most))
        {
            tally.Observe(new TrafficValue("s", "V" + index));
        }

        tally.Observe(new TrafficValue("s", "V0"));
        tally.Observe(new TrafficValue("s", "SHIPPED"));
        tally.Observe(new TrafficValue("s", "SHIPPED"));

        Assert.Equal(DictionaryValueTally.Most, tally.Counts().Count());
        Assert.Equal(
            [new ObservedValueCount(new TrafficValue("s", "V0"), 2), new ObservedValueCount(new TrafficValue("s", "V2"), 1)],
            tally.Counts().Take(2));
        Assert.Equal(new ObservedValueCount(new TrafficValue("s", "SHIPPED"), 2), tally.Counts().Last());
    }

    [Fact]
    public void AFullTallyOfValuesSeenOftenCountsNoNewOne()
    {
        var tally = new DictionaryValueTally();
        foreach (int index in Enumerable.Range(0, 2 * DictionaryValueTally.Most))
        {
            tally.Observe(new TrafficValue("s", "V" + (index % DictionaryValueTally.Most)));
        }

        tally.Observe(new TrafficValue("s", "NEW"));
        tally.Observe(new TrafficValue("s", "V0"));

        Assert.Equal(DictionaryValueTally.Most, tally.Counts().Count());
        Assert.Equal(3, tally.Counts().First().Observations);
    }

    private static List<ExchangeBodies> Orders(string status, int count) =>
        [.. Enumerable.Range(0, count).Select(_ => Response("{\"order\":{\"status\":\"" + status + "\"}}"))];

    private static ExchangeBodies Response(string body) => new(null, body);

    private static DictionaryProposal Proposal(string field, string value, int observations, string dictionary) =>
        new(new ObservedValueCount(new TrafficValue(field, value), observations), dictionary);
}
