using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The strict grammar of ISO-8601 dates and offset date-times: real calendar days (leap years included), hours 0-23,
/// optional seconds and up to nine fraction digits, and the offsets <c>Z</c>, <c>+HH</c>, <c>+HH:mm</c>, <c>+HH:mm:ss</c>,
/// never without colons. A text-shape detail, swept here rather than in Gherkin.
/// </summary>
public sealed class IsoDateTimesTests
{
    [Theory]
    [InlineData("Z", true)]
    [InlineData("+01", true)]
    [InlineData("+01:00", true)]
    [InlineData("+01:00:00", true)]
    [InlineData("+0100", false)]
    [InlineData("+010000", false)]
    [InlineData("+01:0", false)]
    [InlineData("+01:00:0", false)]
    [InlineData("+0100:00", false)]
    public void AnOffsetNeedsColonsBetweenItsParts(string offset, bool accepted) =>
        Assert.Equal(accepted, IsoDateTimes.IsOffsetDateTime("2024-02-29T10:15:30" + offset));

    [Theory]
    [InlineData("2024-02-29", true)]
    [InlineData("2000-02-29", true)]
    [InlineData("0000-01-01", true)]
    [InlineData("2026-01-31", true)]
    [InlineData("2026-03-31", true)]
    [InlineData("2026-04-30", true)]
    [InlineData("2026-12-31", true)]
    [InlineData("2026-02-29", false)]
    [InlineData("2023-02-29", false)]
    [InlineData("1900-02-29", false)]
    [InlineData("2024-02-30", false)]
    [InlineData("2026-04-31", false)]
    [InlineData("2026-06-31", false)]
    [InlineData("2026-09-31", false)]
    [InlineData("2026-11-31", false)]
    [InlineData("2026-01-32", false)]
    [InlineData("2026-01-00", false)]
    [InlineData("2026-00-05", false)]
    [InlineData("2026-13-05", false)]
    [InlineData("2024X02-29", false)]
    [InlineData("2024-02X29", false)]
    [InlineData("2024-02-2X", false)]
    [InlineData("202X-01-01", false)]
    [InlineData("2024-02-29T", false)]
    [InlineData("2024-02", false)]
    public void ADateIsReadStrictly(string date, bool accepted) =>
        Assert.Equal(accepted, IsoDateTimes.IsLocalDate(date));

    [Theory]
    [InlineData("2024-02-29T10:15Z", true)]
    [InlineData("2024-02-29T00:00:00Z", true)]
    [InlineData("2024-02-29T23:59:59Z", true)]
    [InlineData("2024-02-29t10:15:30z", true)]
    [InlineData("2024-02-29T10:15:30.123456789Z", true)]
    [InlineData("2024-02-29T10:15:30.1+01:00", true)]
    [InlineData("2024-02-29T10:15:30-18:00", true)]
    [InlineData("2024-02-29T10:15:30+18:01", false)]
    [InlineData("2024-02-29T10:15:30+19", false)]
    [InlineData("2024-02-29T10:15:30.1", false)]
    [InlineData("2024-02-29T10:15:30.1234567890Z", false)]
    [InlineData("2024-02-29T10:15:30", false)]
    [InlineData("2024-02-29T10:15:30X01", false)]
    [InlineData("2024-02-29T10X15:30Z", false)]
    [InlineData("2024-02-29T10:15X30Z", false)]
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
