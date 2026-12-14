using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.TrafficCounts.PaymentsCounting;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// What the team space reads of the counts (EP-001-S09, FR-102, FR-103, E2.10) on the cases no scenario reaches: the
/// class of an operation from its divergences, a rule a later version wrote, each version of an API on its own, and the
/// order the fields and divergences of an operation are listed in. Values of the story: payments-team, acme-payments,
/// refunds.create and its amount bounded at 100000 cents.
/// </summary>
public sealed class ReadTrafficCountsTest
{
    private static readonly DateTimeOffset Summed = new(2026, 12, 9, 10, 30, 0, TimeSpan.Zero);

    // A refund over the bound breaks the contract; a member refunds.create does not declare (note) does not.
    [Theory]
    [InlineData("{\"paymentId\":\"pay_31Fz9c\",\"amount\":100001,\"note\":\"late\"}", "breaking", 1, 1)]
    [InlineData("{\"paymentId\":\"pay_31Fz9c\",\"amount\":2500,\"note\":\"late\"}", "non-breaking", 0, 1)]
    [InlineData("{\"paymentId\":\"pay_31Fz9c\",\"amount\":2500}", "none", 0, 0)]
    public async Task An_operation_is_breaking_when_one_divergence_is_non_breaking_when_all_are_and_none_without(
        string refund, string impact, int breaking, int nonBreaking)
    {
        var foundry = Counting();
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 1, refund);
        await foundry.AdvanceTo(Started.AddMinutes(30));

        var refunds = await foundry.RefundsShown();

        Assert.Equal((impact, (int?)breaking, (int?)nonBreaking), (refunds.Impact, refunds.Breaking, refunds.NonBreaking));
    }

    [Fact]
    public async Task A_divergence_of_a_rule_this_version_does_not_know_written_by_a_later_one_is_not_shown()
    {
        var foundry = Counting();
        foundry.Volume.Write(PaymentsTeam, new SummedTrafficCounts(Summed, TimeSpan.FromDays(7),
        [
            new SummedTrafficCounts.ApiCounts(AcmePayments.Identity.Name.Value, AcmePayments.Identity.Version.Value,
            [
                new SummedTrafficCounts.OperationCounted(Refunds.Value, 3, [],
                    [new SummedTrafficCounts.DivergenceCounted("request", "body", ["iban"], "value-outside-pattern", 3)]),
            ]),
        ]));

        var refunds = await foundry.RefundsShown();

        Assert.Equal((3, 0, "none"), (refunds.Calls, refunds.Divergences.Count, refunds.Impact));
    }

    [Fact]
    public async Task Each_version_of_an_API_shows_its_own_counts()
    {
        var later = ApiIdentity.Of("acme-payments", "3.0.0");
        var foundry = Counting(AcmePayments.Identity, later);
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 1, "{\"paymentId\":\"pay_31Fz9c\",\"amount\":2500}");
        await foundry.AdvanceTo(Started.AddMinutes(30));

        Assert.Equal(
            ((int?)1, (int?)null),
            ((await foundry.RefundsShown()).Calls, (await foundry.RefundsShown(later)).Calls));
    }

    [Fact]
    public async Task The_fields_of_an_operation_are_listed_by_part_then_path_and_its_divergences_by_part_location_path_then_rule()
    {
        var foundry = Counting();
        var hour = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        foundry.Volume.Save(ReplicaTrafficCounts.Recall(PaymentsTeam, new ReplicaId("replica-0"), new CountedReceptions(
            new CountedPeriod(new CountingSince(Started), hour),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(AcmePayments.Identity, CountedHour.Of(hour)), ApiTrafficCounts.Of(
            [
                Count(new CountedOperation(Refunds)),
                Count(new CountedField(Refunds, new BodyFieldPlace("request", new FieldPath(["paymentId"])))),
                Count(new CountedField(Refunds, new BodyFieldPlace("201", new FieldPath(["refundId"])))),
                Count(new CountedField(Refunds, new BodyFieldPlace("request", new FieldPath(["amount"])))),
                Count(Divergence("request", DivergenceLocation.Query, "page", DivergenceRule.ValueOutsideType)),
                Count(Divergence("request", DivergenceLocation.Body, "amount", DivergenceRule.ValueOutsideType)),
                Count(Divergence("201", DivergenceLocation.Header, "x-trace", DivergenceRule.HeaderNotDeclared)),
                Count(Divergence("request", DivergenceLocation.Body, "note", DivergenceRule.FieldNotDeclared)),
                Count(Divergence("request", DivergenceLocation.Body, "amount", DivergenceRule.ValueOutsideBounds)),
            ]))]))));

        await foundry.Start(Summed);
        var refunds = await foundry.RefundsShown();

        Assert.Equal(["201 refundId", "request amount", "request paymentId"], refunds.Fields.Select(field => field.Part + " " + field.Field));
        Assert.Equal(
            [
                "201 header x-trace header-not-declared", "request body amount value-outside-bounds", "request body amount value-outside-type",
                "request body note field-not-declared", "request query page value-outside-type",
            ],
            refunds.Divergences.Select(divergence => string.Join(' ', divergence.Part, divergence.Location, divergence.Field, divergence.Rule)));
    }

    private static CountedDivergence Divergence(string part, DivergenceLocation location, string name, DivergenceRule rule) =>
        new(Refunds, new DivergenceKey(new DivergencePlace(part, new DivergenceField(location, new FieldPath([name]))), rule));

    private static KeyValuePair<ICountedTraffic, CallCount> Count(ICountedTraffic counted) => KeyValuePair.Create(counted, new CallCount(3));
}
