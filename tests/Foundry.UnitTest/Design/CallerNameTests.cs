using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The name of the service that called an operation, as the reception named it (FR-303): untrusted text, read as absent
/// when blank or longer than 255 characters, never cut; a technical case the acceptance criteria do not decide.
/// </summary>
public sealed class CallerNameTests
{
    [Theory]
    [InlineData(" checkout-service ", "checkout-service")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void A_caller_is_read_trimmed_and_a_blank_one_reads_as_absent(string? text, string? caller) =>
        Assert.Equal(caller, CallerName.Read(text)?.Value);

    [Fact]
    public void A_caller_holds_at_most_255_characters_never_cut()
    {
        Assert.Equal(255, CallerName.Read(new string('c', 255))?.Value.Length);
        Assert.Null(CallerName.Read(new string('c', 256)));
        Assert.Throws<ArgumentException>(() => new CallerName(new string('c', 256)));
    }
}
