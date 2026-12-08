using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// ISO-8601 dates and offset date-times as .NET reads them exactly: real calendar days (leap years included), hours 0-23,
/// optional seconds and up to seven fraction digits, and <c>Z</c> or <c>±HH:mm</c> (colon optional) within ±14:00. A text-shape detail,
/// swept here rather than in Gherkin.
/// </summary>
public sealed class IsoDateTimesTests
{
    [Theory]
    [InlineData("2024-02-29", true)]
    [InlineData("2000-02-29", true)]
    [InlineData("2026-01-31", true)]
    [InlineData("2026-04-30", true)]
    [InlineData("2026-12-31", true)]
    [InlineData("2026-02-29", false)]
    [InlineData("1900-02-29", false)]
    [InlineData("2026-04-31", false)]
    [InlineData("2026-01-32", false)]
    [InlineData("2026-01-00", false)]
    [InlineData("2026-00-05", false)]
    [InlineData("2026-13-05", false)]
    [InlineData("2024X02-29", false)]
    [InlineData("202X-01-01", false)]
    [InlineData("2024-02-29T", false)]
    [InlineData("2024-02", false)]
    public void ADateIsReadStrictly(string date, bool accepted) =>
        Assert.Equal(accepted, IsoDateTimes.IsLocalDate(date));

    [Theory]
    [InlineData("2024-02-29T10:15Z", true)]
    [InlineData("2024-02-29T00:00:00Z", true)]
    [InlineData("2024-02-29T23:59:59Z", true)]
    [InlineData("2024-02-29T10:15:30.1234567Z", true)]
    [InlineData("2024-02-29T10:15:30.1+01:00", true)]
    [InlineData("2024-02-29T10:15:30+01:00", true)]
    [InlineData("2024-02-29T10:15+01:00", true)]
    [InlineData("2024-02-29T10:15:30-14:00", true)]
    [InlineData("2024-02-29T10:15:30+14:01", false)]
    [InlineData("2024-02-29T10:15:30+0100", true)]
    [InlineData("2024-02-29T10:15:30.12345678Z", false)]
    [InlineData("2024-02-29T10:15:30", false)]
    [InlineData("2024-02-29T10:15:30.1", false)]
    [InlineData("2024-02-29T10:75:30Z", false)]
    [InlineData("2024-02-29T10:15:60Z", false)]
    [InlineData("2024-02-29T24:30:00Z", false)]
    [InlineData("2024-02-29X10:15:30Z", false)]
    [InlineData("2026-02-30T10:00:00Z", false)]
    [InlineData("2024-02-29", false)]
    [InlineData("10:00:00+01:00", false)]
    public void ADateTimeIsReadStrictly(string dateTime, bool accepted) =>
        Assert.Equal(accepted, IsoDateTimes.IsOffsetDateTime(dateTime));
}
