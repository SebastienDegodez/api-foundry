using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ReleaseCalendar;

/// <summary>
/// The rule of the dates of the calendar (FR-305), decided in the issue rather than in a criterion (Q2, Q4): the day it is
/// announced or later, no minimal delay; a date already passed is not moved any more; the date in force again records
/// nothing; each announcement keeps the date it replaces.
/// </summary>
public sealed class ServiceEndAnnouncementsTest
{
    private static readonly ApiVersion Old = new("2.4.1");
    private static readonly DateOnly Today = new(2027, 3, 2);

    [Theory]
    [InlineData("2027-03-01", ServiceEndVerdict.InThePast)]
    [InlineData("2027-03-02", ServiceEndVerdict.Announced)]
    [InlineData("2027-03-03", ServiceEndVerdict.Announced)]
    public void A_first_date_is_announced_from_the_day_itself(string until, ServiceEndVerdict verdict) =>
        Assert.Equal(verdict, ServiceEndAnnouncements.None.Judge(End(until), Today));

    [Theory]
    [InlineData("2027-06-30", ServiceEndVerdict.Unchanged)]
    [InlineData("2027-07-31", ServiceEndVerdict.Announced)]
    [InlineData("2027-03-02", ServiceEndVerdict.Announced)]
    [InlineData("2027-03-01", ServiceEndVerdict.InThePast)]
    public void A_date_in_force_not_passed_yet_is_moved_to_any_day_from_today(string until, ServiceEndVerdict verdict) =>
        Assert.Equal(verdict, Fixed("2027-06-30").Judge(End(until), Today));

    [Theory]
    [InlineData("2027-03-02", ServiceEndVerdict.Announced)]
    [InlineData("2027-03-01", ServiceEndVerdict.Passed)]
    public void A_date_in_force_already_passed_is_not_moved_any_more(string inForce, ServiceEndVerdict verdict) =>
        Assert.Equal(verdict, Fixed(inForce).Judge(End("2027-09-30"), Today));

    [Fact]
    public void The_date_of_another_version_decides_nothing()
    {
        var announcements = ServiceEndAnnouncements.Of([Announcement(new ServiceEnd(new ApiVersion("2.3.0"), Today.AddDays(-30)), null)]);

        Assert.Equal(ServiceEndVerdict.Announced, announcements.Judge(End("2027-06-30"), Today));
        Assert.Null(announcements.Current(Old));
    }

    [Fact]
    public void An_announcement_keeps_the_date_it_replaces_and_the_last_one_is_in_force()
    {
        var trace = new AnnouncementTrace(new TeamSpaceId("payments-team"), new DateTimeOffset(2027, 3, 2, 9, 0, 0, TimeSpan.Zero));
        var first = ServiceEndAnnouncements.None.Announce(End("2027-06-30"), trace);
        var moved = ServiceEndAnnouncements.Of([first]).Announce(End("2027-07-31"), trace);

        Assert.Null(first.Change.Previous);
        Assert.Equal(new DateOnly(2027, 6, 30), moved.Change.Previous);
        Assert.Equal(moved, ServiceEndAnnouncements.Of([first, moved]).Current(Old));
    }

    private static ServiceEndAnnouncements Fixed(string until) => ServiceEndAnnouncements.Of([Announcement(End(until), null)]);

    private static ServiceEndAnnouncement Announcement(ServiceEnd end, DateOnly? previous) =>
        new(new ServiceEndChange(end, previous), new AnnouncementTrace(new TeamSpaceId("payments-team"), new DateTimeOffset(2027, 1, 13, 9, 0, 0, TimeSpan.Zero)));

    private static ServiceEnd End(string until) => new(Old, DateOnly.Parse(until, System.Globalization.CultureInfo.InvariantCulture));
}
