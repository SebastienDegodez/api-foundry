using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>A dictionary edited in Foundry holds no blank line (E5.3). Ported from DictionaryTextTest (Java).</summary>
public sealed class DictionaryTextTests
{
    /// <summary>
    /// An edit typed in the web page comes back with \n endings: it is written with the endings of the file it revises,
    /// its final line ending included.
    /// </summary>
    [Theory]
    [InlineData("name\nEclair\nParis-Brest\n", "name\r\nEclair\r\n", "name\r\nEclair\r\nParis-Brest\r\n")]
    [InlineData("name\nEclair\nParis-Brest", "name\r\nEclair\r\n", "name\r\nEclair\r\nParis-Brest\r\n")]
    [InlineData("name\nEclair\nParis-Brest\n", "name\nEclair", "name\nEclair\nParis-Brest")]
    [InlineData("name\r\nEclair", "name\nEclair\n", "name\nEclair\n")]
    [InlineData("name\nEclair", "", "name\nEclair\n")]
    [InlineData("", "name\n", "")]
    public void IsWrittenWithTheLineEndingsOfTheCurrentFile(string edited, string current, string written) =>
        Assert.Equal(written, new DictionaryText(edited).WrittenLike(current).Value);

    /// <summary>
    /// A value observed in traffic is added as the last line of its dictionary (E4.7): a CSV line, quoted when it must
    /// be, or a YAML item like the last.
    /// </summary>
    [Theory]
    [InlineData("order-status.csv", "status\nPAID\n", "SHIPPED", "status\nPAID\nSHIPPED\n")]
    [InlineData("order-status.csv", "status\r\nPAID", "SHIPPED", "status\r\nPAID\r\nSHIPPED\r\n")]
    [InlineData("order-status.csv", "status\nPAID", "SHIPPED", "status\nPAID\nSHIPPED\n")]
    [InlineData("cities.csv", "city\n", "Paris, 11e", "city\n\"Paris, 11e\"\n")]
    [InlineData("sizes.csv", "size\n", "6\" tart", "size\n\"6\"\" tart\"\n")]
    [InlineData("codes.csv", "code\n", " A1", "code\n\" A1\"\n")]
    [InlineData("codes.csv", "code\n", "A1 ", "code\n\"A1 \"\n")]
    [InlineData("codes.csv", "", "A1", "A1\n")]
    [InlineData("order-status.yaml", "status:\n  - PAID\n", "SHIPPED", "status:\n  - PAID\n  - SHIPPED\n")]
    [InlineData("order-status.yml", "status: [PAID]\n", "SHIPPED", "status: [PAID, SHIPPED]\n")]
    public void AddsAValueAsTheLastLineOfTheDictionary(string name, string current, string value, string revised) =>
        Assert.Equal(revised, new DictionaryText(current).Adding(new DictionaryName(name), new MemoryValue(value)).Value);

    [Fact]
    public void AnEditIsRefusedAtItsFirstBlankLineEvenTheFirst() =>
        Assert.Equal(1, Assert.Throws<DictionaryLineEmptyException>(
            () => new DictionaryText(" \nEclair\n").CheckedFor(new DictionaryName("pastry-names.csv"))).Line);

    [Fact]
    public void AValueIsAddedAfterADictionaryWhoseOnlyLineEndingStartsIt() =>
        Assert.Equal("\nstatus\nSHIPPED\n",
            new DictionaryText("\nstatus").Adding(new DictionaryName("order-status.csv"), new MemoryValue("SHIPPED")).Value);
}
