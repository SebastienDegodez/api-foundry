using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The offsets <c>OffsetDateTime.parse</c> (<c>ISO_OFFSET_DATE_TIME</c>, JDK 21) reads: <c>Z</c>, <c>+HH</c>, <c>+HH:mm</c>,
/// <c>+HH:mm:ss</c>, never without colons.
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
}
