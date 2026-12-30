using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The trace id an exchange keeps of its span (E2.9): 32 hexadecimal characters, not all zero; any other text reads as
/// absent, never cut nor completed.
/// </summary>
public sealed class TraceIdTest
{
    [Fact]
    public void A_trace_id_is_read_in_any_case_and_kept_in_lower_case() =>
        Assert.Equal(new TraceId("4bf92f3577b34da6a3ce929d0e0e4736"), TraceId.Read(" 4BF92F3577B34DA6A3CE929D0E0E4736 "));

    [Theory]
    [InlineData("4bf92f3577b34da6a3ce929d0e0e473g")]
    [InlineData("00000000000000000000000000000000")]
    public void Any_other_text_reads_as_absent(string text) => Assert.Null(TraceId.Read(text));

    [Fact]
    public void A_trace_id_is_never_built_from_another_value()
    {
        Assert.Throws<ArgumentException>(() => new TraceId("4BF92F3577B34DA6A3CE929D0E0E4736"));
        Assert.Throws<ArgumentException>(() => new TraceId(new string('0', 32)));
    }
}
