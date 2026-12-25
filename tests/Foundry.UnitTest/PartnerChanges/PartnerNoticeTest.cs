using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>The notices of the home page of the « Portail partenaires » (<see cref="PartnerNotice"/>, FR-609): one per API, operation and day, the most recent first.</summary>
public sealed class PartnerNoticeTest
{
    private static readonly DateOnly Day = new(2026, 12, 15);

    [Fact]
    public void The_notices_are_read_the_most_recent_first_then_by_API_and_by_operation_each_once()
    {
        PartnerNotice[] sorted = [Notice("acme-orders", "orders.list", 1), Notice("acme-orders", "orders.create", 0), Notice("acme-payments", "Z", 0), Notice("acme-payments", "a", 0)];

        Assert.Equal(sorted, PartnerNotice.MostRecentFirst([sorted[3], sorted[2], sorted[1], sorted[2], sorted[0]]));
    }

    [Fact]
    public void Two_changes_of_one_operation_published_the_same_day_give_one_notice()
    {
        var release = new PartnerRelease(new ComparedVersions(new ApiVersion("2.3.0"), new ApiVersion("3.0.0")), new ReleaseStanding(null, false));
        var version = new PartnerVersionChanges(release, [Change("body.reason", 0), Change("body.note", 0), Change("body.other", 1)]);

        Assert.Equal([Notice("acme-payments", "refunds.create", 0), Notice("acme-payments", "refunds.create", 1)], version.Notices(new ApiName("acme-payments")));
    }

    private static PartnerNotice Notice(string api, string operation, int days) => new(new NoticedPage(new ApiName(api), operation), Day.AddDays(days));

    private static PartnerChange Change(string location, int days) => new(
        new NamedChange(new OperationName(new OperationKey("POST /refunds"), new OperationId("refunds.create")), PaymentsProposal.Change("request", location, "required", string.Empty, "added", "breaking")),
        new PartnerGuide(Day.AddDays(days), new PartnerGuideText(null, null)));
}
